using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the sprite description
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SpriteDescriptionTests
    {
        public TestContext TestContext { get; set; }

        /// <summary>
        /// The size default must keep the given dimensions
        /// </summary>
        [TestMethod()]
        public void Default_Size_ShouldKeepDimensions()
        {
            // Act
            var description = SpriteDescription.Default(10f, 20f);

            // Assert
            Assert.AreEqual(10f, description.Width, "The width must be the given one");
            Assert.AreEqual(20f, description.Height, "The height must be the given one");
            Assert.IsFalse(description.FitParent, "A plain sprite must not fit the parent");
        }

        /// <summary>
        /// The color default must keep the given color
        /// </summary>
        [TestMethod()]
        public void Default_Color_ShouldKeepColor()
        {
            // Arrange
            var color = new Color4(0.25f, 0.5f, 0.75f, 1f);

            // Act
            var description = SpriteDescription.Default(color, 5f, 6f);

            // Assert
            Assert.AreEqual(color, description.BaseColor, "The base color must be the given one");
            Assert.AreEqual(5f, description.Width, "The width must be the given one");
            Assert.AreEqual(6f, description.Height, "The height must be the given one");
        }

        /// <summary>
        /// The texture default must hold the texture list and the white color
        /// </summary>
        [TestMethod()]
        public void Default_Texture_ShouldHoldTextureAndWhiteColor()
        {
            // Act
            var description = SpriteDescription.Default("sprite.png", 7f, 8f);

            // Assert
            Assert.HasCount(1, description.Textures, "The texture list must hold one texture");
            Assert.AreEqual("sprite.png", description.Textures[0], "The texture must be the given file");
            Assert.AreEqual(Color4.White, description.BaseColor, "The textured sprite must be white by default");
            Assert.AreEqual(7f, description.Width, "The width must be the given one");
            Assert.AreEqual(8f, description.Height, "The height must be the given one");
        }

        /// <summary>
        /// The background factories must fit the parent
        /// </summary>
        [TestMethod()]
        public void Background_ShouldFitParent()
        {
            // Act
            var sizeBackground = SpriteDescription.Background(3f, 4f);
            var colorBackground = SpriteDescription.Background(Color4.Black, 3f, 4f);
            var textureBackground = SpriteDescription.Background("bg.png", 3f, 4f);

            // Assert
            Assert.IsTrue(sizeBackground.FitParent, "The size background must fit the parent");
            Assert.AreEqual(3f, sizeBackground.Width, "The width must be the given one");
            Assert.IsTrue(colorBackground.FitParent, "The color background must fit the parent");
            Assert.AreEqual(Color4.Black, colorBackground.BaseColor, "The color must be kept");
            Assert.IsTrue(textureBackground.FitParent, "The texture background must fit the parent");
            Assert.AreEqual("bg.png", textureBackground.Textures[0], "The texture must be kept");
        }

        /// <summary>
        /// A new sprite must expose the field defaults
        /// </summary>
        [TestMethod()]
        public void NewSprite_ShouldExposeFieldDefaults()
        {
            // Act
            var description = new SpriteDescription();

            // Assert
            Assert.IsFalse(description.EventsEnabled, "The sprite events must be disabled by default");
            Assert.AreEqual(SpriteDrawDirections.Horizontal, description.DrawDirection, "The draw direction must be horizontal by default");
            Assert.AreEqual(0u, description.TextureIndex, "The texture index must be zero by default");
            Assert.IsNull(description.UVMap, "The UV map must be null by default");
            Assert.IsNull(description.Textures, "The textures must be null by default");
        }
    }
}