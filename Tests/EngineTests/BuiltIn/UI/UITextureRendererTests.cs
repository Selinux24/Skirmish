using Engine;
using Engine.BuiltIn.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the texture renderer control
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UITextureRendererTests
    {
        static Game game;
        static Scene scene;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("UITextureRenderer testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a renderer and reads its assets
        /// </summary>
        static UITextureRenderer CreateRenderer(UITextureRendererDescription description)
        {
            var renderer = new UITextureRenderer(scene, "renderer", "Renderer");
            renderer.ReadAssets(description).GetAwaiter().GetResult();

            return renderer;
        }

        /// <summary>
        /// A renderer without texture must initialize without a texture
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithoutTexture_ShouldInitialize()
        {
            // Act
            var renderer = CreateRenderer(UITextureRendererDescription.Default(100f, 50f));

            // Assert
            Assert.IsNull(renderer.Texture, "The texture must be null");
            Assert.AreEqual(ColorChannels.NoAlpha, renderer.Channel, "The channel must be copied");
            Assert.IsFalse(renderer.BuffersReady, "The buffers are never ready in the test environment");
        }

        /// <summary>
        /// A renderer with texture must load the texture
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithTexture_ShouldLoadTexture()
        {
            // Act
            var renderer = CreateRenderer(UITextureRendererDescription.Default("Font.png", 100f, 50f));

            // Assert
            Assert.IsNotNull(renderer.Texture, "The texture must be loaded");
        }

        /// <summary>
        /// The texture index and channel must round trip
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var renderer = CreateRenderer(UITextureRendererDescription.Default(100f, 50f));

            // Act
            renderer.TextureIndex = 3;
            renderer.Channel = ColorChannels.Default;

            // Assert
            Assert.AreEqual(3u, renderer.TextureIndex, "The texture index must round trip");
            Assert.AreEqual(ColorChannels.Default, renderer.Channel, "The channel must round trip");
        }

        /// <summary>
        /// An invisible renderer must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_Invisible_ShouldReturnFalse()
        {
            // Arrange
            var renderer = CreateRenderer(UITextureRendererDescription.Default(100f, 50f));
            renderer.Visible = false;

            // Act
            bool drawn = renderer.Draw(default);

            // Assert
            Assert.IsFalse(drawn, "An invisible renderer must not draw");
        }

        /// <summary>
        /// A renderer with unready buffers must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_NotReady_ShouldReturnFalse()
        {
            // Arrange
            var renderer = CreateRenderer(UITextureRendererDescription.Default(100f, 50f));
            renderer.Visible = true;

            // Act
            bool drawn = renderer.Draw(default);

            // Assert
            Assert.IsFalse(drawn, "A renderer with unready buffers must not draw");
        }

        /// <summary>
        /// Disposing the renderer must not throw
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldNotThrow()
        {
            // Arrange
            var renderer = CreateRenderer(UITextureRendererDescription.Default("Font.png", 100f, 50f));

            // Act and assert
            renderer.Dispose();
            Assert.IsFalse(renderer.BuffersReady, "The renderer must dispose cleanly");
        }
    }
}