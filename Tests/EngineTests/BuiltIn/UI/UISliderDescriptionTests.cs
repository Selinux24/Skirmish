using Engine.BuiltIn.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the slider description
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UISliderDescriptionTests
    {
        /// <summary>
        /// The default factory must build a single range slider
        /// </summary>
        [TestMethod()]
        public void Default_ShouldBuildSingleRange()
        {
            // Act
            var desc = UISliderDescription.Default();

            // Assert
            Assert.AreEqual(1u, desc.RangeCount, "The range count must be one");
            Assert.HasCount(2, desc.BarColors, "Two bar colors must be created");
            Assert.HasCount(1, desc.BarRanges, "One bar range must be created");
            Assert.AreEqual(1f, desc.BarRanges[0], "The only range must end at one");
            Assert.HasCount(1, desc.SelectorColors, "One selector color must be created");
            Assert.HasCount(1, desc.SelectorInitialValues, "One initial value must be created");
            Assert.AreEqual(0f, desc.SelectorInitialValues[0], "The first initial value must be zero");
        }

        /// <summary>
        /// The range count factory must build the requested ranges
        /// </summary>
        [TestMethod()]
        public void Default_WithRangeCount_ShouldBuildRanges()
        {
            // Act
            var desc = UISliderDescription.Default(3);

            // Assert
            Assert.AreEqual(3u, desc.RangeCount, "The range count must be three");
            Assert.HasCount(4, desc.BarColors, "Four bar colors must be created");
            Assert.HasCount(3, desc.SelectorColors, "Three selector colors must be created");
            Assert.HasCount(3, desc.SelectorInitialValues, "Three initial values must be created");
            Assert.AreEqual(1f / 3f, desc.BarRanges[0], 0.0001f, "The first range must end at one third");
        }

        /// <summary>
        /// The properties must round trip through the setters and getters
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var desc = UISliderDescription.Default();

            // Act
            desc.Minimum = 5f;
            desc.Maximum = 10f;
            desc.Step = 0.5f;
            desc.SelectorHeight = 30f;
            desc.SelectorWidth = 15f;
            desc.BarRanges = [0.5f, 1f];
            desc.SelectorInitialValues = [0.25f, 0.75f];

            // Assert
            Assert.AreEqual(5f, desc.Minimum, "The minimum must round trip");
            Assert.AreEqual(10f, desc.Maximum, "The maximum must round trip");
            Assert.AreEqual(0.5f, desc.Step, "The step must round trip");
            Assert.AreEqual(30f, desc.SelectorHeight, "The selector height must round trip");
            Assert.AreEqual(15f, desc.SelectorWidth, "The selector width must round trip");
            Assert.HasCount(2, desc.BarRanges, "The bar ranges must round trip");
            Assert.AreEqual(0.75f, desc.SelectorInitialValues[1], "The initial values must round trip");
        }
    }
}