using Engine.BuiltIn.Drawers.PostProcess;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.PostProcess
{
    /// <summary>
    /// Tests for the ambient occlusion part of the built-in post-process state
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class BuiltInPostProcessStateAmbientOcclusionTests
    {
        /// <summary>
        /// Adding the effect with no arguments must apply the reduced default parameters
        /// </summary>
        [TestMethod()]
        public void AddAmbientOcclusion_ShouldApplyTheDefaultParameters()
        {
            // Arrange
            var state = new BuiltInPostProcessState();

            // Act
            state.AddAmbientOcclusion();

            // Assert
            Assert.IsTrue(state.AmbientOcclusionEnabled);
            Assert.AreEqual(0.75f, state.AmbientOcclusionIntensity);
            Assert.AreEqual(1.4f, state.AmbientOcclusionRadius);
            Assert.AreEqual(0.05f, state.AmbientOcclusionBias);
            Assert.AreEqual(1f, state.AmbientOcclusionPower);
            Assert.IsEmpty(state.GetEffects(), "Ambient occlusion is not part of the effect chain");
            Assert.IsTrue(state.Ready, "The AO activation flag alone must make the state ready");
        }
        /// <summary>
        /// Adding the effect with explicit arguments must apply them verbatim
        /// </summary>
        [TestMethod()]
        public void AddAmbientOcclusion_ShouldApplyTheGivenParameters()
        {
            // Arrange
            var state = new BuiltInPostProcessState();

            // Act
            state.AddAmbientOcclusion(intensity: 0.9f, radius: 3.0f, bias: 0.2f, power: 2.0f);

            // Assert
            Assert.AreEqual(0.9f, state.AmbientOcclusionIntensity);
            Assert.AreEqual(3.0f, state.AmbientOcclusionRadius);
            Assert.AreEqual(0.2f, state.AmbientOcclusionBias);
            Assert.AreEqual(2.0f, state.AmbientOcclusionPower);
        }
        /// <summary>
        /// Adding when already enabled must keep the existing tuning untouched
        /// </summary>
        [TestMethod()]
        public void AddAmbientOcclusion_ShouldPreserveTheTuningWhenAlreadyEnabled()
        {
            // Arrange
            var state = new BuiltInPostProcessState();
            state.AddAmbientOcclusion(intensity: 0.9f, radius: 3.0f, bias: 0.2f, power: 2.0f);

            // Act
            state.AddAmbientOcclusion();

            // Assert
            Assert.AreEqual(0.9f, state.AmbientOcclusionIntensity, "Adding again must not reset the tuned intensity");
            Assert.AreEqual(3.0f, state.AmbientOcclusionRadius);
            Assert.AreEqual(0.2f, state.AmbientOcclusionBias);
            Assert.AreEqual(2.0f, state.AmbientOcclusionPower);
        }
        /// <summary>
        /// Removing must disable the effect and adding again must fall back to the defaults
        /// </summary>
        [TestMethod()]
        public void AddAmbientOcclusion_ShouldResetToTheDefaultsAfterRemoving()
        {
            // Arrange
            var state = new BuiltInPostProcessState();
            state.AddAmbientOcclusion(intensity: 0.9f, radius: 3.0f, bias: 0.2f, power: 2.0f);

            // Act
            state.RemoveAmbientOcclusion();
            Assert.IsFalse(state.AmbientOcclusionEnabled);

            state.AddAmbientOcclusion();

            // Assert
            Assert.IsTrue(state.AmbientOcclusionEnabled);
            Assert.AreEqual(0.75f, state.AmbientOcclusionIntensity);
            Assert.AreEqual(1.4f, state.AmbientOcclusionRadius);
        }
        /// <summary>
        /// Removing an already disabled effect must be a harmless no-op
        /// </summary>
        [TestMethod()]
        public void RemoveAmbientOcclusion_ShouldBeANoOpWhenAlreadyDisabled()
        {
            // Arrange
            var state = new BuiltInPostProcessState();

            // Act & Assert
            state.RemoveAmbientOcclusion();
            Assert.IsFalse(state.AmbientOcclusionEnabled);
        }
        /// <summary>
        /// The activation flag must not be rejected even when the effect limit is reached
        /// </summary>
        [TestMethod()]
        public void AddAmbientOcclusion_ShouldApplyWhenTheEffectLimitIsReached()
        {
            // Arrange
            var state = new BuiltInPostProcessState();
            state.AddGrayScale();
            state.AddSepia();
            state.AddGrain();
            state.AddBlur();
            state.AddVignette();
            state.AddBloom();
            state.AddBlurVignette();
            state.AddToneMapping(BuiltInToneMappingTones.Linear);

            // Act
            state.AddAmbientOcclusion();

            // Assert
            Assert.IsTrue(state.AmbientOcclusionEnabled, "Ambient occlusion is not part of the effect chain, so the effect limit must not reject it");
            Assert.HasCount(8, state.GetEffects(), "The effect chain must stay at the limit");
        }
        /// <summary>
        /// The automatic parameter adaptation must be opt-in
        /// </summary>
        [TestMethod()]
        public void AmbientOcclusionAutoTune_ShouldDefaultToFalse()
        {
            // Arrange
            var state = new BuiltInPostProcessState();

            // Assert
            Assert.IsFalse(state.AmbientOcclusionAutoTune);

            // Act
            state.AmbientOcclusionAutoTune = true;

            // Assert
            Assert.IsTrue(state.AmbientOcclusionAutoTune);
        }
    }
}