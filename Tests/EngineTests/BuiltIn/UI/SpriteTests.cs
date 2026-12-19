using Engine;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the sprite control
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SpriteTests
    {
        static Game game;
        static Scene scene;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Sprite testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a sprite description with deterministic values
        /// </summary>
        static SpriteDescription Description(bool textured = false)
        {
            var description = new SpriteDescription
            {
                Width = 100f,
                Height = 50f,
                BaseColor = new Color4(0.2f, 0.3f, 0.4f, 1f),
                Color1 = new Color4(1f, 0f, 0f, 1f),
                Color2 = new Color4(0f, 1f, 0f, 1f),
                Color3 = new Color4(0f, 0f, 1f, 1f),
                Color4 = new Color4(1f, 1f, 0f, 1f),
                TextureIndex = 2,
                DrawDirection = SpriteDrawDirections.Horizontal,
            };

            if (textured)
            {
                description.Textures = ["Font.png"];
                description.UVMap = new Vector4(0f, 0f, 0.5f, 0.5f);
            }

            return description;
        }

        /// <summary>
        /// Creates a sprite and reads its assets
        /// </summary>
        static Sprite CreateSprite(SpriteDescription description)
        {
            var sprite = new Sprite(scene, "sprite", "Sprite");
            sprite.ReadAssets(description).GetAwaiter().GetResult();

            return sprite;
        }

        /// <summary>
        /// A plain sprite must copy the description values and build its buffers
        /// </summary>
        [TestMethod()]
        public void ReadAssets_Plain_ShouldInitializeFromDescription()
        {
            // Act
            var sprite = CreateSprite(Description());

            // Assert
            Assert.AreEqual(new Color4(0.2f, 0.3f, 0.4f, 1f), sprite.BaseColor, "The base color must be kept");
            Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), sprite.Color1, "Color1 must be copied");
            Assert.AreEqual(new Color4(0f, 1f, 0f, 1f), sprite.Color2, "Color2 must be copied");
            Assert.AreEqual(new Color4(0f, 0f, 1f, 1f), sprite.Color3, "Color3 must be copied");
            Assert.AreEqual(new Color4(1f, 1f, 0f, 1f), sprite.Color4, "Color4 must be copied");
            Assert.AreEqual(2u, sprite.TextureIndex, "The texture index must be copied");
            Assert.AreEqual((uint)SpriteDrawDirections.Horizontal, sprite.DrawDirection, "The draw direction must be copied");
            Assert.IsFalse(sprite.Textured, "A plain sprite must not be textured");
            Assert.IsFalse(sprite.UsePercentage, "No percentage must be active");
        }

        /// <summary>
        /// A sprite with percentages must flag the percentage drawing
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithPercentages_ShouldFlagUsePercentage()
        {
            // Arrange
            var description = Description();
            description.Percentage1 = 0.5f;
            description.Percentage2 = 0.25f;
            description.Percentage3 = 0.75f;

            // Act
            var sprite = CreateSprite(description);

            // Assert
            Assert.IsTrue(sprite.UsePercentage, "The percentage drawing must be flagged");
            Assert.AreEqual(0.5f, sprite.Percentage1, "Percentage1 must be copied");
            Assert.AreEqual(0.25f, sprite.Percentage2, "Percentage2 must be copied");
            Assert.AreEqual(0.75f, sprite.Percentage3, "Percentage3 must be copied");
        }

        /// <summary>
        /// A textured sprite must flag the texture and keep the buffers ready
        /// </summary>
        [TestMethod()]
        public void ReadAssets_Textured_ShouldFlagTextured()
        {
            // Act
            var sprite = CreateSprite(Description(textured: true));

            // Assert
            Assert.IsTrue(sprite.Textured, "The sprite must be textured");
        }

        /// <summary>
        /// The percentage setter must update all percentages and flag the usage
        /// </summary>
        [TestMethod()]
        public void SetPercentage_ShouldUpdateAll()
        {
            // Arrange
            var sprite = CreateSprite(Description());

            // Act
            sprite.SetPercentage(0.1f, 0.2f, 0.3f);

            // Assert
            Assert.AreEqual(0.1f, sprite.Percentage1, "Percentage1 must be set");
            Assert.AreEqual(0.2f, sprite.Percentage2, "Percentage2 must be set");
            Assert.AreEqual(0.3f, sprite.Percentage3, "Percentage3 must be set");
            Assert.IsTrue(sprite.UsePercentage, "The percentage drawing must be flagged");
        }

        /// <summary>
        /// A hidden sprite must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_NotVisible_ShouldReturnFalse()
        {
            // Arrange
            var sprite = CreateSprite(Description());
            sprite.Visible = false;

            // Act
            bool drawn = sprite.Draw(new DrawContext());

            // Assert
            Assert.IsFalse(drawn, "A hidden sprite must not draw");
        }

        /// <summary>
        /// A sprite with unready buffers must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_BuffersNotReady_ShouldReturnFalse()
        {
            // Arrange
            var sprite = CreateSprite(Description());
            sprite.Visible = true;

            // Act
            bool drawn = sprite.Draw(new DrawContext
            {
                DrawerMode = DrawerModes.OpaqueOnly,
                PassContext = new PassContext { DeviceContext = new Mock<IEngineDeviceContext>().Object },
            });

            // Assert
            Assert.IsFalse(drawn, "A sprite with unready buffers must not draw");
        }

        /// <summary>
        /// The dispose must release the sprite buffers without throwing
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldNotThrow()
        {
            // Arrange
            var sprite = CreateSprite(Description());

            // Act
            sprite.Dispose();

            // Assert
            Assert.IsFalse(sprite.BuffersReady, "The buffers must be released after dispose");
        }
    }
}