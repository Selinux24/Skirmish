using Engine;
using Engine.BuiltIn.Components.Decals;
using Engine.BuiltIn.Drawers;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Decals
{
    /// <summary>
    /// Tests for the decal drawer component
    /// </summary>
    /// <remarks>
    /// The decal drawer builds a dynamic vertex buffer and requests its texture on read, so
    /// the tests cover the initialization, the decal bookkeeping through update and clear,
    /// the culling against a test volume, the draw guards, the successful draw and the
    /// disposition. The draw uses a mocked device context and the class is kept out of the
    /// parallel run, because the built in drawer shaders are cached process-wide per game.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    [DoNotParallelize]
    public class DecalDrawerTests
    {
        static Game game;
        static string texturePath;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("DecalDrawer unit testing game");

            //The drawers are cached process-wide and created with the static BuiltInShaders game, and
            //a drawer of another device fails the buffer bindings; point the shaders at this class's
            //game and clear the cache so this game owns the drawers it draws with
            BuiltInShaders.Initialize(game);
            var drawers = typeof(BuiltInShaders)
                .GetField("drawers", BindingFlags.NonPublic | BindingFlags.Static)
                .GetValue(null);
            drawers.GetType().GetMethod("Clear", Type.EmptyTypes).Invoke(drawers, null);

            scene = new Scene(game);

            //The texture array content resolves against the file system, so a dummy file is created
            if (texturePath == null)
            {
                var folder = Path.Combine(Path.GetTempPath(), "DecalDrawerTests_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(folder);
                texturePath = Path.Combine(folder, "decal.png");
                File.WriteAllText(texturePath, "dummy");
            }
        }

        static DrawContext CreateContext(DrawerModes mode = DrawerModes.OpaqueOnly | DrawerModes.Forward)
        {
            var camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600);
            camera.Update(game.GameTime);

            return new DrawContext
            {
                Camera = camera,
                DrawerMode = mode,
                PassContext = new PassContext { DeviceContext = game.Graphics.ImmediateContext },
            };
        }

        /// <summary>
        /// A new decal drawer must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var drawer = new DecalDrawer(scene, "decals", "decals");

            // Assert
            Assert.AreEqual(0, drawer.MaxDecalCount, "The max decal count defaults to zero");
            Assert.IsFalse(drawer.RotateDecals, "Decals do not rotate by default");
            Assert.AreEqual(0u, drawer.TextureCount, "There is no texture before the read");
            Assert.IsNull(drawer.Texture, "There is no texture before the read");
            Assert.AreEqual(0, drawer.ActiveDecals, "There are no active decals");
            Assert.AreEqual(new Color4(1f, 1f, 1f, 1f), drawer.TintColor, "The tint color defaults to white");
        }

        /// <summary>
        /// The constructor must reject an invalid scene or id
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldRejectInvalidArguments()
        {
            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new DecalDrawer(null, "decals", "decals"), "The scene must be specified");
            Assert.ThrowsExactly<ArgumentNullException>(() => new DecalDrawer(scene, null, "decals"), "An id must be specified");
        }

        /// <summary>
        /// Reading a null description must be rejected
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_NullDescription_ShouldThrow()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals", "decals");

            // Act && Assert
            await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await drawer.ReadAssets(null));
        }

        /// <summary>
        /// Reading a decal description must map the values and request the texture
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_ShouldInitialize()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-read", "decals-read");

            // Act
            await drawer.ReadAssets(DecalDrawerDescription.Default(texturePath, 5));

            // Assert
            Assert.AreEqual(5, drawer.MaxDecalCount, "The max decal count must carry through");
            Assert.IsFalse(drawer.RotateDecals, "The rotate flag must carry through");
            Assert.AreEqual(1u, drawer.TextureCount, "The single texture file must be counted");
            Assert.IsNotNull(drawer.Texture, "The texture request must expose a resource view");
        }

        /// <summary>
        /// A rotating description must flag the rotation
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_Rotate_ShouldFlagRotation()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-rotate", "decals-rotate");

            // Act
            await drawer.ReadAssets(DecalDrawerDescription.DefaultRotate(texturePath, 3));

            // Assert
            Assert.IsTrue(drawer.RotateDecals, "The rotate flag must carry through");
        }

        /// <summary>
        /// Adding more decals than the max count must wrap and keep only the buffer capacity
        /// </summary>
        [TestMethod()]
        public async Task AddDecal_ShouldWrapAtCapacity()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-wrap", "decals-wrap");
            await drawer.ReadAssets(DecalDrawerDescription.Default(texturePath, 2));

            // Act
            drawer.AddDecal(Vector3.UnitX, Vector3.UnitZ, new Vector2(1f, 1f), 10f);
            drawer.AddDecal(Vector3.UnitY, Vector3.UnitZ, new Vector2(1f, 1f), 10f);
            drawer.AddDecal(Vector3.UnitZ, Vector3.UnitZ, new Vector2(1f, 1f), 10f);
            drawer.Update(new UpdateContext { GameTime = game.GameTime });

            // Assert
            Assert.AreEqual(2, drawer.ActiveDecals, "The active count must not exceed the buffer capacity");
        }

        /// <summary>
        /// Expired decals must be dropped on update
        /// </summary>
        [TestMethod()]
        public async Task Update_ShouldDropExpiredDecals()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-expired", "decals-expired");
            await drawer.ReadAssets(DecalDrawerDescription.Default(texturePath, 2));
            drawer.AddDecal(Vector3.UnitX, Vector3.UnitZ, new Vector2(1f, 1f), -1f);

            // Act
            drawer.Update(new UpdateContext { GameTime = game.GameTime });

            // Assert
            Assert.AreEqual(0, drawer.ActiveDecals, "An expired decal must not be active");
        }

        /// <summary>
        /// Clearing must invalidate every decal
        /// </summary>
        [TestMethod()]
        public async Task Clear_ShouldInvalidateDecals()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-clear", "decals-clear");
            await drawer.ReadAssets(DecalDrawerDescription.Default(texturePath, 2));
            drawer.AddDecal(Vector3.UnitX, Vector3.UnitZ, new Vector2(1f, 1f), 10f);

            // Act
            drawer.Clear();
            drawer.Update(new UpdateContext { GameTime = game.GameTime });

            // Assert
            Assert.AreEqual(0, drawer.ActiveDecals, "Cleared decals must not be active");
        }

        /// <summary>
        /// Culling must always keep a drawer without active decals
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldKeepWithoutActiveDecals()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-cull-empty", "decals-cull-empty");
            var volume = new TestVolume(ContainmentType.Contains);

            // Act
            bool culled = drawer.Cull(0, volume, out float distance);

            // Assert
            Assert.IsTrue(culled, "A drawer without decals must never be culled");
            Assert.AreEqual(float.MaxValue, distance, "No distance must be reported without decals");
        }

        /// <summary>
        /// Culling must keep decals that the volume does not contain
        /// </summary>
        [TestMethod()]
        public async Task Cull_ShouldKeepDisjointDecals()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-cull-disjoint", "decals-cull-disjoint");
            await drawer.ReadAssets(DecalDrawerDescription.Default(texturePath, 2));
            drawer.AddDecal(Vector3.UnitX, Vector3.UnitZ, new Vector2(1f, 1f), 10f);
            drawer.Update(new UpdateContext { GameTime = game.GameTime });
            var volume = new TestVolume(ContainmentType.Disjoint);

            // Act
            bool culled = drawer.Cull(0, volume, out float distance);

            // Assert
            Assert.IsTrue(culled, "Decals outside the volume must be culled");
            Assert.AreEqual(float.MaxValue, distance, "No distance must be reported for disjoint decals");
        }

        /// <summary>
        /// Culling must keep decals that the volume contains and report the distance
        /// </summary>
        [TestMethod()]
        public async Task Cull_ShouldKeepInsideDecals()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-cull-inside", "decals-cull-inside");
            await drawer.ReadAssets(DecalDrawerDescription.Default(texturePath, 2));
            drawer.AddDecal(Vector3.Zero, Vector3.UnitZ, new Vector2(1f, 1f), 10f);
            drawer.Update(new UpdateContext { GameTime = game.GameTime });
            var volume = new TestVolume(ContainmentType.Contains) { Position = Vector3.Zero };

            // Act
            bool culled = drawer.Cull(0, volume, out float distance);

            // Assert
            Assert.IsFalse(culled, "Decals inside the volume must not be culled");
            Assert.AreEqual(0.0001f, distance, 1e-07f, "The distance to the decal center must be reported");
        }

        /// <summary>
        /// The draw guards must skip unready, invisible and decal-less draws
        /// </summary>
        [TestMethod()]
        public async Task Draw_Guards_ShouldSkip()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-guards", "decals-guards");

            // Act && Assert
            Assert.IsFalse(drawer.Draw(CreateContext()), "A drawer without decals must not draw");

            drawer.Visible = false;
            Assert.IsFalse(drawer.Draw(CreateContext()), "An invisible drawer must not draw");

            drawer.Visible = true;
            await drawer.ReadAssets(DecalDrawerDescription.Default(texturePath, 2));
            Assert.IsFalse(drawer.Draw(CreateContext()), "A drawer without active decals must not draw");
        }

        /// <summary>
        /// A visible drawer with active decals must draw through the decal drawer
        /// </summary>
        [TestMethod()]
        public async Task Draw_WhenReady_ShouldDraw()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-draw", "decals-draw");
            await drawer.ReadAssets(DecalDrawerDescription.Default(texturePath, 2));
            drawer.AddDecal(Vector3.Zero, Vector3.UnitZ, new Vector2(1f, 1f), 10f);
            drawer.Update(new UpdateContext { GameTime = game.GameTime });
            drawer.Visible = true;

            var camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600);
            camera.Update(game.GameTime);
            var context = new DrawContext
            {
                Camera = camera,
                DrawerMode = DrawerModes.OpaqueOnly | DrawerModes.Forward,
                PassContext = new PassContext { DeviceContext = new Mock<IEngineDeviceContext>().Object },
            };

            // Act
            var drawn = drawer.Draw(context);

            // Assert
            Assert.AreEqual(1, drawer.ActiveDecals, "The added decal must be active");
            Assert.IsTrue(drawn, "A visible drawer with active decals must draw");
        }

        /// <summary>
        /// The string representation must expose the active count
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldIncludeActiveCount()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-string", "decals-string");

            // Act && Assert
            Assert.AreEqual("DecalDrawer. ActiveDecals: 0", drawer.ToString(), "The active count must be exposed");
        }

        /// <summary>
        /// Disposing must be safe and repeatable without assets
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeSafeWithoutAssets()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-disposed-fresh", "decals-disposed-fresh");

            // Act
            drawer.Dispose();
            drawer.Dispose();

            // Assert
            Assert.IsNull(drawer.Texture, "Disposing a fresh drawer must be safe and repeatable");
        }

        /// <summary>
        /// Disposing a read drawer must release the vertex buffer safely
        /// </summary>
        [TestMethod()]
        public async Task Dispose_ShouldBeSafeAfterReadAssets()
        {
            // Arrange
            var drawer = new DecalDrawer(scene, "decals-disposed", "decals-disposed");
            await drawer.ReadAssets(DecalDrawerDescription.Default(texturePath, 2));

            // Act
            drawer.Dispose();
            drawer.Dispose();

            // Assert
            Assert.AreEqual(1u, drawer.TextureCount, "The texture count must survive the disposition");
        }
    }

    /// <summary>
    /// Deterministic culling volume for the decal drawer tests
    /// </summary>
    sealed class TestVolume(ContainmentType containment) : ICullingVolume
    {
        public Vector3 Position { get; set; } = Vector3.Zero;
        public ContainmentType Containment { get; } = containment;

        public ContainmentType Contains(in BoundingSphere sphere) => Containment;
        public ContainmentType Contains(BoundingSphere sphere) => Containment;
        public ContainmentType Contains(in BoundingBox bbox) => throw new NotSupportedException();
        public ContainmentType Contains(BoundingBox bbox) => throw new NotSupportedException();
        public ContainmentType Contains(in BoundingFrustum frustum) => throw new NotSupportedException();
        public ContainmentType Contains(BoundingFrustum frustum) => throw new NotSupportedException();
        public ContainmentType Contains(Triangle[] mesh) => throw new NotSupportedException();
        public ContainmentType Contains(in IntersectionVolumeSphere sphere) => throw new NotSupportedException();
        public ContainmentType Contains(IntersectionVolumeSphere sphere) => throw new NotSupportedException();
        public ContainmentType Contains(in IntersectionVolumeAxisAlignedBox bbox) => throw new NotSupportedException();
        public ContainmentType Contains(IntersectionVolumeAxisAlignedBox bbox) => throw new NotSupportedException();
        public ContainmentType Contains(in IntersectionVolumeFrustum frustum) => throw new NotSupportedException();
        public ContainmentType Contains(IntersectionVolumeFrustum frustum) => throw new NotSupportedException();
        public ContainmentType Contains(in IntersectionVolumeMesh mesh) => throw new NotSupportedException();
        public ContainmentType Contains(IntersectionVolumeMesh mesh) => throw new NotSupportedException();
    }

    /// <summary>
    /// Tests for the decal drawer description
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class DecalDrawerDescriptionTests
    {
        /// <summary>
        /// A new description must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var description = new DecalDrawerDescription();

            // Assert
            Assert.IsNull(description.TextureName, "The texture name defaults to null");
            Assert.AreEqual(100, description.MaxDecalCount, "The max decal count defaults to 100");
            Assert.IsFalse(description.RotateDecals, "Decals do not rotate by default");
        }

        /// <summary>
        /// The default factory must map the texture and the count
        /// </summary>
        [TestMethod()]
        public void Default_ShouldMapValues()
        {
            // Arrange && Act
            var description = DecalDrawerDescription.Default("decal.png", 7);

            // Assert
            Assert.AreEqual("decal.png", description.TextureName, "The texture must carry through");
            Assert.AreEqual(7, description.MaxDecalCount, "The count must carry through");
            Assert.IsFalse(description.RotateDecals, "The default factory must not rotate");
        }

        /// <summary>
        /// The rotating factory must flag the rotation
        /// </summary>
        [TestMethod()]
        public void DefaultRotate_ShouldFlagRotation()
        {
            // Arrange && Act
            var description = DecalDrawerDescription.DefaultRotate("decal.png", 7);

            // Assert
            Assert.IsTrue(description.RotateDecals, "The rotating factory must flag the rotation");
        }
    }
}