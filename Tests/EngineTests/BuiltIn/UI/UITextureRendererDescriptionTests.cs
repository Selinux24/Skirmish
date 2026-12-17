using Engine;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the texture renderer description
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UITextureRendererDescriptionTests
    {
        /// <summary>
        /// The size factory must set the size and channel
        /// </summary>
        [TestMethod()]
        public void Default_WithSize_ShouldSetSize()
        {
            // Act
            var desc = UITextureRendererDescription.Default(100f, 50f);

            // Assert
            Assert.AreEqual(100f, desc.Width, "The width must be set");
            Assert.AreEqual(50f, desc.Height, "The height must be set");
            Assert.AreEqual(ColorChannels.NoAlpha, desc.Channel, "The channel must be no alpha");
            Assert.AreEqual(Color4.White, desc.BaseColor, "The base color must be white");
            Assert.IsNull(desc.Textures, "The textures must be null");
        }

        /// <summary>
        /// The file and size factory must set the texture
        /// </summary>
        [TestMethod()]
        public void Default_WithFileAndSize_ShouldSetTexture()
        {
            // Act
            var desc = UITextureRendererDescription.Default("Font.png", 100f, 50f);

            // Assert
            Assert.AreEqual("Font.png", desc.Textures[0], "The texture must be set");
            Assert.AreEqual(100f, desc.Width, "The width must be set");
        }

        /// <summary>
        /// The bounds factory must copy the bounds
        /// </summary>
        [TestMethod()]
        public void Default_WithBounds_ShouldCopyBounds()
        {
            // Arrange
            var bounds = new Rect(5, 10, 100, 50);

            // Act
            var desc = UITextureRendererDescription.Default(bounds);

            // Assert
            Assert.AreEqual(5f, desc.Left, "The left must be copied");
            Assert.AreEqual(10f, desc.Top, "The top must be copied");
            Assert.AreEqual(100f, desc.Width, "The width must be copied");
            Assert.AreEqual(50f, desc.Height, "The height must be copied");
        }

        /// <summary>
        /// The file and bounds factory must set the texture and bounds
        /// </summary>
        [TestMethod()]
        public void Default_WithFileAndBounds_ShouldSetAll()
        {
            // Arrange
            var bounds = new Rect(5, 10, 100, 50);

            // Act
            var desc = UITextureRendererDescription.Default("Font.png", bounds);

            // Assert
            Assert.AreEqual("Font.png", desc.Textures[0], "The texture must be set");
            Assert.AreEqual(5f, desc.Left, "The left must be copied");
            Assert.AreEqual(50f, desc.Height, "The height must be copied");
        }

        /// <summary>
        /// The position factory must set the position and size
        /// </summary>
        [TestMethod()]
        public void Default_WithPosition_ShouldSetPosition()
        {
            // Act
            var desc = UITextureRendererDescription.Default(1f, 2f, 100f, 50f);

            // Assert
            Assert.AreEqual(1f, desc.Left, "The left must be set");
            Assert.AreEqual(2f, desc.Top, "The top must be set");
            Assert.AreEqual(100f, desc.Width, "The width must be set");
            Assert.AreEqual(50f, desc.Height, "The height must be set");
        }

        /// <summary>
        /// The file and position factory must set everything
        /// </summary>
        [TestMethod()]
        public void Default_WithFileAndPosition_ShouldSetAll()
        {
            // Act
            var desc = UITextureRendererDescription.Default("Font.png", 1f, 2f, 100f, 50f);

            // Assert
            Assert.AreEqual("Font.png", desc.Textures[0], "The texture must be set");
            Assert.AreEqual(1f, desc.Left, "The left must be set");
            Assert.AreEqual(2f, desc.Top, "The top must be set");
        }

        /// <summary>
        /// The properties must round trip through the setters and getters
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var desc = UITextureRendererDescription.Default();

            // Act
            desc.Textures = ["Font.png", "FontBad.png"];
            desc.TextureIndex = 2;
            desc.Channel = ColorChannels.Default;

            // Assert
            Assert.HasCount(2, desc.Textures, "The textures must round trip");
            Assert.AreEqual(2u, desc.TextureIndex, "The texture index must round trip");
            Assert.AreEqual(ColorChannels.Default, desc.Channel, "The channel must round trip");
            Assert.IsFalse(desc.EventsEnabled, "Events must be disabled by default");
        }
    }
}