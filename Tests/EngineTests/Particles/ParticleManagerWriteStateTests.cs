using Engine;
using Engine.BuiltIn.Components.Particles;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace EngineTests.Particles
{
    /// <summary>
    /// Tests for the particle manager buffer write error aggregation
    /// </summary>
    /// <remarks>
    /// The particle manager must aggregate the write error state of its drawable particle
    /// systems into its own observable IBufferWriteError state, so applications can detect
    /// that some particles could not be drawn
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ParticleManagerWriteStateTests
    {
        public TestContext TestContext { get; set; }

        static Game game;
        static Scene scene;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("Unit testing game");

            scene = new Scene(game);
        }
        /// <summary>
        /// Adds a stub particle system into the manager private collection
        /// (the public AddParticleSystem requires real shader and texture content)
        /// </summary>
        static void AddStubParticleSystem(ParticleManager manager, IParticleSystem<ParticleEmitter, ParticleSystemParams> system)
        {
            var field = typeof(ParticleManager).GetField("particleSystems", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(field, "ParticleManager particle systems collection not found");

            ((ConcurrentBag<IParticleSystem<ParticleEmitter, ParticleSystemParams>>)field.GetValue(manager)).Add(system);
        }
        /// <summary>
        /// A drawable particle system with a failed write must flag the manager as dirty
        /// with the descriptive text of the problem
        /// </summary>
        [TestMethod()]
        public void DrawableParticleSystemWithFailedWrite_ShouldFlagManagerAsDirty()
        {
            var manager = new ParticleManager(scene, "FailingParticles", "FailingParticles");

            AddStubParticleSystem(manager, new StubParticleSystem
            {
                Emitter = new ParticleEmitter(),
                DrawResult = true,
                IsWriteError = true,
                WriteErrorText = "Particle buffer write failed",
            });

            Assert.IsTrue(manager.Draw(new DrawContext()), "Manager draw must report that particles reached the device");
            Assert.IsTrue(manager.IsWriteError, "Manager must be flagged as dirty when a particle system write fails");
            Assert.AreEqual("Particle buffer write failed", manager.WriteError, "The write error description must be propagated from the particle system");
        }
        /// <summary>
        /// When no particle system has a write problem, the manager must be clean
        /// </summary>
        [TestMethod()]
        public void ParticleSystemsWithoutWriteErrors_ShouldKeepManagerClean()
        {
            var manager = new ParticleManager(scene, "CleanParticles", "CleanParticles");

            AddStubParticleSystem(manager, new StubParticleSystem
            {
                Emitter = new ParticleEmitter(),
                DrawResult = false,
            });

            Assert.IsFalse(manager.Draw(new DrawContext()));
            Assert.IsFalse(manager.IsWriteError, "Manager must stay clean when no particle system write fails");
        }
        /// <summary>
        /// Culled (not drawable) particle systems must not contribute their write error state
        /// </summary>
        [TestMethod()]
        public void CulledParticleSystemWithFailedWrite_ShouldNotFlagManager()
        {
            var manager = new ParticleManager(scene, "CulledParticles", "CulledParticles");

            AddStubParticleSystem(manager, new StubParticleSystem
            {
                //Not visible: the emitter is not drawable, so the system is skipped by the draw aggregation
                Emitter = new ParticleEmitter { Visible = false },
                DrawResult = true,
                IsWriteError = true,
                WriteErrorText = "Particle buffer write failed",
            });

            Assert.IsFalse(manager.Draw(new DrawContext()), "Culled particles must not reach the device");
            Assert.IsFalse(manager.IsWriteError, "The write state of culled particle systems must be ignored");
        }
        /// <summary>
        /// A CPU particle system without an emission cycle must start with a clean write state
        /// </summary>
        [TestMethod()]
        public void NewCpuParticleSystem_ShouldStartWithCleanWriteState()
        {
            var system = new StubCpuParticleSystem();

            Assert.IsFalse(system.IsWriteError, "A CPU particle system without writes should not be dirty");
            Assert.IsNull(system.WriteError, "A CPU particle system without writes should not have a write error description");
        }
    }

    /// <summary>
    /// Stub particle system used to exercise the manager draw aggregation
    /// </summary>
    class StubParticleSystem : IParticleSystem<ParticleEmitter, ParticleSystemParams>, IBufferWriteError
    {
        public string Name { get; set; } = "Stub";
        public bool Active { get; set; } = true;
        public uint MaxConcurrentParticles { get; set; } = 16;
        public ParticleEmitter Emitter { get; set; } = new();
        public bool DrawResult { get; set; }
        public bool IsWriteError { get; set; }
        public string WriteErrorText { get; set; }

        public string WriteError => IsWriteError ? WriteErrorText : null;

        public void Update(UpdateContext context) { }

        public bool Draw(DrawContext context) => DrawResult;

        public ParticleSystemParams GetParameters() => default;

        public void SetParameters(ParticleSystemParams particleParameters) { }

        public void Dispose() { GC.SuppressFinalize(this); }
    }

    /// <summary>
    /// CPU particle system exposed for testing without shader and texture content
    /// </summary>
    class StubCpuParticleSystem : ParticleSystemCpu
    {
        public StubCpuParticleSystem() { }
    }
}