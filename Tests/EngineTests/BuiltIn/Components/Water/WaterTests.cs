using Engine;
using Engine.BuiltIn.Components.Water;
using Engine.BuiltIn.Drawers;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Reflection;
using System.Threading.Tasks;
using WaterComponent = Engine.BuiltIn.Components.Water.Water;

namespace EngineTests.BuiltIn.Components.Water
{
    /// <summary>
    /// Tests for the water component
    /// </summary>
    /// <remarks>
    /// The water component builds an XZ plane and queues its buffers on read, so the tests
    /// cover the buffer initialization, the state mapping from the description, the draw
    /// guards, the successful draw and the disposition. The successful draw uses a mocked
    /// device context and the class is kept out of the parallel run, because the built in
    /// drawer shaders are cached process-wide per game and a real context would bind them.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    [DoNotParallelize]
    public class WaterTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Water unit testing game");

            //The drawers are cached process-wide and created with the static BuiltInShaders game, and
            //a drawer of another device fails the buffer bindings; point the shaders at this class's
            //game and clear the cache so this game owns the drawers it draws with
            BuiltInShaders.Initialize(game);
            var drawers = typeof(BuiltInShaders)
                .GetField("drawers", BindingFlags.NonPublic | BindingFlags.Static)
                .GetValue(null);
            drawers.GetType().GetMethod("Clear", Type.EmptyTypes).Invoke(drawers, null);

            scene = new Scene(game);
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
        /// A new water must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var water = new WaterComponent(scene, "water", "water");

            // Assert
            Assert.IsFalse(water.BuffersReady, "A new water has no ready buffers");
            Assert.IsNull(water.WaterState, "A new water has no water state");
        }

        /// <summary>
        /// The constructor must reject an invalid scene or id
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldRejectInvalidArguments()
        {
            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new WaterComponent(null, "water", "water"), "The scene must be specified");
            Assert.ThrowsExactly<ArgumentNullException>(() => new WaterComponent(scene, null, "water"), "An id must be specified");
        }

        /// <summary>
        /// Reading a null description must be rejected
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_NullDescription_ShouldThrow()
        {
            // Arrange
            var water = new WaterComponent(scene, "water", "water");

            // Act && Assert
            await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await water.ReadAssets(null));
        }

        /// <summary>
        /// Reading a default water must build the plane buffers and map the state
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_ShouldInitializeBuffersAndState()
        {
            // Arrange
            var water = new WaterComponent(scene, "water-read", "water-read");
            var description = WaterDescription.CreateDefault(100f, 0.5f);

            // Act
            await water.ReadAssets(description);
            game.BufferManager.CreateBuffers("water-read");

            // Assert
            Assert.IsTrue(water.BuffersReady, "CreateBuffers must materialize the queued buffers");
            Assert.IsNotNull(water.WaterState, "The read must expose a water state");
            Assert.AreEqual(description.BaseColor, water.WaterState.BaseColor, "The base color must carry through");
            Assert.AreEqual(description.WaveHeight, water.WaterState.WaveHeight, "The wave height must carry through");
            Assert.AreEqual(8u, water.WaterState.Steps, "The heightmap iterations must become the state steps");
            Assert.AreEqual(4u, water.WaterState.GeometryIterations, "The geometry iterations must carry through");
            Assert.AreEqual(6u, water.WaterState.ColorIterations, "The color iterations must carry through");
        }

        /// <summary>
        /// A calm description must map its wave values into the state
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_Calm_ShouldMapWaveValues()
        {
            // Arrange
            var water = new WaterComponent(scene, "water-calm", "water-calm");

            // Act
            await water.ReadAssets(WaterDescription.CreateCalm(50f, 0f));

            // Assert
            Assert.AreEqual(0.2f, water.WaterState.WaveHeight, "The calm wave height must carry through");
            Assert.AreEqual(1.5f, water.WaterState.WaveSpeed, "The calm wave speed must carry through");
            Assert.AreEqual(1f, water.WaterState.WaveChoppy, "The calm choppy value must carry through");
        }

        /// <summary>
        /// The draw guards must skip unready, invisible and invalid-stage draws
        /// </summary>
        [TestMethod()]
        public async Task Draw_Guards_ShouldSkip()
        {
            // Arrange
            var unready = new WaterComponent(scene, "water-unready", "water-unready")
            {
                Visible = true
            };

            var water = new WaterComponent(scene, "water-guards", "water-guards");
            await water.ReadAssets(WaterDescription.CreateDefault(10f, 0f));
            game.BufferManager.CreateBuffers("water-guards");

            // Act && Assert
            Assert.IsFalse(unready.Draw(CreateContext()), "A water without buffers must not draw");

            water.Visible = false;
            Assert.IsFalse(water.Draw(CreateContext()), "An invisible water must not draw");

            water.Visible = true;
            Assert.IsFalse(water.Draw(CreateContext(DrawerModes.None)), "A stage without the opaque flag must be rejected");
        }

        /// <summary>
        /// A ready and visible water must draw through the water drawer
        /// </summary>
        [TestMethod()]
        public async Task Draw_WhenReady_ShouldDraw()
        {
            // Arrange
            var water = new WaterComponent(scene, "water-draw", "water-draw");
            await water.ReadAssets(WaterDescription.CreateDefault(10f, 0f));
            game.BufferManager.CreateBuffers("water-draw");
            water.Visible = true;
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
                var drawn = water.Draw(context);

                // Assert
                Assert.IsTrue(water.BuffersReady, "The water buffers must be ready to draw");
                Assert.IsTrue(drawn, "A ready and visible water must draw");
            }
            finally
            {
                water.Dispose();
            }
        }

        /// <summary>
        /// Disposing must be safe and repeatable without assets
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeSafeWithoutAssets()
        {
            // Arrange
            var water = new WaterComponent(scene, "water-disposed-fresh", "water-disposed-fresh");

            // Act
            water.Dispose();
            water.Dispose();

            // Assert
            Assert.IsFalse(water.BuffersReady, "Disposing a fresh water must be safe and repeatable");
        }

        /// <summary>
        /// Disposing a read water must defer the buffer removal to the buffer manager
        /// </summary>
        [TestMethod()]
        public async Task Dispose_ShouldBeSafeAfterReadAssets()
        {
            // Arrange
            var water = new WaterComponent(scene, "water-disposed", "water-disposed");
            await water.ReadAssets(WaterDescription.CreateDefault(10f, 0f));
            game.BufferManager.CreateBuffers("water-disposed");

            // Act
            water.Dispose();
            water.Dispose();

            // Assert
            Assert.IsTrue(water.BuffersReady, "The buffer removal is deferred, so the descriptors stay ready");
        }

        /// <summary>
        /// A scene that lets the tests replace its camera to cross the water plane
        /// </summary>
        sealed class CameraScene(Game game) : Scene(game)
        {
            public void SetCamera(Camera camera) => Camera = camera;
        }

        /// <summary>
        /// Diving below the plane must apply the underwater effects and surfacing must restore them
        /// </summary>
        [TestMethod()]
        public async Task LateUpdate_Underwater_ShouldApplyAndRestoreEffects()
        {
            // Arrange
            var testScene = new CameraScene(game);
            var waterColor = new Color4(0.2f, 0.4f, 0.6f, 0.8f);
            var water = new WaterComponent(testScene, "water-underwater", "water-underwater");
            await water.ReadAssets(new WaterDescription
            {
                PlaneHeight = 0f,
                WaterColor = waterColor,
                UnderwaterEnabled = true,
            });

            var above = Camera.CreateOrtho(new Vector3(0, 5, -10), Vector3.UnitZ, 800, 600);
            above.Update(game.GameTime);
            testScene.SetCamera(above);

            var ambientUp = testScene.Lights.HemisphericLigth.AmbientUp;
            var ambientDown = testScene.Lights.HemisphericLigth.AmbientDown;
            var fogRange = testScene.Lights.FogRange;
            var background = testScene.GameEnvironment.Background;

            // Act: dive
            var below = Camera.CreateOrtho(new Vector3(0, -5, -10), Vector3.UnitZ, 800, 600);
            below.Update(game.GameTime);
            testScene.SetCamera(below);
            water.LateUpdate(default);

            // Assert: the effects are applied
            Assert.IsTrue(testScene.Lights.FogRange > fogRange, "The fog must be enabled underwater");
            Assert.AreEqual(Color3.Black, testScene.Lights.HemisphericLigth.AmbientUp, "The ambient up must be black underwater");
            Assert.AreEqual((Color3)(waterColor.ToVector3() * 1.5f), testScene.Lights.HemisphericLigth.AmbientDown, "The ambient down must take the water color");
            Assert.AreEqual(waterColor * 0.26f, testScene.GameEnvironment.Background, "The background must take the water tint");

            // Act: surface
            testScene.SetCamera(above);
            water.LateUpdate(default);

            // Assert: the effects are restored
            Assert.AreEqual(fogRange, testScene.Lights.FogRange, "The fog must be restored on surfacing");
            Assert.AreEqual(ambientUp, testScene.Lights.HemisphericLigth.AmbientUp, "The ambient up must be restored on surfacing");
            Assert.AreEqual(ambientDown, testScene.Lights.HemisphericLigth.AmbientDown, "The ambient down must be restored on surfacing");
            Assert.AreEqual(background, testScene.GameEnvironment.Background, "The background must be restored on surfacing");
        }

        /// <summary>
        /// The underwater effects must stay untouched when the feature is disabled
        /// </summary>
        [TestMethod()]
        public async Task LateUpdate_UnderwaterDisabled_ShouldNotApplyEffects()
        {
            // Arrange
            var testScene = new CameraScene(game);
            var water = new WaterComponent(testScene, "water-underwater-off", "water-underwater-off");
            await water.ReadAssets(new WaterDescription
            {
                PlaneHeight = 0f,
                UnderwaterEnabled = false,
            });

            var below = Camera.CreateOrtho(new Vector3(0, -5, -10), Vector3.UnitZ, 800, 600);
            below.Update(game.GameTime);
            testScene.SetCamera(below);

            // Act
            water.LateUpdate(default);

            // Assert
            Assert.AreEqual(0f, testScene.Lights.FogRange, "The fog must stay untouched when the feature is disabled");
            Assert.AreEqual(Color4.Black, testScene.GameEnvironment.Background, "The background must stay untouched when the feature is disabled");
        }
    }
}