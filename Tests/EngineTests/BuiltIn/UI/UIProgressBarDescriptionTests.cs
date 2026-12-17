using Engine;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the progress bar description
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIProgressBarDescriptionTests
    {
        /// <summary>
        /// The default factory must use the configuration defaults
        /// </summary>
        [TestMethod()]
        public void Default_ShouldUseConfigurationDefaults()
        {
            // Act
            var desc = UIProgressBarDescription.Default();

            // Assert
            Assert.AreEqual(UIConfiguration.Font.FontFamily, desc.Font.FontFamily, "The font family must come from the configuration");
            Assert.AreEqual(UIConfiguration.HighlightColor, desc.ProgressColor, "The progress color must come from the configuration");
            Assert.IsFalse(desc.EventsEnabled, "Events must be disabled by default");
        }

        /// <summary>
        /// The color factory must set the base and progress colors
        /// </summary>
        [TestMethod()]
        public void Default_WithColors_ShouldSetColors()
        {
            // Arrange
            var baseColor = new Color4(0.1f, 0.2f, 0.3f, 1f);
            var progressColor = new Color4(0.9f, 0.8f, 0.7f, 1f);

            // Act
            var desc = UIProgressBarDescription.Default(baseColor, progressColor);

            // Assert
            Assert.AreEqual(baseColor, desc.BaseColor, "The base color must be set");
            Assert.AreEqual(progressColor, desc.ProgressColor, "The progress color must be set");
        }

        /// <summary>
        /// The font factory must set the font
        /// </summary>
        [TestMethod()]
        public void Default_WithFont_ShouldSetFont()
        {
            // Arrange
            var font = FontDescription.FromFamily("Arial", 12);

            // Act
            var desc = UIProgressBarDescription.Default(font);

            // Assert
            Assert.AreEqual("Arial", desc.Font.FontFamily, "The font must be set");
        }

        /// <summary>
        /// The font and colors factory must set everything
        /// </summary>
        [TestMethod()]
        public void Default_WithFontAndColors_ShouldSetFontAndColors()
        {
            // Arrange
            var font = FontDescription.FromFamily("Arial", 12);
            var baseColor = new Color4(0.1f, 0.2f, 0.3f, 1f);
            var progressColor = new Color4(0.9f, 0.8f, 0.7f, 1f);

            // Act
            var desc = UIProgressBarDescription.Default(font, baseColor, progressColor);

            // Assert
            Assert.AreEqual("Arial", desc.Font.FontFamily, "The font must be set");
            Assert.AreEqual(baseColor, desc.BaseColor, "The base color must be set");
            Assert.AreEqual(progressColor, desc.ProgressColor, "The progress color must be set");
        }

        /// <summary>
        /// The family factory must build a font from a family name
        /// </summary>
        [TestMethod()]
        public void DefaultFromFamily_ShouldBuildFont()
        {
            // Act
            var desc = UIProgressBarDescription.DefaultFromFamily("Arial", 14, FontMapStyles.Bold);

            // Assert
            Assert.AreEqual("Arial", desc.Font.FontFamily, "The font family must be set");
            Assert.AreEqual(14, desc.Font.FontSize, "The font size must be set");
            Assert.AreEqual(FontMapStyles.Bold, desc.Font.Style, "The font style must be set");
        }

        /// <summary>
        /// The file factory must build a font from a file name
        /// </summary>
        [TestMethod()]
        public void DefaultFromFile_ShouldBuildFont()
        {
            // Act
            var desc = UIProgressBarDescription.DefaultFromFile("Font.txt", 10, FontMapStyles.Regular, true);

            // Assert
            Assert.IsNotNull(desc.Font, "The font must be built");
            Assert.AreEqual(10, desc.Font.FontSize, "The font size must be set");
        }

        /// <summary>
        /// The map factory must build a font from a font map
        /// </summary>
        [TestMethod()]
        public void DefaultFromMap_ShouldBuildFont()
        {
            // Act
            var desc = UIProgressBarDescription.DefaultFromMap("Font.png", "Font.txt");

            // Assert
            Assert.IsNotNull(desc.Font, "The font must be built");
            Assert.AreEqual("Font.png", desc.Font.FontMapping.ImageFile, "The font image must be set");
            Assert.AreEqual("Font.txt", desc.Font.FontMapping.MapFile, "The font map must be set");
        }

        /// <summary>
        /// The properties must round trip through the setters and getters
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var desc = UIProgressBarDescription.Default();

            // Act
            desc.Text = "50%";
            desc.TextForeColor = new Color4(1f, 1f, 0f, 1f);
            desc.TextShadowColor = new Color4(0f, 0f, 0f, 0.5f);
            desc.TextShadowDelta = new Vector2(2f, 2f);
            desc.TextHorizontalAlign = TextHorizontalAlign.Right;
            desc.TextVerticalAlign = TextVerticalAlign.Bottom;

            // Assert
            Assert.AreEqual("50%", desc.Text, "The text must round trip");
            Assert.AreEqual(new Color4(1f, 1f, 0f, 1f), desc.TextForeColor, "The text fore color must round trip");
            Assert.AreEqual(new Color4(0f, 0f, 0f, 0.5f), desc.TextShadowColor, "The text shadow color must round trip");
            Assert.AreEqual(new Vector2(2f, 2f), desc.TextShadowDelta, "The text shadow delta must round trip");
            Assert.AreEqual(TextHorizontalAlign.Right, desc.TextHorizontalAlign, "The horizontal align must round trip");
            Assert.AreEqual(TextVerticalAlign.Bottom, desc.TextVerticalAlign, "The vertical align must round trip");
        }
    }
}