using Engine;
using Engine.BuiltIn.Components.Flares;
using Engine.BuiltIn.Drawers;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Reflection;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Flares
{
    /// <summary>
    /// Tests for the lens flare component with its sprites loaded
    /// </summary>
    /// <remarks>
    /// The flare sprites build their buffers through the scene component factory, so the reads are
    /// launched in a Task.Run and awaited with a blocking wait (async continuations are lost on the
    /// thread pool after the D3D device creation). The draws use a mocked device context: the built
    /// in shader statics are shared across the game instances of the suite, so a real context could
    /// bind a buffer of another device and fault.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    [DoNotParallelize]
    public class LensFlareAssetsTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Lens flare assets unit testing game");

            //The sprite drawers are cached process-wide with the game that first requested them,
            //and the sprite draw fails when the cached drawer belongs to another device;
            //the cache is cleared so this class's game owns the drawers it draws with
            var drawers = typeof(BuiltInShaders)
                .GetField("drawers", BindingFlags.NonPublic | BindingFlags.Static)
                .GetValue(null);
            drawers.GetType().GetMethod("Clear", System.Type.EmptyTypes).Invoke(drawers, null);

            scene = new Scene(game);
        }

        const int ReadAssetsTimeoutMs = 30_000;

        static void RunSync(Task task)
        {
            if (!task.Wait(ReadAssetsTimeoutMs))
            {
                Assert.Fail($"The operation did not complete within {ReadAssetsTimeoutMs}ms: the thread pool work items are not scheduled after the game creation");
            }

            task.GetAwaiter().GetResult();
        }

        static LensFlareDescription Description(bool withFlares = true)
        {
            //Font.png lives in the Resources folder of the output directory, as in the sprite tests
            return new LensFlareDescription
            {
                ContentPath = "Resources",
                GlowTexture = "Font.png",
                Flares = withFlares
                ? [new LensFlareArtifact(0.25f, 1.5f, new Color3(0.8f, 0.4f, 0.2f), "Font.png"), new LensFlareArtifact(0.5f, 2.5f, new Color3(0.2f, 0.4f, 0.8f), "Font.png")]
                : null,
            };
        }

        LensFlare ReadFlare(string name, bool withFlares = true)
        {
            var flare = new LensFlare(scene, name, name);
            RunSync(flare.ReadAssets(Description(withFlares)));

            //The sprite buffers must be processed for the sprites to be ready to draw
            game.BufferManager.CreateBuffers("lens flare asset tests");

            return flare;
        }

        /// <summary>
        /// Enabling a key light facing the camera and updating must enable the flares and draw them
        /// </summary>
        [TestMethod()]
        public void Update_WithAFrontLight_ShouldEnableTheFlares()
        {
            // Arrange
            var flare = ReadFlare("front flares");
            scene.Camera.Update(game.GameTime);
            scene.Lights.KeyLight.Enabled = true;
            scene.Lights.KeyLight.Direction = new Vector3(0f, 0f, -1f);
            scene.Lights.KeyLight.Brightness = 1f;
            var device = new Mock<IEngineDeviceContext>();
            var context = new DrawContext
            {
                Camera = scene.Camera,
                DrawerMode = DrawerModes.Forward | DrawerModes.TransparentOnly,
                PassContext = new PassContext { DeviceContext = device.Object },
                Lights = scene.Lights,
            };

            try
            {
                // Act
                flare.Update(new UpdateContext { GameTime = game.GameTime });
                var drawn = flare.Draw(context);
                var opaque = flare.Draw(new DrawContext
                {
                    Camera = scene.Camera,
                    DrawerMode = DrawerModes.Forward | DrawerModes.OpaqueOnly,
                    PassContext = new PassContext { DeviceContext = device.Object },
                    Lights = scene.Lights,
                });

                // Assert
                Assert.IsTrue(drawn, "The glow and the flare sprites must draw in the transparent forward stage");
                Assert.IsFalse(opaque, "The additive flares must not draw in the opaque stage");
            }
            finally
            {
                flare.Dispose();
            }
        }

        /// <summary>
        /// A lens flare read without flares must build only the glow sprite
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithoutFlares_ShouldBuildOnlyTheGlow()
        {
            // Arrange
            var flare = ReadFlare("glow only", withFlares: false);
            scene.Camera.Update(game.GameTime);
            scene.Lights.KeyLight.Enabled = true;
            scene.Lights.KeyLight.Direction = new Vector3(0f, 0f, -1f);
            scene.Lights.KeyLight.Brightness = 1f;
            var device = new Mock<IEngineDeviceContext>();

            try
            {
                // Act
                flare.Update(new UpdateContext { GameTime = game.GameTime });
                var drawn = flare.Draw(new DrawContext
                {
                    Camera = scene.Camera,
                    DrawerMode = DrawerModes.Forward | DrawerModes.TransparentOnly,
                    PassContext = new PassContext { DeviceContext = device.Object },
                    Lights = scene.Lights,
                });

                // Assert
                Assert.IsTrue(flare.Visible, "The flare must start visible as the description says");
                Assert.IsTrue(drawn, "The glow sprite must draw in the transparent forward stage");
            }
            finally
            {
                flare.Dispose();
            }
        }

        /// <summary>
        /// Reading the assets must keep the flare ready but the flares disabled until the update
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldKeepTheFlaresDisabledUntilTheUpdate()
        {
            // Arrange
            var flare = ReadFlare("read only");
            var device = new Mock<IEngineDeviceContext>();

            try
            {
                // Act
                var drawn = flare.Draw(new DrawContext
                {
                    Camera = scene.Camera,
                    DrawerMode = DrawerModes.Forward | DrawerModes.TransparentOnly,
                    PassContext = new PassContext { DeviceContext = device.Object },
                    Lights = scene.Lights,
                });

                // Assert
                Assert.IsTrue(flare.Visible, "The flare must start visible as the description says");
                Assert.IsFalse(drawn, "The flares stay disabled until an update enables them");
            }
            finally
            {
                flare.Dispose();
            }
        }
    }
}