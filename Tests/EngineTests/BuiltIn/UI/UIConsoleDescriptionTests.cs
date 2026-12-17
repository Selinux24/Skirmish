using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using Logger;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the console description
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIConsoleDescriptionTests
    {
        /// <summary>
        /// The default factory must use the monospaced font and a background
        /// </summary>
        [TestMethod()]
        public void Default_ShouldUseMonospacedFont()
        {
            // Act
            var desc = UIConsoleDescription.Default();

            // Assert
            Assert.AreEqual(UIConfiguration.MonospacedFont.FontFamily, desc.Font.FontFamily, "The monospaced font must be used");
            Assert.IsNotNull(desc.Background, "The background must be set");
            Assert.AreEqual(10, desc.LogLinesSmall, "The small log lines must be ten");
            Assert.AreEqual(50, desc.LogLinesBig, "The big log lines must be fifty");
            Assert.AreEqual(TimeSpan.FromMilliseconds(100), desc.UpdateInterval, "The update interval must be 100 ms");
        }

        /// <summary>
        /// The color factory must set the background color
        /// </summary>
        [TestMethod()]
        public void Default_WithColor_ShouldSetBackgroundColor()
        {
            // Arrange
            var color = new Color4(0.1f, 0.2f, 0.3f, 1f);

            // Act
            var desc = UIConsoleDescription.Default(color);

            // Assert
            Assert.AreEqual(color, desc.Background.BaseColor, "The background color must be set");
        }

        /// <summary>
        /// The file factory must set the background texture
        /// </summary>
        [TestMethod()]
        public void FromFile_ShouldSetBackgroundTexture()
        {
            // Act
            var desc = UIConsoleDescription.FromFile("bg.png");

            // Assert
            Assert.IsNotNull(desc.Background, "The background must be set");
            Assert.AreEqual("bg.png", desc.Background.Textures[0], "The background texture must be set");
        }

        /// <summary>
        /// The properties must round trip through the setters and getters
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var desc = UIConsoleDescription.Default();
            static string formatter(LogEntry _) => "line";
            static bool filter(LogEntry _) => true;

            // Act
            desc.LogLinesSmall = 5;
            desc.LogLinesBig = 30;
            desc.LogFormatterFunc = formatter;
            desc.LogFilterFunc = filter;
            desc.UpdateInterval = TimeSpan.FromSeconds(1);

            // Assert
            Assert.AreEqual(5, desc.LogLinesSmall, "The small log lines must round trip");
            Assert.AreEqual(30, desc.LogLinesBig, "The big log lines must round trip");
            Assert.AreEqual(formatter, desc.LogFormatterFunc, "The formatter must round trip");
            Assert.AreEqual(filter, desc.LogFilterFunc, "The filter must round trip");
            Assert.AreEqual(TimeSpan.FromSeconds(1), desc.UpdateInterval, "The update interval must round trip");
        }
    }
}