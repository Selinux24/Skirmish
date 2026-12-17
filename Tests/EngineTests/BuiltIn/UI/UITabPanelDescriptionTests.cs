using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the tab panel description
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UITabPanelDescriptionTests
    {
        public TestContext TestContext { get; set; }

        /// <summary>
        /// The tab count default must create the sub descriptions
        /// </summary>
        [TestMethod()]
        public void Default_Tabs_ShouldCreateSubDescriptions()
        {
            // Act
            var description = UITabPanelDescription.Default(3);

            // Assert
            Assert.AreEqual(3, description.Tabs, "The tab count must be the given one");
            Assert.IsNotNull(description.Background, "The background must be created");
            Assert.IsNotNull(description.ButtonDescription, "The button description must be created");
            Assert.IsNotNull(description.PanelDescription, "The panel description must be created");
        }

        /// <summary>
        /// The caption default must keep the captions and derive the tab count
        /// </summary>
        [TestMethod()]
        public void Default_Captions_ShouldKeepCaptions()
        {
            // Arrange
            string[] captions = ["One", "Two", "Three"];

            // Act
            var description = UITabPanelDescription.Default(captions);

            // Assert
            Assert.AreEqual(3, description.Tabs, "The tab count must match the caption count");
            Assert.AreSequenceEqual(captions, description.TabCaptions, "The captions must be kept");
        }

        /// <summary>
        /// The color default must apply the colors to the sub descriptions
        /// </summary>
        [TestMethod()]
        public void Default_Colors_ShouldApplyColors()
        {
            // Arrange
            var back = new Color4(0.1f, 0.2f, 0.3f, 1f);
            var baseColor = new Color4(0.4f, 0.5f, 0.6f, 1f);
            var selected = new Color4(0.7f, 0.8f, 0.9f, 1f);

            // Act
            var description = UITabPanelDescription.Default(2, back, baseColor, selected);

            // Assert
            Assert.AreEqual(2, description.Tabs, "The tab count must be the given one");
            Assert.AreEqual(back, description.Background.BaseColor, "The background must use the back color");
            Assert.IsNotNull(description.ButtonDescription, "The button description must be created");
            Assert.IsNotNull(description.PanelDescription, "The panel description must be created");
        }

        /// <summary>
        /// The caption and color default must combine both behaviors
        /// </summary>
        [TestMethod()]
        public void Default_CaptionsAndColors_ShouldCombine()
        {
            // Arrange
            string[] captions = ["A", "B"];
            var back = Color4.Black;
            var baseColor = Color4.White;
            var selected = new Color4(1f, 0f, 0f, 1f);

            // Act
            var description = UITabPanelDescription.Default(captions, back, baseColor, selected);

            // Assert
            Assert.AreEqual(2, description.Tabs, "The tab count must match the caption count");
            Assert.AreSequenceEqual(captions, description.TabCaptions, "The captions must be kept");
            Assert.AreEqual(back, description.Background.BaseColor, "The background must use the back color");
        }

        /// <summary>
        /// A new tab panel must expose the field defaults
        /// </summary>
        [TestMethod()]
        public void NewTabPanel_ShouldExposeFieldDefaults()
        {
            // Act
            var description = new UITabPanelDescription();

            // Assert
            Assert.AreEqual(1, description.Tabs, "The tab count must default to one");
            Assert.HasCount(1, description.TabCaptions, "The default captions must hold one entry");
            Assert.AreEqual("Tab 1", description.TabCaptions[0], "The default caption must be Tab 1");
            Assert.AreEqual(40f, description.TabButtonsAreaSize, "The buttons area size must default to 40");
            Assert.AreEqual(UIConfiguration.Padding, description.TabButtonPadding, "The button padding must come from the configuration");
            Assert.AreEqual(UIConfiguration.Spacing, description.TabPanelSpacing, "The panel spacing must come from the configuration");
        }
    }
}