using Engine;
using Engine.BuiltIn.Components.Particles;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.Particles
{
    /// <summary>
    /// Tests for the particle manager write state
    /// </summary>
    /// <remarks>
    /// The manager write aggregation relies on injecting stub particle systems into its private
    /// collection, and the public AddParticleSystem requires real shader and texture content, so
    /// only the public/internal CPU particle system write state is covered here
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ParticleManagerWriteStateTests
    {
        public TestContext TestContext { get; set; }

        static Game game;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused
            game ??= new Game("Unit testing game");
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
    /// CPU particle system exposed for testing without shader and texture content
    /// </summary>
    class StubCpuParticleSystem : ParticleSystemCpu
    {
        public StubCpuParticleSystem() { }
    }
}