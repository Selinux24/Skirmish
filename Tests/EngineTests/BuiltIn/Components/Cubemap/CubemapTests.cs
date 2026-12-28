using Engine;
using Engine.BuiltIn.Components.Cubemap;
using Engine.BuiltIn.Components.Models;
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

namespace EngineTests.BuiltIn.Components.Cubemap
{
    /// <summary>
    /// Tests for the cube map component
    /// </summary>
    /// <remarks>
    /// The cube map builds its geometry buffers from the description and requests its texture
    /// from the resource manager, so the tests cover the buffer initialization for every
    /// geometry, the draw guards, the cubic and plain draws and the game state round trip.
    /// The draws use a mocked device context and the class is kept out of the parallel run,
    /// because the built in drawer shaders are cached process-wide per game.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    [DoNotParallelize]
    public class CubemapTests
    {
        static Game game;
        static string cubeTexturePath;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Cubemap unit testing game");

            //The drawers are cached process-wide and created with the static BuiltInShaders game, and
            //a drawer of another device fails the buffer bindings; point the shaders at this class's
            //game and clear the cache so this game owns the drawers it draws with
            BuiltInShaders.Initialize(game);
            var drawers = typeof(BuiltInShaders)
                .GetField("drawers", BindingFlags.NonPublic | BindingFlags.Static)
                .GetValue(null);
            drawers.GetType().GetMethod("Clear", Type.EmptyTypes).Invoke(drawers, null);

            scene = new Scene(game);

            //Cubic textures are resolved against the file system when the request is built,
            //so a dummy file is created once to let the resource request proceed headless
            if (cubeTexturePath == null)
            {
                var folder = Path.Combine(Path.GetTempPath(), "CubemapTests_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(folder);
                cubeTexturePath = Path.Combine(folder, "sky.png");
                File.WriteAllText(cubeTexturePath, "dummy");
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
        /// A new cube map must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var cubemap = new Cubemap<CubemapDescription>(scene, "cubemap", "cubemap");

            // Assert
            Assert.IsFalse(cubemap.BuffersReady, "A new cube map has no ready buffers");
            Assert.AreEqual(0u, cubemap.TextureIndex, "The default texture index is zero");
        }

        /// <summary>
        /// The constructor must reject an invalid scene or id
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldRejectInvalidArguments()
        {
            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new Cubemap<CubemapDescription>(null, "cubemap", "cubemap"), "The scene must be specified");
            Assert.ThrowsExactly<ArgumentNullException>(() => new Cubemap<CubemapDescription>(scene, null, "cubemap"), "An id must be specified");
        }

        /// <summary>
        /// Reading a null description must be rejected
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_NullDescription_ShouldThrow()
        {
            // Arrange
            var cubemap = new Cubemap<CubemapDescription>(scene, "cubemap", "cubemap");

            // Act && Assert
            await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await cubemap.ReadAssets(null));
        }

        /// <summary>
        /// Reading a cubic box must queue the vertex and index buffers
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_CubicBox_ShouldInitializeBuffers()
        {
            // Arrange
            var cubemap = new Cubemap<CubemapDescription>(scene, "box", "box");

            // Act
            await cubemap.ReadAssets(CubemapDescription.Box(cubeTexturePath, 10f));
            game.BufferManager.CreateBuffers("box");

            // Assert
            Assert.IsTrue(cubemap.BuffersReady, "CreateBuffers must materialize the queued buffers");
        }

        /// <summary>
        /// Every geometry must build its buffers and the hemispheric map must use the plain textures
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_EveryGeometry_ShouldInitializeBuffers()
        {
            // Arrange
            var box = new Cubemap<CubemapDescription>(scene, "geo-box", "geo-box");
            var sphere = new Cubemap<CubemapDescription>(scene, "geo-sphere", "geo-sphere");
            var hemispheric = new Cubemap<CubemapDescription>(scene, "geo-hemispheric", "geo-hemispheric");

            // Act
            await box.ReadAssets(CubemapDescription.Box(cubeTexturePath, 10f));
            await sphere.ReadAssets(CubemapDescription.Sphere(cubeTexturePath, 10f));
            await hemispheric.ReadAssets(CubemapDescription.Hemispheric("horizon.dds", 5f));
            game.BufferManager.CreateBuffers("geo-box");
            game.BufferManager.CreateBuffers("geo-sphere");
            game.BufferManager.CreateBuffers("geo-hemispheric");

            // Assert
            Assert.IsTrue(box.BuffersReady, "The box geometry must build ready buffers");
            Assert.IsTrue(sphere.BuffersReady, "The sphere geometry must build ready buffers");
            Assert.IsTrue(hemispheric.BuffersReady, "The hemispheric geometry must build ready buffers");
        }

        /// <summary>
        /// Reversed faces must still build ready buffers
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_ReverseFaces_ShouldInitialize()
        {
            // Arrange
            var cubemap = new Cubemap<CubemapDescription>(scene, "reversed", "reversed");

            // Act
            await cubemap.ReadAssets(new CubemapDescription
            {
                CubicTexture = cubeTexturePath,
                Geometry = CubeMapGeometry.Sphere,
                IsCubic = true,
                ReverseFaces = true,
            });
            game.BufferManager.CreateBuffers("reversed");

            // Assert
            Assert.IsTrue(cubemap.BuffersReady, "Reversed faces must build ready buffers");
        }

        /// <summary>
        /// An unknown geometry enumeration must be rejected
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_BadGeometry_ShouldThrow()
        {
            // Arrange
            var cubemap = new Cubemap<CubemapDescription>(scene, "bad-geometry", "bad-geometry");

            // Act && Assert
            await Assert.ThrowsExactlyAsync<ArgumentException>(
                async () => await cubemap.ReadAssets(new CubemapDescription { Geometry = (CubeMapGeometry)99 }),
                "An unknown geometry must be rejected");
        }

        /// <summary>
        /// The texture index must round trip its value
        /// </summary>
        [TestMethod()]
        public void TextureIndex_ShouldRoundTrip()
        {
            // Arrange
            var cubemap = new Cubemap<CubemapDescription>(scene, "texture-index", "texture-index")
            {
                // Act
                TextureIndex = 3
            };

            // Assert
            Assert.AreEqual(3u, cubemap.TextureIndex, "The texture index must round trip");
        }

        /// <summary>
        /// The draw guards must skip unready, invisible and invalid-stage draws
        /// </summary>
        [TestMethod()]
        public async Task Draw_Guards_ShouldSkip()
        {
            // Arrange
            var unready = new Cubemap<CubemapDescription>(scene, "unready", "unready")
            {
                Visible = true
            };

            var cubemap = new Cubemap<CubemapDescription>(scene, "guards", "guards");
            await cubemap.ReadAssets(CubemapDescription.Box(cubeTexturePath, 10f));
            game.BufferManager.CreateBuffers("guards");

            // Act && Assert
            Assert.IsFalse(unready.Draw(CreateContext()), "A cube map without buffers must not draw");

            cubemap.Visible = false;
            Assert.IsFalse(cubemap.Draw(CreateContext()), "An invisible cube map must not draw");

            cubemap.Visible = true;
            Assert.IsFalse(cubemap.Draw(CreateContext(DrawerModes.None)), "A stage without the opaque flag must be rejected");
        }

        static DrawContext CreateMockedContext()
        {
            var camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600);
            camera.Update(game.GameTime);

            return new DrawContext
            {
                Camera = camera,
                DrawerMode = DrawerModes.OpaqueOnly | DrawerModes.Forward,
                PassContext = new PassContext { DeviceContext = new Mock<IEngineDeviceContext>().Object },
            };
        }

        /// <summary>
        /// A ready cubic cube map must draw through the cube map drawer
        /// </summary>
        [TestMethod()]
        public async Task Draw_Cubic_ShouldDraw()
        {
            // Arrange
            var cubemap = new Cubemap<CubemapDescription>(scene, "draw-cubic", "draw-cubic");
            await cubemap.ReadAssets(CubemapDescription.Box(cubeTexturePath, 10f));
            game.BufferManager.CreateBuffers("draw-cubic");
            cubemap.Visible = true;

            try
            {
                // Act
                var drawn = cubemap.Draw(CreateMockedContext());

                // Assert
                Assert.IsTrue(cubemap.BuffersReady, "The cube map buffers must be ready to draw");
                Assert.IsTrue(drawn, "A ready cubic cube map must draw");
            }
            finally
            {
                cubemap.Dispose();
            }
        }

        /// <summary>
        /// A ready plain cube map must draw through the sky map drawer
        /// </summary>
        [TestMethod()]
        public async Task Draw_Plain_ShouldDraw()
        {
            // Arrange
            var cubemap = new Cubemap<CubemapDescription>(scene, "draw-plain", "draw-plain");
            await cubemap.ReadAssets(CubemapDescription.Hemispheric([cubeTexturePath], 5f));
            game.BufferManager.CreateBuffers("draw-plain");
            cubemap.Visible = true;

            try
            {
                // Act
                var drawn = cubemap.Draw(CreateMockedContext());

                // Assert
                Assert.IsTrue(cubemap.BuffersReady, "The cube map buffers must be ready to draw");
                Assert.IsTrue(drawn, "A ready plain cube map must draw");
            }
            finally
            {
                cubemap.Dispose();
            }
        }

        /// <summary>
        /// Getting the state must copy the component values into the cube map state
        /// </summary>
        [TestMethod()]
        public async Task GetState_ShouldExposeState()
        {
            // Arrange
            var cubemap = new Cubemap<CubemapDescription>(scene, "state", "state");
            await cubemap.ReadAssets(CubemapDescription.Box(cubeTexturePath, 10f));
            cubemap.Active = true;
            cubemap.Visible = true;
            cubemap.TextureIndex = 2;

            // Act
            var state = cubemap.GetState() as CubemapState;

            // Assert
            Assert.IsNotNull(state, "The cube map must expose a cube map state");
            Assert.AreEqual("state", state.Name, "The name must carry through");
            Assert.IsTrue(state.Active, "The active flag must carry through");
            Assert.IsTrue(state.Visible, "The visible flag must carry through");
            Assert.AreEqual(cubemap.Usage, state.Usage, "The usage must carry through");
            Assert.AreEqual(cubemap.ProcessingLayer, state.ProcessingLayer, "The layer must carry through");
            Assert.IsNull(state.OwnerId, "A component without owner must expose no owner id");
            Assert.AreEqual(2u, state.TextureIndex, "The texture index must carry through");
        }

        /// <summary>
        /// Setting the state must apply every cube map state value
        /// </summary>
        [TestMethod()]
        public async Task SetState_ShouldApplyValues()
        {
            // Arrange
            var cubemap = new Cubemap<CubemapDescription>(scene, "apply", "apply");
            await cubemap.ReadAssets(CubemapDescription.Box(cubeTexturePath, 10f));

            // Act
            cubemap.SetState(new CubemapState
            {
                Name = "renamed",
                Active = false,
                Visible = false,
                ProcessingLayer = 3,
                TextureIndex = 5,
                OwnerId = "missing-owner",
            });

            // Assert
            Assert.AreEqual("renamed", cubemap.Name, "The name must be applied");
            Assert.IsFalse(cubemap.Active, "The active flag must be applied");
            Assert.IsFalse(cubemap.Visible, "The visible flag must be applied");
            Assert.AreEqual(3, cubemap.ProcessingLayer, "The layer must be applied");
            Assert.AreEqual(5u, cubemap.TextureIndex, "The texture index must be applied");
            Assert.IsNull(cubemap.Owner, "A missing owner must resolve to null");
        }

        /// <summary>
        /// A foreign or null state must be ignored
        /// </summary>
        [TestMethod()]
        public void SetState_ShouldIgnoreForeignState()
        {
            // Arrange
            var cubemap = new Cubemap<CubemapDescription>(scene, "foreign", "foreign");

            // Act
            cubemap.SetState(new ModelState { Name = "foreign" });
            cubemap.SetState(null);

            // Assert
            Assert.AreEqual("foreign", cubemap.Name, "The name must stay untouched");
        }

        /// <summary>
        /// Disposing must be safe and repeatable without assets
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeSafeWithoutAssets()
        {
            // Arrange
            var cubemap = new Cubemap<CubemapDescription>(scene, "disposed-fresh", "disposed-fresh");

            // Act
            cubemap.Dispose();
            cubemap.Dispose();

            // Assert
            Assert.IsFalse(cubemap.BuffersReady, "Disposing a fresh cube map must be safe and repeatable");
        }

        /// <summary>
        /// Disposing a read cube map must defer the buffer removal to the buffer manager
        /// </summary>
        [TestMethod()]
        public async Task Dispose_ShouldBeSafeAfterReadAssets()
        {
            // Arrange
            var cubemap = new Cubemap<CubemapDescription>(scene, "disposed", "disposed");
            await cubemap.ReadAssets(CubemapDescription.Box(cubeTexturePath, 10f));
            game.BufferManager.CreateBuffers("disposed");

            // Act
            cubemap.Dispose();
            cubemap.Dispose();

            // Assert
            Assert.IsTrue(cubemap.BuffersReady, "The buffer removal is deferred, so the descriptors stay ready");
        }
    }
}