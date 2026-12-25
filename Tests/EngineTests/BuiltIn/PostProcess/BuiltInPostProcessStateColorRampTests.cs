using Engine.BuiltIn.Drawers.PostProcess;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.PostProcess
{
    /// <summary>
    /// Tests for the color ramp part of the built-in post-process state
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class BuiltInPostProcessStateColorRampTests
    {
        /// <summary>
        /// Adding the effect with no arguments must apply the default parameters
        /// </summary>
        [TestMethod()]
        public void AddColorRamp_ShouldApplyTheDefaultParameters()
        {
            // Arrange
            var state = new BuiltInPostProcessState();

            // Act
            state.AddColorRamp();

            // Assert
            Assert.AreEqual(1f, state.ColorRampIntensity);
            Assert.AreEqual(new Color3(0.05f, 0.05f, 0.2f), state.ColorRampShadows);
            Assert.AreEqual(new Color3(0.5f, 0.5f, 0.5f), state.ColorRampMidtones);
            Assert.AreEqual(new Color3(1f, 0.85f, 0.55f), state.ColorRampHighlights);
            Assert.Contains(BuiltInPostProcessEffects.ColorRamp, state.GetEffects());
        }
        /// <summary>
        /// Adding the effect with explicit arguments must apply them verbatim
        /// </summary>
        [TestMethod()]
        public void AddColorRamp_ShouldApplyTheGivenIntensity()
        {
            // Arrange
            var state = new BuiltInPostProcessState();

            // Act
            state.AddColorRamp(0.5f);

            // Assert
            Assert.AreEqual(0.5f, state.ColorRampIntensity);
        }
        /// <summary>
        /// The tuned ramp colors must be usable after adding the effect
        /// </summary>
        [TestMethod()]
        public void ColorRampColors_ShouldBeTunableAfterAdding()
        {
            // Arrange
            var state = new BuiltInPostProcessState();
            state.AddColorRamp();

            // Act
            state.ColorRampShadows = new Color3(0f, 0f, 0f);
            state.ColorRampHighlights = new Color3(1f, 1f, 1f);

            // Assert
            Assert.AreEqual(new Color3(0f, 0f, 0f), state.ColorRampShadows);
            Assert.AreEqual(new Color3(1f, 1f, 1f), state.ColorRampHighlights);
            Assert.AreEqual(new Color3(0.5f, 0.5f, 0.5f), state.ColorRampMidtones, "The untouched midtones must keep the default");
        }
        /// <summary>
        /// Removing the effect must take it out of the effect list
        /// </summary>
        [TestMethod()]
        public void RemoveColorRamp_ShouldRemoveTheEffect()
        {
            // Arrange
            var state = new BuiltInPostProcessState();
            state.AddColorRamp();

            // Act
            state.RemoveColorRamp();

            // Assert
            Assert.DoesNotContain(BuiltInPostProcessEffects.ColorRamp, state.GetEffects());
            Assert.IsFalse(state.Ready);
        }
        /// <summary>
        /// The effect must not be added once the maximum effect count is reached
        /// </summary>
        [TestMethod()]
        public void AddColorRamp_ShouldNotApplyWhenTheEffectLimitIsReached()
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
            state.AddColorRamp();

            // Assert
            Assert.DoesNotContain(BuiltInPostProcessEffects.ColorRamp, state.GetEffects(), "The color ramp effect must be rejected at the effect limit");
        }
    }
}