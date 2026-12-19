using Engine;
using Engine.BuiltIn.Components.Skies;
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

namespace EngineTests.BuiltIn.Components.Skies
{
    /// <summary>
    /// Tests for the sky plane component
    /// </summary>
    /// <remarks>
    /// The sky plane builds a curve plane and requests two cloud textures on read, so the
    /// tests cover the buffer initialization, the description mapping, the update path
    /// without lights, the draw guards, the successful draw and the disposition. The
    /// successful draw uses a mocked device context and the class is kept out of the
    /// parallel run, because the built in drawer shaders are cached process-wide per game.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    [DoNotParallelize]
    public class SkyPlaneTests
    {
        static Game game;
        static string contentFolder;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("SkyPlane unit testing game");

            //The drawers are cached process-wide and created with the static BuiltInShaders game, and
            //a drawer of another device fails the buffer bindings; point the shaders at this class's
            //game and clear the cache so this game owns the drawers it draws with
            BuiltInShaders.Initialize(game);
            var drawers = typeof(BuiltInShaders)
                .GetField("drawers", BindingFlags.NonPublic | BindingFlags.Static)
                .GetValue(null);
            drawers.GetType().GetMethod("Clear", Type.EmptyTypes).Invoke(drawers, null);

            scene = new Scene(game);

            //The texture array content resolves against the file system, so dummy files are created once
            if (contentFolder == null)
            {
                contentFolder = Path.Combine(Path.GetTempPath(), "SkyPlaneTests_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(contentFolder);
                File.WriteAllText(Path.Combine(contentFolder, "clouds1.png"), "dummy");
                File.WriteAllText(Path.Combine(contentFolder, "clouds2.png"), "dummy");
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

        static SkyPlaneDescription CreateDescription()
        {
            return new SkyPlaneDescription
            {
                ContentPath = contentFolder,
                Texture1Name = "clouds1.png",
                Texture2Name = "clouds2.png",
                MaxBrightness = 0.5f,
                MinBrightness = 0.1f,
                FadingDistance = 25f,
                Velocity = 2f,
                PerturbationScale = 0.4f,
            };
        }

        /// <summary>
        /// A new sky plane must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var sky = new SkyPlane(scene, "sky", "sky");

            // Assert
            Assert.IsFalse(sky.BuffersReady, "A new sky plane has no ready buffers");
            Assert.AreEqual(Vector2.Zero, sky.FirstLayerTranslation, "The first layer translation defaults to zero");
            Assert.AreEqual(Vector2.Zero, sky.SecondLayerTranslation, "The second layer translation defaults to zero");
            Assert.AreEqual(0f, sky.Velocity, "The velocity defaults to zero");
        }

        /// <summary>
        /// The constructor must reject an invalid scene or id
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldRejectInvalidArguments()
        {
            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new SkyPlane(null, "sky", "sky"), "The scene must be specified");
            Assert.ThrowsExactly<ArgumentNullException>(() => new SkyPlane(scene, null, "sky"), "An id must be specified");
        }

        /// <summary>
        /// Reading a null description must be rejected
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_NullDescription_ShouldThrow()
        {
            // Arrange
            var sky = new SkyPlane(scene, "sky", "sky");

            // Act && Assert
            await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await sky.ReadAssets(null));
        }

        /// <summary>
        /// Reading a sky plane must build the curve plane buffers and map the description
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_ShouldInitialize()
        {
            // Arrange
            var sky = new SkyPlane(scene, "sky-read", "sky-read");

            // Act
            await sky.ReadAssets(CreateDescription());
            game.BufferManager.CreateBuffers("sky-read");

            // Assert
            Assert.IsTrue(sky.BuffersReady, "CreateBuffers must materialize the queued buffers");
            Assert.AreEqual(0.5f, sky.MaxBrightness, "The max brightness must carry through");
            Assert.AreEqual(0.1f, sky.MinBrightness, "The min brightness must carry through");
            Assert.AreEqual(25f, sky.FadingDistance, "The fading distance must carry through");
            Assert.AreEqual(2f, sky.Velocity, "The velocity must carry through");
            Assert.AreEqual(0.4f, sky.PerturbationScale, "The perturbation scale must carry through");
            Assert.AreEqual(Color3.White, sky.CloudsBaseColor, "The clouds base color must carry through");
        }

        /// <summary>
        /// Updating without a key light must keep the public configuration untouched
        /// </summary>
        [TestMethod()]
        public async Task Update_ShouldKeepConfigurationWithoutLights()
        {
            // Arrange
            var sky = new SkyPlane(scene, "sky-update", "sky-update");
            await sky.ReadAssets(CreateDescription());
            sky.FirstLayerTranslation = new Vector2(1f, 0f);
            sky.SecondLayerTranslation = new Vector2(0f, 2f);

            // Act
            sky.Update(new UpdateContext { GameTime = game.GameTime });

            // Assert
            Assert.AreEqual(new Vector2(1f, 0f), sky.FirstLayerTranslation, "The update must not overwrite the public translation");
            Assert.AreEqual(new Vector2(0f, 2f), sky.SecondLayerTranslation, "The update must not overwrite the public translation");
            Assert.AreEqual(2f, sky.Velocity, "The update must not overwrite the velocity");
        }

        /// <summary>
        /// The draw guards must skip unready, invisible and invalid-stage draws
        /// </summary>
        [TestMethod()]
        public async Task Draw_Guards_ShouldSkip()
        {
            // Arrange
            var unready = new SkyPlane(scene, "sky-unready", "sky-unready");

            // Act && Assert
            Assert.IsFalse(unready.Draw(CreateContext()), "A sky plane without buffers must not draw");

            var sky = new SkyPlane(scene, "sky-guards", "sky-guards");
            await sky.ReadAssets(CreateDescription());
            game.BufferManager.CreateBuffers("sky-guards");

            sky.Visible = false;
            Assert.IsFalse(sky.Draw(CreateContext()), "An invisible sky plane must not draw");

            sky.Visible = true;
            Assert.IsFalse(sky.Draw(CreateContext(DrawerModes.None)), "A stage without the opaque flag must be rejected");
        }

        /// <summary>
        /// A ready and visible sky plane must draw through the clouds drawer
        /// </summary>
        [TestMethod()]
        public async Task Draw_WhenReady_ShouldDraw()
        {
            // Arrange
            var sky = new SkyPlane(scene, "sky-draw", "sky-draw");
            await sky.ReadAssets(CreateDescription());
            game.BufferManager.CreateBuffers("sky-draw");
            sky.Visible = true;
            var camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600);
            camera.Update(game.GameTime);
            var context = new DrawContext
            {
                Camera = camera,
                DrawerMode = DrawerModes.OpaqueOnly | DrawerModes.Forward,
                PassContext = new PassContext { DeviceContext = new Mock<IEngineDeviceContext>().Object },
            };

            try
            {
                // Act
                var drawn = sky.Draw(context);

                // Assert
                Assert.IsTrue(sky.BuffersReady, "The sky plane buffers must be ready to draw");
                Assert.IsTrue(drawn, "A ready and visible sky plane must draw");
            }
            finally
            {
                sky.Dispose();
            }
        }

        /// <summary>
        /// Disposing must be safe and repeatable without assets
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeSafeWithoutAssets()
        {
            // Arrange
            var sky = new SkyPlane(scene, "sky-disposed-fresh", "sky-disposed-fresh");

            // Act
            sky.Dispose();
            sky.Dispose();

            // Assert
            Assert.IsFalse(sky.BuffersReady, "Disposing a fresh sky plane must be safe and repeatable");
        }

        /// <summary>
        /// Disposing a read sky plane must defer the buffer removal to the buffer manager
        /// </summary>
        [TestMethod()]
        public async Task Dispose_ShouldBeSafeAfterReadAssets()
        {
            // Arrange
            var sky = new SkyPlane(scene, "sky-disposed", "sky-disposed");
            await sky.ReadAssets(CreateDescription());
            game.BufferManager.CreateBuffers("sky-disposed");

            // Act
            sky.Dispose();
            sky.Dispose();

            // Assert
            Assert.IsTrue(sky.BuffersReady, "The buffer removal is deferred, so the descriptors stay ready");
        }
    }
}