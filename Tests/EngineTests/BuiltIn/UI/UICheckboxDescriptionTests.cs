using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the checkbox description
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UICheckboxDescriptionTests
    {
        /// <summary>
        /// The default factory must use the configuration defaults
        /// </summary>
        [TestMethod()]
        public void Default_ShouldUseConfigurationDefaults()
        {
            // Act
            var desc = UICheckboxDescription.Default();

            // Assert
            Assert.AreEqual(UIConfiguration.Font.FontFamily, desc.Font.FontFamily, "The font family must come from the configuration");
            Assert.AreEqual(UIConfiguration.TextColor, desc.TextForeColor, "The text fore color must come from the configuration");
            Assert.AreEqual(UIConfiguration.HighlightColor, desc.StateOnColor, "The state on color must come from the configuration");
            Assert.AreEqual(UIConfiguration.BaseColor, desc.StateOffColor, "The state off color must come from the configuration");
            Assert.IsNull(desc.Text, "The text must be null by default");
            Assert.IsNull(desc.StateOnTexture, "The state on texture must be null by default");
            Assert.IsNull(desc.StateOffTexture, "The state off texture must be null by default");
        }

        /// <summary>
        /// The color factory must set the state colors
        /// </summary>
        [TestMethod()]
        public void Default_WithColors_ShouldSetStateColors()
        {
            // Arrange
            var on = new Color4(0f, 1f, 0f, 1f);
            var off = new Color4(1f, 0f, 0f, 1f);

            // Act
            var desc = UICheckboxDescription.Default(on, off);

            // Assert
            Assert.AreEqual(on, desc.StateOnColor, "The state on color must be set");
            Assert.AreEqual(off, desc.StateOffColor, "The state off color must be set");
        }

        /// <summary>
        /// The texture factory must set the textures with white colors
        /// </summary>
        [TestMethod()]
        public void Default_WithTextures_ShouldSetTextures()
        {
            // Act
            var desc = UICheckboxDescription.Default("on.png", "off.png");

            // Assert
            Assert.AreEqual("on.png", desc.StateOnTexture, "The state on texture must be set");
            Assert.AreEqual("off.png", desc.StateOffTexture, "The state off texture must be set");
            Assert.AreEqual(Color4.White, desc.StateOnColor, "The state on color must be white");
            Assert.AreEqual(Color4.White, desc.StateOffColor, "The state off color must be white");
        }

        /// <summary>
        /// The texture and UV map factory must set the UV maps
        /// </summary>
        [TestMethod()]
        public void Default_WithTexturesAndUvMaps_ShouldSetUvMaps()
        {
            // Arrange
            var rect = new Vector4(0.25f, 0.5f, 0.75f, 1f);

            // Act
            var desc = UICheckboxDescription.Default("on.png", rect, "off.png", rect);

            // Assert
            Assert.AreEqual("on.png", desc.StateOnTexture, "The state on texture must be set");
            Assert.AreEqual("off.png", desc.StateOffTexture, "The state off texture must be set");
            Assert.AreEqual(rect, desc.StateOnTextureUVMap, "The state on UV map must be set");
            Assert.AreEqual(rect, desc.StateOffTextureUVMap, "The state off UV map must be set");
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
            var desc = UICheckboxDescription.Default(font);

            // Assert
            Assert.AreEqual("Arial", desc.Font.FontFamily, "The font must be set");
            Assert.AreEqual(12, desc.Font.FontSize, "The font size must be kept");
        }

        /// <summary>
        /// The font and colors factory must set the font and the state colors
        /// </summary>
        [TestMethod()]
        public void Default_WithFontAndColors_ShouldSetFontAndColors()
        {
            // Arrange
            var font = FontDescription.FromFamily("Arial", 12);
            var on = new Color4(0f, 1f, 0f, 1f);
            var off = new Color4(1f, 0f, 0f, 1f);

            // Act
            var desc = UICheckboxDescription.Default(font, on, off);

            // Assert
            Assert.AreEqual("Arial", desc.Font.FontFamily, "The font must be set");
            Assert.AreEqual(on, desc.StateOnColor, "The state on color must be set");
            Assert.AreEqual(off, desc.StateOffColor, "The state off color must be set");
        }

        /// <summary>
        /// The font and textures factory must set the font and the textures
        /// </summary>
        [TestMethod()]
        public void Default_WithFontAndTextures_ShouldSetFontAndTextures()
        {
            // Arrange
            var font = FontDescription.FromFamily("Arial", 12);

            // Act
            var desc = UICheckboxDescription.Default(font, "on.png", "off.png");

            // Assert
            Assert.AreEqual("Arial", desc.Font.FontFamily, "The font must be set");
            Assert.AreEqual("on.png", desc.StateOnTexture, "The state on texture must be set");
            Assert.AreEqual("off.png", desc.StateOffTexture, "The state off texture must be set");
            Assert.AreEqual(Color4.White, desc.StateOnColor, "The state on color must be white");
        }

        /// <summary>
        /// The font, textures and UV maps factory must set everything
        /// </summary>
        [TestMethod()]
        public void Default_WithFontTexturesAndUvMaps_ShouldSetAll()
        {
            // Arrange
            var font = FontDescription.FromFamily("Arial", 12);
            var rect = new Vector4(0.25f, 0.5f, 0.75f, 1f);

            // Act
            var desc = UICheckboxDescription.Default(font, "on.png", rect, "off.png", rect);

            // Assert
            Assert.AreEqual("Arial", desc.Font.FontFamily, "The font must be set");
            Assert.AreEqual("on.png", desc.StateOnTexture, "The state on texture must be set");
            Assert.AreEqual("off.png", desc.StateOffTexture, "The state off texture must be set");
            Assert.AreEqual(rect, desc.StateOnTextureUVMap, "The state on UV map must be set");
            Assert.AreEqual(rect, desc.StateOffTextureUVMap, "The state off UV map must be set");
        }

        /// <summary>
        /// The properties must round trip through the setters and getters
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var desc = UICheckboxDescription.Default();

            // Act
            desc.Text = "Check";
            desc.TextForeColor = new Color4(1f, 1f, 0f, 1f);
            desc.TextShadowColor = new Color4(0f, 0f, 0f, 0.5f);
            desc.TextShadowDelta = new Vector2(2f, 2f);
            desc.TextHorizontalAlign = TextHorizontalAlign.Center;
            desc.TextVerticalAlign = TextVerticalAlign.Top;
            desc.StateOnTexture = "on.png";
            desc.StateOffTexture = "off.png";
            desc.StateOnTextureUVMap = new Vector4(0f, 0f, 0.5f, 0.5f);
            desc.StateOffTextureUVMap = new Vector4(0.5f, 0.5f, 1f, 1f);

            // Assert
            Assert.AreEqual("Check", desc.Text, "The text must round trip");
            Assert.AreEqual(new Color4(1f, 1f, 0f, 1f), desc.TextForeColor, "The text fore color must round trip");
            Assert.AreEqual(new Color4(0f, 0f, 0f, 0.5f), desc.TextShadowColor, "The text shadow color must round trip");
            Assert.AreEqual(new Vector2(2f, 2f), desc.TextShadowDelta, "The text shadow delta must round trip");
            Assert.AreEqual(TextHorizontalAlign.Center, desc.TextHorizontalAlign, "The horizontal align must round trip");
            Assert.AreEqual(TextVerticalAlign.Top, desc.TextVerticalAlign, "The vertical align must round trip");
            Assert.AreEqual("on.png", desc.StateOnTexture, "The state on texture must round trip");
            Assert.AreEqual("off.png", desc.StateOffTexture, "The state off texture must round trip");
            Assert.AreEqual(new Vector4(0f, 0f, 0.5f, 0.5f), desc.StateOnTextureUVMap, "The state on UV map must round trip");
            Assert.AreEqual(new Vector4(0.5f, 0.5f, 1f, 1f), desc.StateOffTextureUVMap, "The state off UV map must round trip");
        }
    }
}