using Engine;
using Engine.BuiltIn.Components.Particles;
using Engine.BuiltIn.Drawers;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests.BuiltIn.Components.Particles
{
    /// <summary>
    /// Tests for the CPU particle system
    /// </summary>
    /// <remarks>
    /// The system needs a real texture to build the buffer and the drawer, so the tests load the
    /// test font image, point the shader cache at this class's game and cover the creation, the
    /// emission update, the draw guards, the particle upload, the write error recovery, the
    /// parameter accessors and the summary string.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    [DoNotParallelize]
    public class ParticleSystemCpuTests
    {
        const string ContentPath = "Resources";
        const string TextureName = "Font.png";

        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("CPU particle system unit testing game");

            //The shaders, constant buffers and drawers are cached process-wide and created with
            //the static BuiltInShaders graphics; point the shaders at this class's game and drop
            //the cache so this game owns every resource it draws with
            BuiltInShaders.Initialize(game);
            BuiltInShaders.DisposeResources();

            scene = new Scene(game);
            scene.Camera.Update(game.GameTime);
        }

        [ClassCleanup()]
        public static void Cleanup()
        {
            //Leave the process-wide shader cache empty so the next drawing class recreates its
            //resources against its own game instead of inheriting the resources of this game
            BuiltInShaders.DisposeResources();
        }

        static ParticleSystemDescription Description() => new()
        {
            Name = "CpuSparks",
            ContentPath = ContentPath,
            TextureName = TextureName,
            MaxDuration = 1f,
            MaxDurationRandomness = 0.5f,
            MinHorizontalVelocity = -2f,
            MaxHorizontalVelocity = 2f,
            MinVerticalVelocity = -3f,
            MaxVerticalVelocity = 3f,
            MinRotateSpeed = -1f,
            MaxRotateSpeed = 1f,
            MinStartSize = 0.25f,
            MaxStartSize = 0.75f,
            MinEndSize = 0.5f,
            MaxEndSize = 1.5f,
            Gravity = new Vector3(0f, -9.8f, 0f),
            EndVelocity = 4f,
            MinColor = new Color4(0f, 0f, 0f, 0f),
            MaxColor = new Color4(1f, 1f, 1f, 1f),
            //The alpha flag keeps the system classified as transparent so the transparent
            //drawing stage accepts it
            BlendMode = BlendModes.Alpha,
            EmitterVelocitySensitivity = 0.5f,
        };

        static ParticleEmitter Emitter() => new()
        {
            Name = "sparks",
            Position = Vector3.Zero,
            Velocity = Vector3.Up,
            Scale = 1f,
            EmissionRate = 1f,
            Duration = 5f,
            InfiniteDuration = false,
            MaximumDistance = 100f,
            Distance = 0f,
        };

        static DrawContext CreateContext(DrawerModes mode = DrawerModes.None, IEngineDeviceContext device = null)
        {
            var camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600);
            camera.Update(game.GameTime);

            return new DrawContext
            {
                Camera = camera,
                DrawerMode = mode,
                PassContext = new PassContext { DeviceContext = device ?? game.Graphics.ImmediateContext },
            };
        }

        static Mock<IGameTime> GameTime(float elapsedSeconds)
        {
            var mock = new Mock<IGameTime>();
            mock.SetupGet(t => t.ElapsedSeconds).Returns(elapsedSeconds);
            return mock;
        }

        /// <summary>
        /// The factory must initialize the system from the description and the emitter
        /// </summary>
        [TestMethod()]
        public void Create_ShouldInitializeTheSystem()
        {
            // Arrange
            var emitter = Emitter();

            // Act
            var system = ParticleSystemCpu.Create(scene, "sparks-cpu", Description(), emitter);

            try
            {
                // Assert
                Assert.AreEqual("sparks-cpu", system.Name, "The name must round trip");
                Assert.AreSame(emitter, system.Emitter, "The emitter must be the one given to the factory");
                Assert.IsNotNull(system.Texture, "The texture must be loaded");
                Assert.AreEqual(1u, system.TextureCount, "A single texture name must count one texture");
                Assert.AreEqual(1u, system.MaxConcurrentParticles, "One second of duration at one emission per second must allow one particle");
                Assert.AreEqual(6f, system.TimeToEnd, "The time to end must add the emitter duration and the particle duration");
                Assert.IsTrue(system.Active, "An active emitter keeps the system active");
                Assert.IsFalse(system.IsWriteError, "A fresh system has no write error");
            }
            finally
            {
                system.Dispose();
            }
        }

        /// <summary>
        /// The first update must emit one particle while the emitter is active
        /// </summary>
        [TestMethod()]
        public void Update_ShouldEmitTheFirstParticle()
        {
            // Arrange
            var system = ParticleSystemCpu.Create(scene, "sparks-cpu", Description(), Emitter());

            try
            {
                // Act
                system.Update(new UpdateContext { GameTime = game.GameTime });

                // Assert
                Assert.AreEqual(1u, system.ActiveParticles, "The first update must emit one particle");
                Assert.IsTrue(system.Active, "The system must stay active after the emission");
            }
            finally
            {
                system.Dispose();
            }
        }

        /// <summary>
        /// Drawing must be skipped while no particle is active
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipWithoutActiveParticles()
        {
            // Arrange
            var system = ParticleSystemCpu.Create(scene, "sparks-cpu", Description(), Emitter());

            try
            {
                // Act
                var drawn = system.Draw(CreateContext(DrawerModes.OpaqueOnly));

                // Assert
                Assert.IsFalse(drawn, "A system without particles draws nothing");
            }
            finally
            {
                system.Dispose();
            }
        }

        /// <summary>
        /// Drawing must be skipped when the drawer mode is invalid
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipInvalidDrawerMode()
        {
            // Arrange
            var system = ParticleSystemCpu.Create(scene, "sparks-cpu", Description(), Emitter());

            try
            {
                system.Update(new UpdateContext { GameTime = game.GameTime });

                // Act
                var drawn = system.Draw(CreateContext(DrawerModes.None));

                // Assert
                Assert.IsFalse(drawn, "An invalid drawer mode must skip the draw");
                Assert.IsFalse(system.IsWriteError, "A skipped draw must not report a write error");
            }
            finally
            {
                system.Dispose();
            }
        }

        /// <summary>
        /// Setting new parameters must replace them and refresh the emitter bounds
        /// </summary>
        [TestMethod()]
        public void SetParameters_ShouldReplaceAndRefreshBounds()
        {
            // Arrange
            var emitter = Emitter();
            var system = ParticleSystemCpu.Create(scene, "sparks-cpu", Description(), emitter);

            try
            {
                var originalBounds = emitter.GetBoundingBox();
                var replacement = new ParticleSystemParams(Description())
                {
                    MaxDuration = 10f,
                };

                // Act
                system.SetParameters(replacement);

                // Assert
                Assert.AreEqual(10f, system.GetParameters().MaxDuration, "The replacement parameters must round trip");
                Assert.AreNotEqual(originalBounds.Minimum, emitter.GetBoundingBox().Minimum, "The emitter bounds must refresh with the new parameters");
            }
            finally
            {
                system.Dispose();
            }
        }

        /// <summary>
        /// The summary string must expose the particle counts
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldSummarizeTheState()
        {
            // Arrange
            var system = ParticleSystemCpu.Create(scene, "sparks-cpu", Description(), Emitter());

            try
            {
                // Act
                var summary = system.ToString();

                // Assert
                Assert.Contains("Count: 0", summary, "The summary must expose the active particle count");
                Assert.Contains("ToEnd:", summary, "The summary must expose the time to end");
            }
            finally
            {
                system.Dispose();
            }
        }

        /// <summary>
        /// The update must count the emission time down from the time to end
        /// </summary>
        [TestMethod()]
        public void Update_ShouldCountDownTheTimeToEnd()
        {
            // Arrange
            var system = ParticleSystemCpu.Create(scene, "sparks-cpu", Description(), Emitter());

            try
            {
                // Act
                system.Update(new UpdateContext { GameTime = GameTime(1f).Object });

                // Assert
                Assert.AreEqual(1f, system.Emitter.ElapsedTime, "The emitter must hold the frame elapsed time");
                Assert.AreEqual(4f, system.Emitter.Duration, "The emitter duration must consume the elapsed time");
                Assert.AreEqual(5f, system.TimeToEnd, "The time to end must consume the emitter elapsed time");
                Assert.AreEqual(1u, system.ActiveParticles, "The first update must emit one particle");
                Assert.IsTrue(system.Active, "The system must stay active while the time to end is positive");
            }
            finally
            {
                system.Dispose();
            }
        }

        /// <summary>
        /// The emission index must wrap around instead of growing past the particle buffer
        /// </summary>
        [TestMethod()]
        public void Update_ShouldWrapTheParticleIndexWhenFull()
        {
            // Arrange
            var description = Description();
            description.MaxDuration = 3f;
            var system = ParticleSystemCpu.Create(scene, "sparks-cpu", description, Emitter());

            try
            {
                Assert.AreEqual(3u, system.MaxConcurrentParticles, "Three seconds of duration at one emission per second must allow three particles");

                // Act
                for (var i = 0; i < 4; i++)
                {
                    system.Update(new UpdateContext { GameTime = GameTime(1f).Object });
                }

                // Assert
                Assert.AreEqual(3u, system.ActiveParticles, "The index must wrap at the buffer length instead of growing past it");
                Assert.AreEqual(4f, system.TimeToEnd, "Four seconds of elapsed time must consume the time to end");
            }
            finally
            {
                system.Dispose();
            }
        }

        /// <summary>
        /// Drawing a transparent stage system must upload the particles and draw them
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldUploadAndDrawTheParticles()
        {
            // Arrange
            var system = ParticleSystemCpu.Create(scene, "sparks-cpu", Description(), Emitter());
            system.Update(new UpdateContext { GameTime = game.GameTime });

            try
            {
                // Act
                var firstDraw = system.Draw(CreateContext(DrawerModes.TransparentOnly));
                //The second draw must reuse the uploaded buffer without failing
                var secondDraw = system.Draw(CreateContext(DrawerModes.TransparentOnly));

                // Assert
                Assert.IsTrue(firstDraw, "The transparent stage must upload and draw the emitted particle");
                Assert.IsTrue(secondDraw, "The uploaded buffer must keep drawing");
                Assert.IsFalse(system.IsWriteError, "A successful upload must not report a write error");
            }
            finally
            {
                system.Dispose();
            }
        }

        /// <summary>
        /// A failed particle upload must report a write error and the retry must recover
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldReportWriteErrorAndRecover()
        {
            // Arrange
            var system = ParticleSystemCpu.Create(scene, "sparks-cpu", Description(), Emitter());
            system.Update(new UpdateContext { GameTime = game.GameTime });

            try
            {
                // Act
                //A mocked device context cannot upload the discard buffer, so the write must fail
                var failedDraw = system.Draw(CreateContext(DrawerModes.TransparentOnly, new Mock<IEngineDeviceContext>().Object));

                // Assert
                Assert.IsFalse(failedDraw, "A failed buffer upload must skip the draw");
                Assert.IsTrue(system.IsWriteError, "The failed upload must report a write error");
                Assert.Contains("write failed", system.WriteError, "The write error must explain the failed upload");

                // Act again with the real device: the pending particles must upload and clear the error
                var recoveredDraw = system.Draw(CreateContext(DrawerModes.TransparentOnly));

                // Assert
                Assert.IsTrue(recoveredDraw, "The retry with a working device must draw the particles");
                Assert.IsFalse(system.IsWriteError, "The successful retry must clear the write error");
            }
            finally
            {
                system.Dispose();
            }
        }

        /// <summary>
        /// Disposing must be safe and repeatable
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeSafeAndRepeatable()
        {
            // Arrange
            var system = ParticleSystemCpu.Create(scene, "sparks-cpu", Description(), Emitter());

            // Act
            system.Dispose();
            system.Dispose();

            // Assert
            Assert.IsFalse(system.IsWriteError, "Disposing must not leave a write error");
        }
    }
}