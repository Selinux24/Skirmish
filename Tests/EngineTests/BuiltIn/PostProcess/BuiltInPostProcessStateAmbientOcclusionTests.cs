using Engine.BuiltIn.Drawers.PostProcess;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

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
            Assert.AreEqual(0.6f, state.AmbientOcclusionIntensity);
            Assert.AreEqual(1.4f, state.AmbientOcclusionRadius);
            Assert.AreEqual(0.05f, state.AmbientOcclusionBias);
            Assert.AreEqual(1.25f, state.AmbientOcclusionPower);
            Assert.AreEqual(BuiltInPostProcessEffects.AmbientOcclusion, state.GetEffects().First(), "The ambient occlusion effect must run first");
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
            state.AddAmbientOcclusion(0.9f, 3.0f, 0.2f, 2.0f);

            // Assert
            Assert.AreEqual(0.9f, state.AmbientOcclusionIntensity);
            Assert.AreEqual(3.0f, state.AmbientOcclusionRadius);
            Assert.AreEqual(0.2f, state.AmbientOcclusionBias);
            Assert.AreEqual(2.0f, state.AmbientOcclusionPower);
        }
        /// <summary>
        /// Enabling when already enabled must keep the existing tuning untouched
        /// </summary>
        [TestMethod()]
        public void SetAmbientOcclusion_ShouldPreserveTheTuningWhenAlreadyEnabled()
        {
            // Arrange
            var state = new BuiltInPostProcessState();
            state.AddAmbientOcclusion(0.9f, 3.0f, 0.2f, 2.0f);

            // Act
            state.SetAmbientOcclusion(true);

            // Assert
            Assert.AreEqual(0.9f, state.AmbientOcclusionIntensity, "Re-enabling must not reset the tuned intensity");
            Assert.AreEqual(3.0f, state.AmbientOcclusionRadius);
            Assert.AreEqual(0.2f, state.AmbientOcclusionBias);
            Assert.AreEqual(2.0f, state.AmbientOcclusionPower);
        }
        /// <summary>
        /// Disabling must remove the effect and re-enabling must fall back to the defaults
        /// </summary>
        [TestMethod()]
        public void SetAmbientOcclusion_ShouldResetToTheDefaultsAfterDisabling()
        {
            // Arrange
            var state = new BuiltInPostProcessState();
            state.AddAmbientOcclusion(0.9f, 3.0f, 0.2f, 2.0f);

            // Act
            state.SetAmbientOcclusion(false);
            Assert.IsFalse(state.AmbientOcclusionEnabled);

            state.SetAmbientOcclusion(true);

            // Assert
            Assert.IsTrue(state.AmbientOcclusionEnabled);
            Assert.AreEqual(0.6f, state.AmbientOcclusionIntensity);
            Assert.AreEqual(1.4f, state.AmbientOcclusionRadius);
        }
        /// <summary>
        /// Disabling an already disabled effect must be a harmless no-op
        /// </summary>
        [TestMethod()]
        public void SetAmbientOcclusion_ShouldBeANoOpWhenDisablingADisabledEffect()
        {
            // Arrange
            var state = new BuiltInPostProcessState();

            // Act & Assert
            state.SetAmbientOcclusion(false);
            Assert.IsFalse(state.AmbientOcclusionEnabled);
        }
        /// <summary>
        /// The effect must not be added once the maximum effect count is reached
        /// </summary>
        [TestMethod()]
        public void AddAmbientOcclusion_ShouldNotApplyWhenTheEffectLimitIsReached()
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
            Assert.IsFalse(state.AmbientOcclusionEnabled, "The ambient occlusion effect must be rejected at the effect limit");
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