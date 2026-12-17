using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.UI
{
    /// <summary>
    /// Tests for the font map parsed sentence struct
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FontMapParsedSentenceTests
    {
        public TestContext TestContext { get; set; }

        /// <summary>
        /// The sample factory must keep the text as a single part
        /// </summary>
        [TestMethod()]
        public void FromSample_ShouldKeepTextAsSinglePart()
        {
            // Act
            var sentence = FontMapParsedSentence.FromSample("hi");

            // Assert
            Assert.AreEqual("hi", sentence.Text, "The sentence text must be the sample");
            Assert.AreEqual(1, sentence.Count(), "The sentence must hold a single part");
            Assert.AreEqual("hi", sentence.GetPart(0).Text, "The single part must be the sample");
            Assert.AreEqual("hi", sentence.ToString(), "The text representation must be the sentence text");
        }

        /// <summary>
        /// A sentence without parts must count zero
        /// </summary>
        [TestMethod()]
        public void Count_WithoutParts_ShouldBeZero()
        {
            // Arrange
            var sentence = new FontMapParsedSentence { Text = "x", Parts = null, Colors = [], ShadowColors = [] };

            // Act and assert
            Assert.AreEqual(0, sentence.Count(), "A null part list must count zero");
        }

        /// <summary>
        /// An out of range part index must return an empty part
        /// </summary>
        [TestMethod()]
        public void GetPart_OutOfRange_ShouldReturnEmptyPart()
        {
            // Arrange
            var sentence = FontMapParsedSentence.FromSample("hi");

            // Act
            var part = sentence.GetPart(5);

            // Assert
            Assert.IsNull(part.Text, "An out of range part must have no text");
            Assert.AreEqual(0, part.Count(), "An out of range part must count zero");
        }
    }
}