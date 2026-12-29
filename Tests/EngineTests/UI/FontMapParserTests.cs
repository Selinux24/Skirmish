using Engine.Mathematics;
using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests.UI
{
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class FontMapParserTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod]
        public void ParseSentenceEmptyTest()
        {
            // Arrange
            string text = string.Empty;
            Color4 defaultForeColor = Color.White; // Blanco
            Color4 defaultShadowColor = Color.Black; // Negro

            // Act
            var result = FontMapParser.ParseSentence(text, defaultForeColor, defaultShadowColor);

            // Assert
            Assert.AreEqual(string.Empty, result.Text);
            Assert.IsEmpty(result.Parts);
            Assert.IsEmpty(result.Colors);
            Assert.IsEmpty(result.ShadowColors);
        }
        [TestMethod]
        public void ParseSentenceTest()
        {
            // Arrange
            string text = "Hello I'm your father";
            Color4 defaultForeColor = Color.White; // Blanco
            Color4 defaultShadowColor = Color.Black; // Negro

            // Act
            var result = FontMapParser.ParseSentence(text, defaultForeColor, defaultShadowColor);

            // Assert
            Assert.AreEqual(text, result.Text);
            Assert.HasCount(7, result.Parts);
            Assert.HasCount(7, result.Colors);
            Assert.HasCount(7, result.ShadowColors);
            Assert.AreEqual("Hello", result.GetPart(0).Text);
            Assert.AreEqual(" ", result.GetPart(1).Text);
            Assert.AreEqual("I'm", result.GetPart(2).Text);
            Assert.AreEqual(" ", result.GetPart(3).Text);
            Assert.AreEqual("your", result.GetPart(4).Text);
            Assert.AreEqual(" ", result.GetPart(5).Text);
            Assert.AreEqual("father", result.GetPart(6).Text);
        }
        [TestMethod]
        public void ParseSentenceWithColorsTest()
        {
            // Arrange
            string text = $"{Color.Red}H{Color.White}ello";
            Color4 defaultForeColor = Color.White;
            Color4 defaultShadowColor = Color.Transparent;

            // Act
            var result = FontMapParser.ParseSentence(text, defaultForeColor, defaultShadowColor);

            // Assert
            Assert.AreEqual("Hello", result.Text);
            Assert.HasCount(1, result.Parts);

            Assert.HasCount(1, result.Colors);
            Assert.HasCount(5, result.Colors[0]);
            Assert.AreSequenceEqual([Color.Red, Color.White, Color.White, Color.White, Color.White], result.Colors[0], SequenceOrder.InAnyOrder);
            Assert.HasCount(1, result.ShadowColors);
            Assert.HasCount(5, result.ShadowColors[0]);
            Assert.AreSequenceEqual([Color.Transparent, Color.Transparent, Color.Transparent, Color.Transparent, Color.Transparent], result.ShadowColors[0], SequenceOrder.InAnyOrder);

            var part = result.GetPart(0);
            Assert.AreEqual("Hello", part.Text);
            Assert.AreSequenceEqual([Color.Red, Color.White, Color.White, Color.White, Color.White], part.Colors, SequenceOrder.InAnyOrder);
            Assert.AreSequenceEqual([Color.Transparent, Color.Transparent, Color.Transparent, Color.Transparent, Color.Transparent], part.ShadowColors, SequenceOrder.InAnyOrder);
        }
        [TestMethod]
        public void ParseSentenceDigitRightAfterColorCodeTest()
        {
            // Arrange: digits right after a float color code must survive as text
            string text = $"{Color4.White}1{Color4.Black}5";

            // Act
            var result = FontMapParser.ParseSentence(text, Color4.Black, Color4.Transparent);

            // Assert
            Assert.AreEqual("15", result.Text);
            Assert.HasCount(1, result.Parts);
            Assert.HasCount(2, result.Colors[0]);
            Assert.AreEqual(Color4.White, result.Colors[0][0]);
            Assert.AreEqual(Color4.Black, result.Colors[0][1]);
        }
        [TestMethod]
        public void ParseSentenceWithAdjacentColorsTest()
        {
            // Arrange: two color codes with no text between them map to the same parsed position
            string text = $"{Color.Red}{Color.Green}Hello";
            Color4 defaultForeColor = Color.Black;
            Color4 defaultShadowColor = Color.Transparent;

            // Act
            var result = FontMapParser.ParseSentence(text, defaultForeColor, defaultShadowColor);

            // Assert: the last code wins, no duplicate key exception
            Assert.AreEqual("Hello", result.Text);
            Assert.HasCount(1, result.Parts);
            Assert.HasCount(5, result.Colors[0]);
            Assert.AreSequenceEqual(
                [(Color4)Color.Green, (Color4)Color.Green, (Color4)Color.Green, (Color4)Color.Green, (Color4)Color.Green],
                result.Colors[0]);
        }
        [TestMethod]
        public void ParseSentenceWithAdjacentShadowColorsTest()
        {
            // Arrange: adjacent fore and shadow code pairs map to the same parsed position
            string text = $"{Color.Red}|{Color.Black}{Color.Green}|{Color.Blue}Hello";
            Color4 defaultForeColor = Color.Black;
            Color4 defaultShadowColor = Color.Transparent;

            // Act
            var result = FontMapParser.ParseSentence(text, defaultForeColor, defaultShadowColor);

            // Assert: the last fore and shadow codes win
            Assert.AreEqual("Hello", result.Text);
            Assert.HasCount(1, result.Parts);
            Assert.HasCount(5, result.Colors[0]);
            Assert.HasCount(5, result.ShadowColors[0]);
            Assert.AreSequenceEqual(
                [(Color4)Color.Green, (Color4)Color.Green, (Color4)Color.Green, (Color4)Color.Green, (Color4)Color.Green],
                result.Colors[0]);
            Assert.AreSequenceEqual(
                [(Color4)Color.Blue, (Color4)Color.Blue, (Color4)Color.Blue, (Color4)Color.Blue, (Color4)Color.Blue],
                result.ShadowColors[0]);
        }
    }
}
