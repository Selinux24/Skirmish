using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.UI
{
    /// <summary>
    /// Tests for the font map parsed part struct
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FontMapParsedPartTests
    {
        public TestContext TestContext { get; set; }

        /// <summary>
        /// The space part must hold a single space character
        /// </summary>
        [TestMethod()]
        public void Space_ShouldHoldSingleSpace()
        {
            // Act
            var part = FontMapParsedPart.Space;

            // Assert
            Assert.AreEqual(" ", part.Text, "The space part text must be a single space");
            Assert.IsEmpty(part.Colors, "The space part must have no colors");
            Assert.IsEmpty(part.ShadowColors, "The space part must have no shadow colors");
            Assert.AreEqual(1, part.Count(), "The space part must count one character");
        }

        /// <summary>
        /// The string factory must keep the text without colors
        /// </summary>
        [TestMethod()]
        public void FromString_ShouldKeepTextWithoutColors()
        {
            // Act
            var part = FontMapParsedPart.FromString("abc");

            // Assert
            Assert.AreEqual("abc", part.Text, "The part text must be the given string");
            Assert.IsEmpty(part.Colors, "The part must have no colors");
            Assert.IsEmpty(part.ShadowColors, "The part must have no shadow colors");
            Assert.AreEqual(3, part.Count(), "The part must count the string length");
        }

        /// <summary>
        /// The char factory must convert the character to text
        /// </summary>
        [TestMethod()]
        public void FromChar_ShouldConvertCharacterToText()
        {
            // Act
            var part = FontMapParsedPart.FromChar('x');

            // Assert
            Assert.AreEqual("x", part.Text, "The part text must be the character as string");
            Assert.AreEqual(1, part.Count(), "The part must count one character");
        }

        /// <summary>
        /// A part without text must count zero characters
        /// </summary>
        [TestMethod()]
        public void Count_ShouldReturnZeroForNullText()
        {
            // Act
            var part = new FontMapParsedPart();

            // Assert
            Assert.IsNull(part.Text, "The default part must have no text");
            Assert.AreEqual(0, part.Count(), "A part without text must count zero characters");
        }

        /// <summary>
        /// The text representation must be the part text
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldReturnPartText()
        {
            // Arrange
            var part = FontMapParsedPart.FromString("hello");

            // Act and assert
            Assert.AreEqual("hello", part.ToString(), "The text representation must be the part text");
        }
    }
}