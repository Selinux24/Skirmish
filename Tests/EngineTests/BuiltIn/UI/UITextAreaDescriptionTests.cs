using Engine;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.UI
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UITextAreaDescriptionTests
    {
        /// <summary>
        /// A default text area must carry all documented defaults
        /// </summary>
        [TestMethod()]
        public void Default_ShouldCarryDefaults()
        {
            // Act
            var desc = UITextAreaDescription.Default();
            var expectedFont = UIConfiguration.Font;

            // Assert
            Assert.IsNotNull(desc.Font, "Font must default to the configuration font");
            Assert.AreEqual(expectedFont.FontFamily, desc.Font.FontFamily, "Font family must match the configuration font");
            Assert.AreEqual(expectedFont.FontSize, desc.Font.FontSize, "Font size must match the configuration font");
            Assert.AreEqual(expectedFont.Style, desc.Font.Style, "Font style must match the configuration font");
            Assert.IsNull(desc.Text, "Text must default to null");
            Assert.IsFalse(desc.EventsEnabled, "Events must be disabled by default");
            Assert.IsTrue(desc.GrowControlWithText, "The control must grow with text by default");
            Assert.AreEqual(UIConfiguration.TextColor, desc.TextForeColor, "Text fore color must default to the config text color");
            Assert.AreEqual(Color.Transparent, desc.TextShadowColor, "Text shadow color must default to transparent");
            Assert.AreEqual(1f, desc.TextShadowDelta.X, "Shadow delta X must default to 1");
            Assert.AreEqual(1f, desc.TextShadowDelta.Y, "Shadow delta Y must default to 1");
            Assert.AreEqual(TextHorizontalAlign.Left, desc.TextHorizontalAlign, "Horizontal alignment must default to left");
            Assert.AreEqual(TextVerticalAlign.Top, desc.TextVerticalAlign, "Vertical alignment must default to top");
            Assert.AreEqual(ScrollModes.None, desc.Scroll, "Scroll must default to none");
            Assert.AreEqual(15f, desc.ScrollbarSize, "Scrollbar size must default to 15");
            Assert.AreEqual(UIConfiguration.BaseColor, desc.ScrollbarBaseColor, "Scrollbar base color must default to the config base color");
            Assert.AreEqual(UIConfiguration.HighlightColor, desc.ScrollbarMarkerColor, "Scrollbar marker color must default to the config highlight color");
            Assert.AreEqual(50f, desc.ScrollbarMarkerSize, "Scrollbar marker size must default to 50");
            Assert.AreEqual(ScrollVerticalAlign.Right, desc.ScrollVerticalAlign, "Vertical scroll alignment must default to right");
            Assert.AreEqual(ScrollHorizontalAlign.Bottom, desc.ScrollHorizontalAlign, "Horizontal scroll alignment must default to bottom");
            Assert.AreEqual(64, desc.MaxTextLength, "Max text length must default to 64");
        }

        /// <summary>
        /// The text factory must attach the text
        /// </summary>
        [TestMethod()]
        public void Default_WithText_ShouldSetText()
        {
            // Act
            var desc = UITextAreaDescription.Default("hello");
            var expectedFont = UIConfiguration.Font;

            // Assert
            Assert.AreEqual("hello", desc.Text, "The text must be set");
            Assert.AreEqual(expectedFont.FontFamily, desc.Font.FontFamily, "The font family must fall back to the configuration font");
            Assert.AreEqual(expectedFont.FontSize, desc.Font.FontSize, "The font size must fall back to the configuration font");
        }

        /// <summary>
        /// The font factory must attach the given font
        /// </summary>
        [TestMethod()]
        public void Default_WithFont_ShouldSetFont()
        {
            // Arrange
            var font = FontDescription.Default(16);

            // Act
            var desc = UITextAreaDescription.Default(font, "text");

            // Assert
            Assert.AreSame(font, desc.Font, "The font must be attached");
            Assert.AreEqual("text", desc.Text, "The text must be set");
        }

        /// <summary>
        /// The family factory must build a font from the family name and size
        /// </summary>
        [TestMethod()]
        public void DefaultFromFamily_ShouldBuildFontFromFamily()
        {
            // Act
            var desc = UITextAreaDescription.DefaultFromFamily("Verdana", 18);

            // Assert
            Assert.IsNotNull(desc.Font, "The font must be built");
            Assert.AreEqual("Verdana", desc.Font.FontFamily, "The font family must be set");
            Assert.AreEqual(18, desc.Font.FontSize, "The font size must be set");
            Assert.AreEqual(FontMapStyles.Regular, desc.Font.Style, "The style must default to regular");
        }

        /// <summary>
        /// The family factory with style must apply the given style
        /// </summary>
        [TestMethod()]
        public void DefaultFromFamily_WithStyle_ShouldApplyStyle()
        {
            // Act
            var desc = UITextAreaDescription.DefaultFromFamily("Verdana", 18, FontMapStyles.Bold, true);

            // Assert
            Assert.AreEqual(FontMapStyles.Bold, desc.Font.Style, "The bold style must be applied");
            Assert.IsTrue(desc.Font.FineSampling, "Fine sampling must be applied");
        }

        /// <summary>
        /// The file factory must build a font from the file name and size
        /// </summary>
        [TestMethod()]
        public void DefaultFromFile_ShouldBuildFontFromFile()
        {
            // Act
            var desc = UITextAreaDescription.DefaultFromFile("font.fnt", 20);

            // Assert
            Assert.AreEqual("font.fnt", desc.Font.FontFileName, "The font file name must be set");
            Assert.AreEqual(20, desc.Font.FontSize, "The font size must be set");
            Assert.AreEqual(FontMapStyles.Regular, desc.Font.Style, "The style must default to regular");
        }

        /// <summary>
        /// The file factory with style must apply the given style
        /// </summary>
        [TestMethod()]
        public void DefaultFromFile_WithStyle_ShouldApplyStyle()
        {
            // Act
            var desc = UITextAreaDescription.DefaultFromFile("font.fnt", 20, FontMapStyles.Italic, true);

            // Assert
            Assert.AreEqual(FontMapStyles.Italic, desc.Font.Style, "The italic style must be applied");
            Assert.IsTrue(desc.Font.LineAdjust, "Line adjust must be applied");
        }

        /// <summary>
        /// The map factory must build a mapped font with texture color
        /// </summary>
        [TestMethod()]
        public void DefaultFromMap_ShouldBuildMappedFont()
        {
            // Act
            var desc = UITextAreaDescription.DefaultFromMap("font.png", "font.map");

            // Assert
            Assert.AreEqual("font.png", desc.Font.FontMapping.ImageFile, "The image file must be set");
            Assert.AreEqual("font.map", desc.Font.FontMapping.MapFile, "The map file must be set");
            Assert.IsTrue(desc.Font.UseTextureColor, "The mapped font must use the texture color");
        }

        /// <summary>
        /// The properties must round trip through the setters
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var desc = new UITextAreaDescription
            {
                // Act
                GrowControlWithText = false,
                Text = "new text",
                TextForeColor = new Color4(1f, 0f, 0f, 1f),
                TextShadowColor = new Color4(0f, 0f, 0f, 0.5f),
                TextShadowDelta = new Vector2(2f, 3f),
                TextHorizontalAlign = TextHorizontalAlign.Center,
                TextVerticalAlign = TextVerticalAlign.Middle,
                Scroll = ScrollModes.Vertical,
                ScrollbarSize = 25f,
                ScrollbarBaseColor = new Color4(0.1f, 0.1f, 0.1f, 1f),
                ScrollbarMarkerColor = new Color4(0.9f, 0.9f, 0.9f, 1f),
                ScrollbarMarkerSize = 40f,
                ScrollVerticalAlign = ScrollVerticalAlign.Left,
                ScrollHorizontalAlign = ScrollHorizontalAlign.Top,
                MaxTextLength = 128
            };

            // Assert
            Assert.IsFalse(desc.GrowControlWithText, "GrowControlWithText must round trip");
            Assert.AreEqual("new text", desc.Text, "Text must round trip");
            Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), desc.TextForeColor, "TextForeColor must round trip");
            Assert.AreEqual(new Color4(0f, 0f, 0f, 0.5f), desc.TextShadowColor, "TextShadowColor must round trip");
            Assert.AreEqual(2f, desc.TextShadowDelta.X, "TextShadowDelta X must round trip");
            Assert.AreEqual(3f, desc.TextShadowDelta.Y, "TextShadowDelta Y must round trip");
            Assert.AreEqual(TextHorizontalAlign.Center, desc.TextHorizontalAlign, "TextHorizontalAlign must round trip");
            Assert.AreEqual(TextVerticalAlign.Middle, desc.TextVerticalAlign, "TextVerticalAlign must round trip");
            Assert.AreEqual(ScrollModes.Vertical, desc.Scroll, "Scroll must round trip");
            Assert.AreEqual(25f, desc.ScrollbarSize, "ScrollbarSize must round trip");
            Assert.AreEqual(new Color4(0.1f, 0.1f, 0.1f, 1f), desc.ScrollbarBaseColor, "ScrollbarBaseColor must round trip");
            Assert.AreEqual(new Color4(0.9f, 0.9f, 0.9f, 1f), desc.ScrollbarMarkerColor, "ScrollbarMarkerColor must round trip");
            Assert.AreEqual(40f, desc.ScrollbarMarkerSize, "ScrollbarMarkerSize must round trip");
            Assert.AreEqual(ScrollVerticalAlign.Left, desc.ScrollVerticalAlign, "ScrollVerticalAlign must round trip");
            Assert.AreEqual(ScrollHorizontalAlign.Top, desc.ScrollHorizontalAlign, "ScrollHorizontalAlign must round trip");
            Assert.AreEqual(128, desc.MaxTextLength, "MaxTextLength must round trip");
        }
    }
}