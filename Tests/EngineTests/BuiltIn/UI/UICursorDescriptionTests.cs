using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the cursor description
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UICursorDescriptionTests
    {
        /// <summary>
        /// The basic factory must set the texture and size
        /// </summary>
        [TestMethod()]
        public void Default_Basic_ShouldSetTextureAndSize()
        {
            // Act
            var desc = UICursorDescription.Default("cursor.png", 16f, 16f);

            // Assert
            Assert.AreEqual("cursor.png", desc.Textures[0], "The texture must be set");
            Assert.AreEqual(16f, desc.Width, "The width must be set");
            Assert.AreEqual(16f, desc.Height, "The height must be set");
            Assert.IsFalse(desc.Centered, "The cursor must not be centered");
            Assert.AreEqual(Vector2.Zero, desc.Delta, "The delta must be zero");
        }

        /// <summary>
        /// The centered factory must set the centered flag
        /// </summary>
        [TestMethod()]
        public void Default_Centered_ShouldSetCentered()
        {
            // Act
            var desc = UICursorDescription.Default("cursor.png", 16f, 16f, true);

            // Assert
            Assert.IsTrue(desc.Centered, "The cursor must be centered");
        }

        /// <summary>
        /// The delta factory must set the position delta
        /// </summary>
        [TestMethod()]
        public void Default_WithDelta_ShouldSetDelta()
        {
            // Arrange
            var delta = new Vector2(2f, -3f);

            // Act
            var desc = UICursorDescription.Default("cursor.png", 16f, 16f, false, delta);

            // Assert
            Assert.AreEqual(delta, desc.Delta, "The delta must be set");
        }

        /// <summary>
        /// The color factory must set the base color
        /// </summary>
        [TestMethod()]
        public void Default_WithColor_ShouldSetColor()
        {
            // Arrange
            var color = new Color4(0.2f, 0.4f, 0.6f, 1f);

            // Act
            var desc = UICursorDescription.Default("cursor.png", 16f, 16f, false, color);

            // Assert
            Assert.AreEqual(color, desc.BaseColor, "The base color must be set");
        }

        /// <summary>
        /// The full factory must set every property
        /// </summary>
        [TestMethod()]
        public void Default_Full_ShouldSetAll()
        {
            // Arrange
            var delta = new Vector2(1f, 1f);
            var color = new Color4(0.2f, 0.4f, 0.6f, 1f);

            // Act
            var desc = UICursorDescription.Default("cursor.png", 32f, 24f, true, delta, color);

            // Assert
            Assert.AreEqual("cursor.png", desc.Textures[0], "The texture must be set");
            Assert.AreEqual(32f, desc.Width, "The width must be set");
            Assert.AreEqual(24f, desc.Height, "The height must be set");
            Assert.IsTrue(desc.Centered, "The cursor must be centered");
            Assert.AreEqual(delta, desc.Delta, "The delta must be set");
            Assert.AreEqual(color, desc.BaseColor, "The base color must be set");
        }
    }
}