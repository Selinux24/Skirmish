using Engine;
using Engine.BuiltIn.Components.Particles;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.Components.Particles
{
    /// <summary>
    /// Tests for the particle manager
    /// </summary>
    /// <remarks>
    /// Adding a particle system requires shader and texture content, so these tests cover the
    /// guards, the accessors and the state reachable on an empty manager.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ParticleManagerTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Particle manager unit testing game");

            scene = new Scene(game);
        }

        ParticleManager CreateManager(string name = "particles")
        {
            return new ParticleManager(scene, name, name);
        }

        /// <summary>
        /// A new particle manager must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var manager = CreateManager("particles");

            // Assert
            Assert.AreEqual(0u, manager.Count, "A new manager has no particle systems");
            Assert.AreEqual(0u, manager.AllocatedParticleCount, "A new manager allocates no particles");
            Assert.IsEmpty(manager.ParticleSystems, "A new manager exposes no particle systems");
        }

        /// <summary>
        /// Updating an empty manager must keep it empty
        /// </summary>
        [TestMethod()]
        public void Update_ShouldSkipWithoutSystems()
        {
            // Arrange
            var manager = CreateManager();

            // Act
            manager.Update(new UpdateContext { GameTime = game.GameTime });

            // Assert
            Assert.AreEqual(0u, manager.Count, "Updating an empty manager must not create systems");
        }

        /// <summary>
        /// Drawing an empty manager must not draw anything
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipWithoutSystems()
        {
            // Arrange
            var manager = CreateManager();

            // Act
            var drawn = manager.Draw(new DrawContext
            {
                Camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600),
                PassContext = new PassContext(),
            });

            // Assert
            Assert.IsFalse(drawn, "An empty manager must not draw");
        }

        /// <summary>
        /// Culling an empty manager must report the maximum distance
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldCullWithoutSystems()
        {
            // Arrange
            var manager = CreateManager();

            // Act
            bool cull = manager.Cull(0, null, out float distance);

            // Assert
            Assert.IsTrue(cull, "An empty manager must cull");
            Assert.AreEqual(float.MaxValue, distance, "An empty manager must report the maximum distance");
        }

        /// <summary>
        /// Getting a particle system by an out of range index must return null
        /// </summary>
        [TestMethod()]
        public void GetParticleSystem_ByIndex_ShouldBeNullWhenEmpty()
        {
            // Arrange
            var manager = CreateManager();

            // Act && Assert
            Assert.IsNull(manager.GetParticleSystem(0), "An empty manager has no system at the first index");
            Assert.IsNull(manager.GetParticleSystem(5), "An empty manager has no system at any index");
        }

        /// <summary>
        /// Getting a particle system by name must validate the name and the membership
        /// </summary>
        [TestMethod()]
        public void GetParticleSystem_ByName_ShouldBeNullWhenEmpty()
        {
            // Arrange
            var manager = CreateManager();

            // Act && Assert
            Assert.IsNull(manager.GetParticleSystem(null), "A null name must not resolve");
            Assert.IsNull(manager.GetParticleSystem("  "), "A blank name must not resolve");
            Assert.IsNull(manager.GetParticleSystem("missing"), "An unknown name must not resolve");
        }

        /// <summary>
        /// Adding a particle system with a bad type must fail before any creation
        /// </summary>
        [TestMethod()]
        public void AddParticleSystem_BadType_ShouldThrow()
        {
            // Arrange
            var manager = CreateManager();

            // Act && Assert
            Assert.ThrowsExactly<EngineException>(() => manager.AddParticleSystem("bad", (ParticleSystemTypes)99, null, null), "An unknown particle system type must be rejected");
            Assert.AreEqual(0u, manager.Count, "A rejected add must not register a system");
        }

        /// <summary>
        /// Clearing an empty manager must be safe
        /// </summary>
        [TestMethod()]
        public void Clear_ShouldBeSafeWithoutSystems()
        {
            // Arrange
            var manager = CreateManager();

            // Act
            manager.Clear();

            // Assert
            Assert.AreEqual(0u, manager.Count, "Clearing an empty manager must leave it empty");
        }

        /// <summary>
        /// The string representation must report the system and particle counts
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldReportCounts()
        {
            // Arrange
            var manager = CreateManager("fx");

            // Act
            var text = manager.ToString();

            // Assert
            Assert.Contains("Particle systems: 0", text, "The representation must report the system count");
            Assert.Contains("Allocated particles: 0", text, "The representation must report the allocated particle count");
        }

        /// <summary>
        /// Disposing an empty manager must be safe and repeatable
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeSafeWithoutSystems()
        {
            // Arrange
            var manager = CreateManager();

            // Act
            manager.Dispose();
            manager.Dispose();

            // Assert
            Assert.AreEqual(0u, manager.Count, "Disposing an empty manager must leave it empty");
        }
    }
}