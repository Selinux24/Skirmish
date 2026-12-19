using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.UI
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIScrollBarDescriptionTests
    {
        /// <summary>
        /// The default scroll bar must carry all documented defaults
        /// </summary>
        [TestMethod()]
        public void Default_ShouldCarryDefaults()
        {
            // Act
            var desc = UIScrollBarDescription.Default();

            // Assert
            Assert.AreEqual(ScrollModes.Vertical, desc.ScrollMode, "Scroll mode must default to vertical");
            Assert.AreEqual(UIConfiguration.HighlightColor, desc.MarkerColor, "Marker color must default to the config highlight color");
            Assert.AreEqual(15f, desc.MarkerSize, "Marker size must default to 15");
            Assert.AreEqual(UIConfiguration.BaseColor, desc.BaseColor, "Base color must default to the config base color");
            Assert.IsFalse(desc.EventsEnabled, "Events must be disabled by default");
        }

        /// <summary>
        /// The scroll mode factory must apply the given mode
        /// </summary>
        [TestMethod()]
        public void Default_WithScrollMode_ShouldSetMode()
        {
            // Act
            var desc = UIScrollBarDescription.Default(ScrollModes.Horizontal);

            // Assert
            Assert.AreEqual(ScrollModes.Horizontal, desc.ScrollMode, "The scroll mode must be applied");
            Assert.AreEqual(15f, desc.MarkerSize, "The marker size must keep its default");
        }

        /// <summary>
        /// The full factory must set colors, marker size and mode
        /// </summary>
        [TestMethod()]
        public void Default_WithColors_ShouldSetAllValues()
        {
            // Arrange
            var baseColor = new Color4(0.1f, 0.2f, 0.3f, 1f);
            var markerColor = new Color4(0.9f, 0.8f, 0.7f, 1f);

            // Act
            var desc = UIScrollBarDescription.Default(baseColor, markerColor, 42f, ScrollModes.Both);

            // Assert
            Assert.AreEqual(baseColor, desc.BaseColor, "The base color must be set");
            Assert.AreEqual(markerColor, desc.MarkerColor, "The marker color must be set");
            Assert.AreEqual(42f, desc.MarkerSize, "The marker size must be set");
            Assert.AreEqual(ScrollModes.Both, desc.ScrollMode, "The scroll mode must be set");
        }

        /// <summary>
        /// The properties must round trip through the setters
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var desc = new UIScrollBarDescription
            {
                // Act
                MarkerColor = new Color4(1f, 0f, 0f, 1f),
                MarkerSize = 30f,
                ScrollMode = ScrollModes.Horizontal,
                BaseColor = new Color4(0f, 0f, 1f, 1f)
            };

            // Assert
            Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), desc.MarkerColor, "Marker color must round trip");
            Assert.AreEqual(30f, desc.MarkerSize, "Marker size must round trip");
            Assert.AreEqual(ScrollModes.Horizontal, desc.ScrollMode, "Scroll mode must round trip");
            Assert.AreEqual(new Color4(0f, 0f, 1f, 1f), desc.BaseColor, "Base color must round trip");
        }
    }
}