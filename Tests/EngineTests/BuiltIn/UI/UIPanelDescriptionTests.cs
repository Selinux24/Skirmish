using Engine;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the panel description
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIPanelDescriptionTests
    {
        public TestContext TestContext { get; set; }

        static Game game;
        static Scene scene;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("UIPanelDescription testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// The default panel must create a plain background
        /// </summary>
        [TestMethod()]
        public void Default_ShouldCreatePlainBackground()
        {
            // Act
            var description = UIPanelDescription.Default();

            // Assert
            Assert.IsNotNull(description.Background, "The background must be created");
            Assert.IsNull(description.Background.Textures, "The plain background must have no textures");
            Assert.AreEqual(default, description.GridLayout, "The grid layout must default to its default value");
        }

        /// <summary>
        /// The color default must tint the background
        /// </summary>
        [TestMethod()]
        public void Default_Color_ShouldTintBackground()
        {
            // Arrange
            var color = new Color4(0.1f, 0.2f, 0.3f, 1f);

            // Act
            var description = UIPanelDescription.Default(color);

            // Assert
            Assert.AreEqual(color, description.Background.BaseColor, "The background must use the tint color");
        }

        /// <summary>
        /// The texture default must keep the texture file
        /// </summary>
        [TestMethod()]
        public void Default_Texture_ShouldKeepTexture()
        {
            // Act
            var description = UIPanelDescription.Default("panel.png");

            // Assert
            Assert.AreEqual("panel.png", description.Background.Textures[0], "The background must use the texture file");
        }

        /// <summary>
        /// The screen panel must cover the render area
        /// </summary>
        [TestMethod()]
        public void Screen_ShouldCoverRenderArea()
        {
            // Act
            var description = UIPanelDescription.Screen(scene);

            // Assert
            Assert.AreEqual(0f, description.Left, "The left must be zero");
            Assert.AreEqual(0f, description.Top, "The top must be zero");
            Assert.AreEqual(game.Form.RenderWidth, description.Width, "The width must match the render width");
            Assert.AreEqual(game.Form.RenderHeight, description.Height, "The height must match the render height");
        }

        /// <summary>
        /// The screen panel with color must cover the render area and tint
        /// </summary>
        [TestMethod()]
        public void Screen_Color_ShouldCoverAndTint()
        {
            // Arrange
            var color = Color4.Black;

            // Act
            var description = UIPanelDescription.Screen(scene, color);

            // Assert
            Assert.AreEqual(game.Form.RenderWidth, description.Width, "The width must match the render width");
            Assert.AreEqual(color, description.Background.BaseColor, "The background must use the tint color");
        }

        /// <summary>
        /// The screen panel with texture must cover the render area and keep the texture
        /// </summary>
        [TestMethod()]
        public void Screen_Texture_ShouldCoverAndKeepTexture()
        {
            // Act
            var description = UIPanelDescription.Screen(scene, "bg.png");

            // Assert
            Assert.AreEqual(game.Form.RenderHeight, description.Height, "The height must match the render height");
            Assert.AreEqual("bg.png", description.Background.Textures[0], "The background must use the texture file");
        }

        /// <summary>
        /// A new panel must disable events by default
        /// </summary>
        [TestMethod()]
        public void NewPanel_ShouldDisableEvents()
        {
            // Act
            var description = new UIPanelDescription();

            // Assert
            Assert.IsFalse(description.EventsEnabled, "The panel events must be disabled by default");
        }
    }
}