using Engine;
using Engine.BuiltIn.Components.Particles;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

namespace EngineTests.BuiltIn.Components.Particles
{
    /// <summary>
    /// Tests for the particle manager holding real CPU particle systems
    /// </summary>
    /// <remarks>
    /// The CPU systems load the test font texture, so these tests cover the registration,
    /// the distance sorting, the update lifecycle, the draw loop, the culling and the
    /// disposition of the registered systems.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ParticleManagerSystemTests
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
            game ??= new Game("Particle manager systems unit testing game");

            scene = new Scene(game);
            scene.Camera.Update(game.GameTime);
        }

        static ParticleSystemDescription Description(float maxDuration = 1f) => new()
        {
            Name = "Sparks",
            ContentPath = ContentPath,
            TextureName = TextureName,
            MaxDuration = maxDuration,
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

        static ParticleEmitter Emitter(float distance = 0f, float duration = 5f) => new()
        {
            Name = "sparks",
            Position = Vector3.Zero,
            Velocity = Vector3.Up,
            Scale = 1f,
            EmissionRate = 1f,
            Duration = duration,
            InfiniteDuration = false,
            MaximumDistance = 100f,
            Distance = distance,
        };

        ParticleManager CreateManager(string name = "particles")
        {
            return new ParticleManager(scene, name, name);
        }

        /// <summary>
        /// Adding a CPU system must register it and count its particles
        /// </summary>
        [TestMethod()]
        public void AddParticleSystem_ShouldRegisterTheSystem()
        {
            // Arrange
            var manager = CreateManager();
            var emitter = Emitter();

            try
            {
                // Act
                var system = manager.AddParticleSystem("sparks-cpu", ParticleSystemTypes.CPU, Description(), emitter);

                // Assert
                Assert.IsNotNull(system, "The factory must return the new system");
                Assert.AreEqual(1u, manager.Count, "The manager must count one system");
                Assert.AreEqual(system.MaxConcurrentParticles, manager.AllocatedParticleCount, "The allocated count must follow the system capacity");
                Assert.AreSame(system, manager.GetParticleSystem(0), "The system must be reachable by index");
                Assert.AreSame(system, manager.GetParticleSystem("SPARKS-CPU"), "The system must be reachable by a case insensitive name");
            }
            finally
            {
                manager.Dispose();
            }
        }

        /// <summary>
        /// The typed add overload must build the name from the manager, type and description
        /// </summary>
        [TestMethod()]
        public void AddParticleSystem_ByType_ShouldComposeTheName()
        {
            // Arrange
            var manager = CreateManager("fx");

            try
            {
                // Act
                var system = manager.AddParticleSystem(ParticleSystemTypes.CPU, Description(), Emitter());

                // Assert
                Assert.AreEqual("fx.CPU.Sparks", system.Name, "The typed overload must compose the system name");
                Assert.AreSame(system, manager.GetParticleSystem("fx.CPU.Sparks"), "The composed name must resolve");
            }
            finally
            {
                manager.Dispose();
            }
        }

        /// <summary>
        /// The systems must be exposed sorted by descending emitter distance
        /// </summary>
        [TestMethod()]
        public void ParticleSystems_ShouldSortByDescendingDistance()
        {
            // Arrange
            var manager = CreateManager();

            try
            {
                manager.AddParticleSystem("near", ParticleSystemTypes.CPU, Description(), Emitter(distance: 10f));
                manager.AddParticleSystem("far", ParticleSystemTypes.CPU, Description(), Emitter(distance: 50f));

                // Act
                var systems = manager.ParticleSystems.ToList();

                // Assert
                Assert.HasCount(2, systems, "Both systems must be exposed");
                Assert.AreEqual("far", systems[0].Name, "The farthest system must come first");
                Assert.AreEqual("near", systems[1].Name, "The nearest system must come last");
            }
            finally
            {
                manager.Dispose();
            }
        }

        /// <summary>
        /// Updating must keep an active system registered
        /// </summary>
        [TestMethod()]
        public void Update_ShouldKeepTheActiveSystem()
        {
            // Arrange
            var manager = CreateManager();

            try
            {
                manager.AddParticleSystem("sparks-cpu", ParticleSystemTypes.CPU, Description(), Emitter());

                // Act
                manager.Update(new UpdateContext { GameTime = game.GameTime });

                // Assert
                Assert.AreEqual(1u, manager.Count, "An active system must survive the update");
            }
            finally
            {
                manager.Dispose();
            }
        }

        /// <summary>
        /// Updating must dispose a system whose emitter and time to end expired
        /// </summary>
        [TestMethod()]
        public void Update_ShouldRemoveTheInactiveSystem()
        {
            // Arrange
            var manager = CreateManager();

            try
            {
                manager.AddParticleSystem("sparks-cpu", ParticleSystemTypes.CPU, Description(maxDuration: 0f), Emitter(duration: 0f));

                // Act
                manager.Update(new UpdateContext { GameTime = game.GameTime });

                // Assert
                Assert.AreEqual(0u, manager.Count, "An inactive system must be removed");
                Assert.AreEqual(0u, manager.AllocatedParticleCount, "The removal must release the allocated particles");
            }
            finally
            {
                manager.Dispose();
            }
        }

        /// <summary>
        /// Drawing must loop the drawable systems even when they draw nothing
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldLoopDrawableSystems()
        {
            // Arrange
            var manager = CreateManager();

            try
            {
                manager.AddParticleSystem("sparks-cpu", ParticleSystemTypes.CPU, Description(), Emitter());

                var camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600);
                camera.Update(game.GameTime);

                // Act
                var drawn = manager.Draw(new DrawContext
                {
                    Camera = camera,
                    DrawerMode = DrawerModes.None,
                    PassContext = new PassContext { DeviceContext = game.Graphics.ImmediateContext },
                });

                // Assert
                Assert.IsFalse(drawn, "A system without particles draws nothing");
            }
            finally
            {
                manager.Dispose();
            }
        }

        /// <summary>
        /// Culling must follow the emitter containment and report the nearest distance
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldFollowTheEmitterContainment()
        {
            // Arrange
            var manager = CreateManager();
            var emitter = Emitter();
            emitter.SetBoundingBox(new BoundingBox(new Vector3(-1f, -1f, -1f), new Vector3(1f, 1f, 1f)));

            try
            {
                manager.AddParticleSystem("sparks-cpu", ParticleSystemTypes.CPU, Description(), emitter);

                // Act
                bool cull = manager.Cull(0, new BoxVolume(ContainmentType.Contains) { Position = new Vector3(0f, 0f, 5f) }, out float distance);

                // Assert
                Assert.IsFalse(cull, "A contained system must not cull");
                Assert.AreEqual(25f, distance, "The distance must follow the nearest emitter");
            }
            finally
            {
                manager.Dispose();
            }
        }

        /// <summary>
        /// Clearing must dispose every registered system
        /// </summary>
        [TestMethod()]
        public void Clear_ShouldDisposeTheSystems()
        {
            // Arrange
            var manager = CreateManager();
            manager.AddParticleSystem("sparks-cpu", ParticleSystemTypes.CPU, Description(), Emitter());

            // Act
            manager.Clear();

            // Assert
            Assert.AreEqual(0u, manager.Count, "Clearing must empty the manager");
            Assert.IsNull(manager.GetParticleSystem(0), "The cleared system must be gone");
        }

        /// <summary>
        /// Disposing must dispose every registered system
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldDisposeTheSystems()
        {
            // Arrange
            var manager = CreateManager();
            manager.AddParticleSystem("sparks-cpu", ParticleSystemTypes.CPU, Description(), Emitter());

            // Act
            manager.Dispose();

            // Assert
            Assert.AreEqual(0u, manager.Count, "Disposing must empty the manager");
        }
    }
}