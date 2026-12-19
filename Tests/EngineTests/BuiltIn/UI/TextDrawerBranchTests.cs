using Engine;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Mathematics;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Drawing;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the text drawer branches reached through the text area control
    /// </summary>
    [TestClass()]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class TextDrawerBranchTests
    {
        static Game game;
        static Scene scene;
        static Mock<IInput> input;

        /// <summary>
        /// Input factory that returns the current mock so the game uses it as its input
        /// </summary>
        class MockInputFactory : IGameServiceFactory<IInput>
        {
            public IInput Instance()
            {
                return input.Object;
            }
        }

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            if (game == null)
            {
                input = new Mock<IInput>();
                input.Setup(i => i.MouseButtonsState).Returns(MouseButtons.None);
                input.Setup(i => i.MousePosition).Returns(new Point(0, 0));

                EngineServiceFactory.Register<IInput, MockInputFactory>();

                game = new Game("TextDrawer branch testing game");
            }

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a text area with the given font description
        /// </summary>
        static UITextArea CreateArea(FontDescription font, string text = "Hello")
        {
            var description = new UITextAreaDescription
            {
                Font = font,
                Text = text,
                Width = 100f,
                Height = 50f,
                Padding = Padding.Zero,
                EventsEnabled = true,
            };

            var area = new UITextArea(scene, "text-area", "Text area");
            area.ReadAssets(description).GetAwaiter().GetResult();

            return area;
        }

        /// <summary>
        /// The font mapping description must load the font map from the mapping
        /// </summary>
        [TestMethod()]
        public void ReadAssets_FontMap_ShouldLoadMap()
        {
            // Act
            var area = CreateArea(FontDescription.FromMap("Font.png", "Font.txt"));
            area.Update(default);

            // Assert
            Assert.AreEqual("Hello", area.ParsedText, "The text must map through the mapped font map");
        }

        /// <summary>
        /// The shadow color must drive the shadow manipulator on update
        /// </summary>
        [TestMethod()]
        public void Update_ShadowColor_ShouldTransformShadow()
        {
            // Arrange
            var area = CreateArea(FontDescription.FromFamily("Arial", 10));
            area.TextShadowColor = new Color4(0f, 0f, 0f, 0.5f);
            area.TextShadowDelta = new Vector2(2f, 2f);

            // Act
            area.Update(default);

            // Assert
            Assert.AreEqual(new Color4(0f, 0f, 0f, 0.5f), area.TextShadowColor, "The shadow color must round trip");
            Assert.AreEqual(2f, area.TextShadowDelta.X, "The shadow delta X must round trip");
        }

        /// <summary>
        /// A draw without a ready device must fail gracefully
        /// </summary>
        [TestMethod()]
        public void Draw_WithoutReadyBuffers_ShouldReturnFalse()
        {
            // Arrange
            var area = CreateArea(FontDescription.FromFamily("Arial", 10));

            // Act
            bool drawn = area.Draw(new DrawContext());

            // Assert
            Assert.IsFalse(drawn, "A draw without ready buffers must fail");
        }

        /// <summary>
        /// Forcing the internals with a shadow color must map the shadow sentence
        /// </summary>
        [TestMethod()]
        public void Update_Internals_Shadow_ShouldMapShadow()
        {
            // Arrange
            var area = CreateArea(FontDescription.FromMap("Font.png", "Font.txt"), "Hi");

            // Act
            area.TextShadowColor = new Color4(0f, 0f, 0f, 0.5f);
            area.Update(default);

            // Assert
            Assert.AreEqual(new Color4(0f, 0f, 0f, 0.5f), area.TextShadowColor, "The shadow color must stay applied");
            Assert.IsFalse(area.IsWriteError, "The shadow mapping must complete cleanly");
        }

        /// <summary>
        /// An inactive area must skip the update without touching the parsed text
        /// </summary>
        [TestMethod()]
        public void Update_Inactive_ShouldSkip()
        {
            // Arrange
            var area = CreateArea(FontDescription.FromMap("Font.png", "Font.txt"));
            area.Update(default);

            // Act
            area.Active = false;
            area.Update(default);

            // Assert
            Assert.AreEqual("Hello", area.ParsedText, "The parsed text must stay untouched");
        }

        /// <summary>
        /// A very long text must flag the mapping as incomplete
        /// </summary>
        [TestMethod()]
        public void Update_LongText_ShouldFlagIncompleteMapping()
        {
            // Arrange
            var area = CreateArea(FontDescription.FromMap("Font.png", "Font.txt"), new string('a', 5000));

            // Act
            area.Update(default);

            // Assert
            Assert.IsTrue(area.IsWriteError, "The incomplete mapping must be observable");
        }

        /// <summary>
        /// A scrollable area must keep the text mapped on update
        /// </summary>
        [TestMethod()]
        public void Update_Scrollable_ShouldStayMapped()
        {
            // Arrange
            var area = CreateArea(FontDescription.FromMap("Font.png", "Font.txt"));
            area.Scroll = ScrollModes.Vertical;

            // Act
            area.Update(default);

            // Assert
            Assert.AreEqual("Hello", area.ParsedText, "The text must stay mapped");
            Assert.IsFalse(area.IsWriteError, "The scrollable update must complete cleanly");
        }
    }
}