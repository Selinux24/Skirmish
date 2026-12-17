using Engine;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.UI
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIButtonDescriptionTests
    {
        /// <summary>
        /// A default button must expose the documented base size
        /// </summary>
        [TestMethod()]
        public void Default_ShouldExposeBaseSize()
        {
            // Act
            var desc = UIButtonDescription.Default();

            // Assert
            Assert.AreEqual(120, desc.Width, "Width must default to 120");
            Assert.AreEqual(50, desc.Height, "Height must default to 50");
            Assert.IsFalse(desc.TwoStateButton, "A default button is single state");
            Assert.AreEqual(UIConfiguration.ForeColor, desc.ColorReleased, "Released color must default to the config foreground");
        }

        /// <summary>
        /// The color factory must set the released color
        /// </summary>
        [TestMethod()]
        public void Default_WithColor_ShouldSetReleasedColor()
        {
            // Arrange
            var color = new Color4(1f, 0f, 0f, 1f);

            // Act
            var desc = UIButtonDescription.Default(color);

            // Assert
            Assert.AreEqual(color, desc.ColorReleased, "The released color must be set");
        }

        /// <summary>
        /// The texture factory must set the texture and white colors
        /// </summary>
        [TestMethod()]
        public void Default_WithTexture_ShouldSetTextureAndWhiteColors()
        {
            // Act
            var desc = UIButtonDescription.Default("tex.png");

            // Assert
            Assert.AreEqual("tex.png", desc.TextureReleased, "The released texture must be set");
            Assert.AreEqual(Color4.White, desc.ColorReleased, "The released color must be white");
            Assert.AreEqual(Color4.White, desc.ColorPressed, "The pressed color must be white");
        }

        /// <summary>
        /// The texture rectangle factory must set the UV map
        /// </summary>
        [TestMethod()]
        public void Default_WithTextureRect_ShouldSetUVMap()
        {
            // Arrange
            var rect = new Vector4(0, 0, 0.5f, 0.5f);

            // Act
            var desc = UIButtonDescription.Default("tex.png", rect);

            // Assert
            Assert.AreEqual(rect, desc.TextureReleasedUVMap, "The released UV map must be set");
        }

        /// <summary>
        /// The base two state factory must flag two state
        /// </summary>
        [TestMethod()]
        public void DefaultTwoState_ShouldFlagTwoState()
        {
            // Act
            var desc = UIButtonDescription.DefaultTwoStateButton();

            // Assert
            Assert.IsTrue(desc.TwoStateButton, "The button must be two state");
        }

        /// <summary>
        /// The two state color factory must set both state colors
        /// </summary>
        [TestMethod()]
        public void DefaultTwoState_WithColors_ShouldSetBothColors()
        {
            // Arrange
            var released = new Color4(0f, 1f, 0f, 1f);
            var pressed = new Color4(0f, 0f, 1f, 1f);

            // Act
            var desc = UIButtonDescription.DefaultTwoStateButton(released, pressed);

            // Assert
            Assert.AreEqual(released, desc.ColorReleased, "The released color must be set");
            Assert.AreEqual(pressed, desc.ColorPressed, "The pressed color must be set");
        }

        /// <summary>
        /// The two state texture factory must set both textures and the base size
        /// </summary>
        [TestMethod()]
        public void DefaultTwoState_WithTextures_ShouldSetBothTextures()
        {
            // Act
            var desc = UIButtonDescription.DefaultTwoStateButton("up.png", "down.png");

            // Assert
            Assert.AreEqual("up.png", desc.TextureReleased, "The released texture must be set");
            Assert.AreEqual("down.png", desc.TexturePressed, "The pressed texture must be set");
            Assert.AreEqual(120, desc.Width, "Width must be the base size");
        }

        /// <summary>
        /// The two state rectangle factory must set both UV maps and white colors
        /// </summary>
        [TestMethod()]
        public void DefaultTwoState_WithRects_ShouldSetBothUVMaps()
        {
            // Arrange
            var releasedRect = new Vector4(0, 0, 0.5f, 0.5f);
            var pressedRect = new Vector4(0.5f, 0.5f, 1, 1);

            // Act
            var desc = UIButtonDescription.DefaultTwoStateButton("tex.png", releasedRect, pressedRect);

            // Assert
            Assert.AreEqual(releasedRect, desc.TextureReleasedUVMap, "The released UV map must be set");
            Assert.AreEqual(pressedRect, desc.TexturePressedUVMap, "The pressed UV map must be set");
            Assert.AreEqual(Color4.White, desc.ColorReleased, "The released color must be white");
            Assert.AreEqual(Color4.White, desc.ColorPressed, "The pressed color must be white");
        }

        /// <summary>
        /// The font factory must attach the font and keep the default colors
        /// </summary>
        [TestMethod()]
        public void Default_WithFont_ShouldAttachFont()
        {
            // Arrange
            var font = FontDescription.Default(16);

            // Act
            var desc = UIButtonDescription.Default(font);

            // Assert
            Assert.AreSame(font, desc.Font, "The font must be attached");
            Assert.AreEqual(UIConfiguration.ForeColor, desc.ColorReleased, "The released color must stay the default");
        }

        /// <summary>
        /// The font and color factory must attach the font and the released color
        /// </summary>
        [TestMethod()]
        public void Default_WithFontAndColor_ShouldAttachFontAndReleasedColor()
        {
            // Arrange
            var font = FontDescription.Default(14);
            var color = new Color4(0f, 1f, 0f, 1f);

            // Act
            var desc = UIButtonDescription.Default(font, color);

            // Assert
            Assert.AreSame(font, desc.Font, "The font must be attached");
            Assert.AreEqual(color, desc.ColorReleased, "The released color must be set");
        }

        /// <summary>
        /// The font and texture factory must attach the font, the texture and white colors
        /// </summary>
        [TestMethod()]
        public void Default_WithFontAndTexture_ShouldAttachFontTextureAndWhiteColors()
        {
            // Arrange
            var font = FontDescription.Default(14);

            // Act
            var desc = UIButtonDescription.Default(font, "tex.png");

            // Assert
            Assert.AreSame(font, desc.Font, "The font must be attached");
            Assert.AreEqual("tex.png", desc.TextureReleased, "The released texture must be set");
            Assert.AreEqual(Color4.White, desc.ColorReleased, "The released color must be white");
            Assert.AreEqual(Color4.White, desc.ColorPressed, "The pressed color must be white");
        }

        /// <summary>
        /// The font, texture and rectangle factory must attach the font and the UV map
        /// </summary>
        [TestMethod()]
        public void Default_WithFontTextureAndRect_ShouldSetUVMap()
        {
            // Arrange
            var font = FontDescription.Default(14);
            var rect = new Color4(0f, 0f, 0.5f, 0.5f);

            // Act
            var desc = UIButtonDescription.Default(font, "tex.png", rect);

            // Assert
            Assert.AreSame(font, desc.Font, "The font must be attached");
            Assert.AreEqual("tex.png", desc.TextureReleased, "The released texture must be set");
            Assert.AreEqual(new Vector4(rect.Red, rect.Green, rect.Blue, rect.Alpha), desc.TextureReleasedUVMap, "The UV map must mirror the rectangle");
        }

        /// <summary>
        /// The two state font factory must flag two state and attach the font
        /// </summary>
        [TestMethod()]
        public void DefaultTwoState_WithFont_ShouldFlagAndAttachFont()
        {
            // Arrange
            var font = FontDescription.Default(14);

            // Act
            var desc = UIButtonDescription.DefaultTwoStateButton(font);

            // Assert
            Assert.IsTrue(desc.TwoStateButton, "The button must be two state");
            Assert.AreSame(font, desc.Font, "The font must be attached");
        }

        /// <summary>
        /// The two state font and colors factory must flag two state and set both colors
        /// </summary>
        [TestMethod()]
        public void DefaultTwoState_WithFontAndColors_ShouldSetBothColors()
        {
            // Arrange
            var font = FontDescription.Default(14);
            var released = new Color4(1f, 0f, 0f, 1f);
            var pressed = new Color4(0f, 0f, 1f, 1f);

            // Act
            var desc = UIButtonDescription.DefaultTwoStateButton(font, released, pressed);

            // Assert
            Assert.IsTrue(desc.TwoStateButton, "The button must be two state");
            Assert.AreEqual(released, desc.ColorReleased, "The released color must be set");
            Assert.AreEqual(pressed, desc.ColorPressed, "The pressed color must be set");
        }

        /// <summary>
        /// The two state font and textures factory must set both textures and the base size
        /// </summary>
        [TestMethod()]
        public void DefaultTwoState_WithFontAndTextures_ShouldSetBothTextures()
        {
            // Arrange
            var font = FontDescription.Default(14);

            // Act
            var desc = UIButtonDescription.DefaultTwoStateButton(font, "up.png", "down.png");

            // Assert
            Assert.IsTrue(desc.TwoStateButton, "The button must be two state");
            Assert.AreEqual("up.png", desc.TextureReleased, "The released texture must be set");
            Assert.AreEqual("down.png", desc.TexturePressed, "The pressed texture must be set");
            Assert.AreEqual(120, desc.Width, "Width must be the base size");
            Assert.AreEqual(50, desc.Height, "Height must be the base size");
        }

        /// <summary>
        /// The two state font and rectangles factory must set both UV maps and white colors
        /// </summary>
        [TestMethod()]
        public void DefaultTwoState_WithFontAndRects_ShouldSetBothUVMaps()
        {
            // Arrange
            var font = FontDescription.Default(14);
            var releasedRect = new Vector4(0, 0, 0.5f, 0.5f);
            var pressedRect = new Vector4(0.5f, 0.5f, 1, 1);

            // Act
            var desc = UIButtonDescription.DefaultTwoStateButton(font, "tex.png", releasedRect, pressedRect);

            // Assert
            Assert.IsTrue(desc.TwoStateButton, "The button must be two state");
            Assert.AreEqual(releasedRect, desc.TextureReleasedUVMap, "The released UV map must be set");
            Assert.AreEqual(pressedRect, desc.TexturePressedUVMap, "The pressed UV map must be set");
            Assert.AreEqual(Color4.White, desc.ColorReleased, "The released color must be white");
            Assert.AreEqual(Color4.White, desc.ColorPressed, "The pressed color must be white");
        }

        /// <summary>
        /// The family factory must build a font from the family name and size
        /// </summary>
        [TestMethod()]
        public void DefaultFromFamily_ShouldBuildFontFromFamily()
        {
            // Act
            var desc = UIButtonDescription.DefaultFromFamily("Verdana", 18);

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
            var desc = UIButtonDescription.DefaultFromFamily("Verdana", 18, FontMapStyles.Bold);

            // Assert
            Assert.AreEqual(FontMapStyles.Bold, desc.Font.Style, "The bold style must be applied");
        }

        /// <summary>
        /// The file factory must build a font from the file name and size
        /// </summary>
        [TestMethod()]
        public void DefaultFromFile_ShouldBuildFontFromFile()
        {
            // Act
            var desc = UIButtonDescription.DefaultFromFile("font.fnt", 20);

            // Assert
            Assert.AreEqual("font.fnt", desc.Font.FontFileName, "The font file name must be set");
            Assert.AreEqual(20, desc.Font.FontSize, "The font size must be set");
        }

        /// <summary>
        /// The file factory with style must apply the given style
        /// </summary>
        [TestMethod()]
        public void DefaultFromFile_WithStyle_ShouldApplyStyle()
        {
            // Act
            var desc = UIButtonDescription.DefaultFromFile("font.fnt", 20, FontMapStyles.Italic);

            // Assert
            Assert.AreEqual(FontMapStyles.Italic, desc.Font.Style, "The italic style must be applied");
        }

        /// <summary>
        /// The map factory must build a mapped font with texture color
        /// </summary>
        [TestMethod()]
        public void DefaultFromMap_ShouldBuildMappedFont()
        {
            // Act
            var desc = UIButtonDescription.DefaultFromMap("font.png", "font.map");

            // Assert
            Assert.AreEqual("font.png", desc.Font.FontMapping.ImageFile, "The image file must be set");
            Assert.AreEqual("font.map", desc.Font.FontMapping.MapFile, "The map file must be set");
            Assert.IsTrue(desc.Font.UseTextureColor, "The mapped font must use the texture color");
        }

        /// <summary>
        /// The two state family factory must flag two state and build the font
        /// </summary>
        [TestMethod()]
        public void DefaultTwoStateFromFamily_ShouldFlagAndBuildFont()
        {
            // Act
            var desc = UIButtonDescription.DefaultTwoStateButtonFromFamily("Verdana", 18);

            // Assert
            Assert.IsTrue(desc.TwoStateButton, "The button must be two state");
            Assert.AreEqual("Verdana", desc.Font.FontFamily, "The font family must be set");
            Assert.AreEqual(18, desc.Font.FontSize, "The font size must be set");
        }

        /// <summary>
        /// The two state family factory with style must apply the given style
        /// </summary>
        [TestMethod()]
        public void DefaultTwoStateFromFamily_WithStyle_ShouldApplyStyle()
        {
            // Act
            var desc = UIButtonDescription.DefaultTwoStateButtonFromFamily("Verdana", 18, FontMapStyles.Bold);

            // Assert
            Assert.IsTrue(desc.TwoStateButton, "The button must be two state");
            Assert.AreEqual(FontMapStyles.Bold, desc.Font.Style, "The bold style must be applied");
        }

        /// <summary>
        /// The two state file factory must flag two state and build the font
        /// </summary>
        [TestMethod()]
        public void DefaultTwoStateFromFile_ShouldFlagAndBuildFont()
        {
            // Act
            var desc = UIButtonDescription.DefaultTwoStateButtonFromFile("font.fnt", 20);

            // Assert
            Assert.IsTrue(desc.TwoStateButton, "The button must be two state");
            Assert.AreEqual("font.fnt", desc.Font.FontFileName, "The font file name must be set");
            Assert.AreEqual(20, desc.Font.FontSize, "The font size must be set");
        }

        /// <summary>
        /// The two state file factory with style must apply the given style
        /// </summary>
        [TestMethod()]
        public void DefaultTwoStateFromFile_WithStyle_ShouldApplyStyle()
        {
            // Act
            var desc = UIButtonDescription.DefaultTwoStateButtonFromFile("font.fnt", 20, FontMapStyles.Italic);

            // Assert
            Assert.IsTrue(desc.TwoStateButton, "The button must be two state");
            Assert.AreEqual(FontMapStyles.Italic, desc.Font.Style, "The italic style must be applied");
        }

        /// <summary>
        /// The two state map factory must flag two state and build the mapped font
        /// </summary>
        [TestMethod()]
        public void DefaultTwoStateFromMap_ShouldFlagAndBuildMappedFont()
        {
            // Act
            var desc = UIButtonDescription.DefaultTwoStateButtonFromMap("font.png", "font.map");

            // Assert
            Assert.IsTrue(desc.TwoStateButton, "The button must be two state");
            Assert.AreEqual("font.png", desc.Font.FontMapping.ImageFile, "The image file must be set");
            Assert.AreEqual("font.map", desc.Font.FontMapping.MapFile, "The map file must be set");
        }

        /// <summary>
        /// A constructed description must carry the configuration text defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldCarryTextDefaults()
        {
            // Act
            var desc = new UIButtonDescription();

            // Assert
            Assert.AreEqual(UIConfiguration.TextColor, desc.TextForeColor, "Text fore color must default to the config text color");
            Assert.AreEqual(TextHorizontalAlign.Center, desc.TextHorizontalAlign, "Text must default to centered");
            Assert.AreEqual(TextVerticalAlign.Middle, desc.TextVerticalAlign, "Text must default to middle");
        }
    }
}