using Engine;
using Engine.BuiltIn.Components.Particles;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.Components.Particles
{
    /// <summary>
    /// Tests for the CPU particle system
    /// </summary>
    /// <remarks>
    /// The system needs a real texture to build the buffer and the drawer, so the tests load the
    /// test font image and cover the creation, the emission update, the draw guards, the
    /// parameter accessors and the summary string.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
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

            scene = new Scene(game);
            scene.Camera.Update(game.GameTime);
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
            BlendMode = BlendModes.Additive,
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

        static DrawContext CreateContext(DrawerModes mode = DrawerModes.None)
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