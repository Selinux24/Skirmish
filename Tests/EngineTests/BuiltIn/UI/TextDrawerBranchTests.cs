using Engine;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Mathematics;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the text drawer branches reached through the text area control
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class TextDrawerBranchTests
    {
        static Game game;
        static Scene scene;
        static Mock<IInput> input;
        static Mock<IGameTime> game_time;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("TextDrawer branch testing game");
            scene = new Scene(game);

            input = new Mock<IInput>();
            input.Setup(i => i.MouseButtonsState).Returns(MouseButtons.None);
            input.Setup(i => i.MousePosition).Returns(new Point(0, 0));

            typeof(Game).GetProperty(nameof(Game.Input))!.SetValue(game, input.Object);

            game_time = new Mock<IGameTime>();
            game_time.Setup(t => t.ElapsedSeconds).Returns(0f);

            typeof(Game).GetProperty(nameof(Game.GameTime))!.SetValue(game, game_time.Object);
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
        /// The drawer string representation must expose the parsed text
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldReturnParsedText()
        {
            // Arrange
            var area = CreateArea(FontDescription.FromFamily("Arial", 10), "World");
            area.Update(default);

            var field = typeof(UITextArea).GetField("textDrawer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var drawer = (IDrawable)field.GetValue(area);

            // Act
            string text = drawer.ToString();

            // Assert
            Assert.AreEqual(area.ParsedText, text, "The string representation must expose the parsed text");
        }

        /// <summary>
        /// A ready drawer must attempt the buffer write and report the headless failure
        /// </summary>
        [TestMethod()]
        public void Draw_ReadyBuffers_ShouldAttemptWrite()
        {
            // Arrange
            var area = CreateArea(FontDescription.FromMap("Font.png", "Font.txt"), "Hi");
            area.Update(default);

            var field = typeof(UITextArea).GetField("textDrawer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var drawer = (IDrawable)field.GetValue(area);

            drawer.Visible = true;
            ForceTextBuffersReady(drawer);
            drawer.GetType().GetProperty("BlendMode")!.GetSetMethod(true)!.Invoke(drawer, [BlendModes.Alpha]);

            var context = new DrawContext
            {
                DrawerMode = DrawerModes.TransparentOnly,
                PassContext = new PassContext { DeviceContext = new Mock<IEngineDeviceContext>().Object },
            };

            // Act
            bool drawn = drawer.Draw(context);

            // Assert
            Assert.IsFalse(drawn, "The headless buffer write cannot succeed");
            Assert.IsTrue(((IBufferWriteError)drawer).IsWriteError, "The failed buffer write must be observable");
        }

        /// <summary>
        /// Forcing the internals with a shadow color must map the shadow sentence
        /// </summary>
        [TestMethod()]
        public void Update_Internals_Shadow_ShouldMapShadow()
        {
            // Arrange
            var area = CreateArea(FontDescription.FromMap("Font.png", "Font.txt"), "Hi");
            area.Update(default);

            var field = typeof(UITextArea).GetField("textDrawer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var drawer = (IDrawable)field.GetValue(area);

            drawer.GetType().GetProperty("ShadowColor")!.SetValue(drawer, new Color4(0f, 0f, 0f, 0.5f));
            drawer.GetType().GetMethod("UpdateInternals")!.Invoke(drawer, null);

            // Act
            ((IUpdatable)drawer).Update(new UpdateContext { GameTime = game_time.Object });

            // Assert
            Assert.AreEqual(new Color4(0f, 0f, 0f, 0.5f), drawer.GetType().GetProperty("ShadowColor")!.GetValue(drawer), "The shadow color must stay applied");
            Assert.IsFalse(((IBufferWriteError)drawer).IsWriteError, "The shadow mapping must complete cleanly");
        }

        /// <summary>
        /// An inactive drawer must skip the update without touching the parsed text
        /// </summary>
        [TestMethod()]
        public void Update_Inactive_ShouldSkip()
        {
            // Arrange
            var area = CreateArea(FontDescription.FromMap("Font.png", "Font.txt"));
            area.Update(default);

            var drawer = GetDrawer(area);
            drawer.GetType().GetProperty("Active")!.SetValue(drawer, false);

            // Act
            ((IUpdatable)drawer).Update(new UpdateContext { GameTime = game_time.Object });

            // Assert
            Assert.AreEqual("Hello", drawer.GetType().GetProperty("ParsedText")!.GetValue(drawer), "The parsed text must stay untouched");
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
            Assert.IsTrue(((IBufferWriteError)GetDrawer(area)).IsWriteError, "The incomplete mapping must be observable");
        }

        /// <summary>
        /// A scrollable parent must clip and offset the text on update
        /// </summary>
        [TestMethod()]
        public void Update_Scrollable_ShouldClipAndOffset()
        {
            // Arrange
            var area = CreateArea(FontDescription.FromMap("Font.png", "Font.txt"));
            area.Scroll = ScrollModes.Vertical;

            // Act
            area.Update(default);
            var clipping = GetDrawer(area).GetType().GetProperty("ClippingRectangle")!.GetValue(GetDrawer(area));

            // Assert
            Assert.IsNotNull(clipping, "The scroll must clip the text to the render area");
            Assert.AreEqual("Hello", area.ParsedText, "The text must stay mapped");
        }

        /// <summary>
        /// Measuring text without a font map must return zero
        /// </summary>
        [TestMethod()]
        public void MeasureText_NoFontMap_ShouldReturnZero()
        {
            // Arrange
            var area = CreateArea(new FontDescription { FontFamily = "" }, "Hello");
            area.Update(default);
            var drawer = GetDrawer(area);

            // Act
            var size = (Engine.Mathematics.Vector2)drawer.GetType().GetMethod("MeasureText")!.Invoke(
                drawer, ["Hello", TextHorizontalAlign.Left, TextVerticalAlign.Top]);

            // Assert
            Assert.AreEqual(Engine.Mathematics.Vector2.Zero, size, "Without a font map the measurement must be zero");
        }

        /// <summary>
        /// Gets the private text drawer of a text area
        /// </summary>
        static IDrawable GetDrawer(UITextArea area)
        {
            var field = typeof(UITextArea).GetField("textDrawer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            return (IDrawable)field.GetValue(area);
        }

        /// <summary>
        /// Forces the text drawer buffers to report ready through reflection
        /// </summary>
        static void ForceTextBuffersReady(object drawer)
        {
            foreach (string fieldName in new[] { "vertexBuffer", "indexBuffer" })
            {
                var field = drawer.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var descriptor = field.GetValue(drawer);
                Assert.IsNotNull(descriptor, $"The {fieldName} must exist");
                descriptor.GetType().GetProperty(nameof(BufferDescriptor.BufferDescriptionIndex))!.SetValue(descriptor, 0);
                descriptor.GetType().GetProperty(nameof(BufferDescriptor.Count))!.SetValue(descriptor, 6u);
            }
        }
    }
}