using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.UI
{
    /// <summary>
    /// Tests for the font map character struct
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FontMapCharTests
    {
        public TestContext TestContext { get; set; }

        const float Tolerance = 1e-3f;

        /// <summary>
        /// The character fields must store the values assigned to them
        /// </summary>
        [TestMethod()]
        public void Fields_ShouldStoreAssignedValues()
        {
            // Act
            var charMap = new FontMapChar { X = 1f, Y = 2f, Width = 3f, Height = 4f };

            // Assert
            Assert.AreEqual(1f, charMap.X, Tolerance, "The x coordinate must be stored");
            Assert.AreEqual(2f, charMap.Y, Tolerance, "The y coordinate must be stored");
            Assert.AreEqual(3f, charMap.Width, Tolerance, "The width must be stored");
            Assert.AreEqual(4f, charMap.Height, Tolerance, "The height must be stored");
        }

        /// <summary>
        /// The text representation must list every field
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldListEveryField()
        {
            // Arrange
            var charMap = new FontMapChar { X = 1f, Y = 2f, Width = 3f, Height = 4f };

            // Act
            var text = charMap.ToString();

            // Assert
            Assert.AreEqual("X: 1; Y: 2; Width: 3; Height: 4", text, "The text representation must list every field");
        }
    }
}