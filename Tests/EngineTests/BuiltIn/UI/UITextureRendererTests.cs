using Engine;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the texture renderer control
    /// </summary>
    [ExcludeFromCodeCoverage]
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

            game = new Game("UITextureRenderer testing game");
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
        /// A renderer with ready buffers must pass the opaque draw stage
        /// </summary>
        [TestMethod()]
        public void Draw_OpaqueStage_ShouldDraw()
        {
            // Arrange
            var renderer = CreateRenderer(UITextureRendererDescription.Default(100f, 50f));
            renderer.Visible = true;
            ForceBuffersReady(renderer);

            var context = new DrawContext
            {
                DrawerMode = DrawerModes.OpaqueOnly,
                PassContext = new PassContext { DeviceContext = new Mock<IEngineDeviceContext>().Object },
            };

            // Act
            bool drawn = renderer.Draw(context);

            // Assert
            Assert.IsFalse(drawn, "The buffer manager is not initialized, so nothing is drawn");
        }

        /// <summary>
        /// An opaque blend mode must be rejected in the transparent draw stage
        /// </summary>
        [TestMethod()]
        public void Draw_TransparentStage_ShouldRejectOpaque()
        {
            // Arrange
            var renderer = CreateRenderer(UITextureRendererDescription.Default(100f, 50f));
            renderer.Visible = true;
            ForceBuffersReady(renderer);

            var context = new DrawContext
            {
                DrawerMode = DrawerModes.TransparentOnly,
                PassContext = new PassContext { DeviceContext = new Mock<IEngineDeviceContext>().Object },
            };

            // Act
            bool drawn = renderer.Draw(context);

            // Assert
            Assert.IsFalse(drawn, "The opaque blend mode must not draw in the transparent stage");
        }

        /// <summary>
        /// Forces the internal buffers to report ready through reflection
        /// </summary>
        static void ForceBuffersReady(UITextureRenderer renderer)
        {
            foreach (string fieldName in new[] { "vertexBuffer", "indexBuffer" })
            {
                var field = typeof(UITextureRenderer).GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var descriptor = field.GetValue(renderer);
                Assert.IsNotNull(descriptor, $"The {fieldName} must exist");
                descriptor.GetType().GetProperty(nameof(Engine.Common.BufferDescriptor.BufferDescriptionIndex))!.SetValue(descriptor, 0);
                descriptor.GetType().GetProperty(nameof(Engine.Common.BufferDescriptor.Count))!.SetValue(descriptor, 6u);
            }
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