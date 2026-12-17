using Engine;
using Engine.BuiltIn.UI;
using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the text box description
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UITextBoxDescriptionTests
    {
        /// <summary>
        /// The text factory must set the background and the text
        /// </summary>
        [TestMethod()]
        public void Default_WithText_ShouldSetBackgroundAndText()
        {
            // Act
            var desc = UITextBoxDescription.Default("Hello");

            // Assert
            Assert.IsNotNull(desc.Background, "The background must be set");
            Assert.AreEqual("Hello", desc.Text, "The text must be set");
        }

        /// <summary>
        /// The font factory must set the font and the background
        /// </summary>
        [TestMethod()]
        public void Default_WithFont_ShouldSetFont()
        {
            // Arrange
            var font = FontDescription.FromFamily("Arial", 12);

            // Act
            var desc = UITextBoxDescription.Default(font, "Hi");

            // Assert
            Assert.AreEqual("Arial", desc.Font.FontFamily, "The font must be set");
            Assert.AreEqual("Hi", desc.Text, "The text must be set");
            Assert.IsNotNull(desc.Background, "The background must be set");
        }

        /// <summary>
        /// The family factory must build a font from a family name
        /// </summary>
        [TestMethod()]
        public void DefaultFromFamily_ShouldBuildFont()
        {
            // Act
            var desc = UITextBoxDescription.DefaultFromFamily("Arial", 14, FontMapStyles.Bold);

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
            var desc = UITextBoxDescription.DefaultFromFile("Font.txt", 10);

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
            var desc = UITextBoxDescription.DefaultFromMap("Font.png", "Font.txt");

            // Assert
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
            var desc = UITextBoxDescription.Default();

            // Act
            desc.Cursor = '_';
            desc.TabSpaces = 8;
            desc.Size = 100;
            desc.MultiLine = true;

            // Assert
            Assert.AreEqual('_', desc.Cursor, "The cursor must round trip");
            Assert.AreEqual(8, desc.TabSpaces, "The tab spaces must round trip");
            Assert.AreEqual(100, desc.Size, "The size must round trip");
            Assert.IsTrue(desc.MultiLine, "The multi line flag must round trip");
        }
    }
}