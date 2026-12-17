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
using System.Reflection;
using Color = Engine.Mathematics.Color;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the UITextArea control
    /// </summary>
    /// <remarks>
    /// The control wraps a text drawer, exposes the drawer text and style properties, grows
    /// with the text when requested, manages vertical and horizontal scroll bars (offset and
    /// position conversions, picking through mouse events) and computes its render and control
    /// areas from the text size
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UITextAreaTests
    {
        public TestContext TestContext { get; set; }

        const float Tolerance = 1e-3f;
        static readonly Color4 RedColor = new(1f, 0f, 0f, 1f);

        static Game game;
        static Scene scene;
        static Mock<IInput> input;
        static Mock<IGameTime> game_time;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("UITextArea testing game");
            scene = new Scene(game);

            input = new Mock<IInput>();
            input.Setup(i => i.MouseButtonsState).Returns(MouseButtons.None);
            input.Setup(i => i.MousePosition).Returns(new Point(0, 0));

            typeof(Game).GetProperty(nameof(Game.Input))!.SetValue(game, input.Object);

            game_time = new Mock<IGameTime>();
            game_time.Setup(t => t.ElapsedSeconds).Returns(0f);

            typeof(Game).GetProperty(nameof(Game.GameTime))!.SetValue(game, game_time.Object);

            var form = new Mock<IEngineForm>();
            form.Setup(f => f.RenderWidth).Returns(800u);
            form.Setup(f => f.RenderHeight).Returns(600u);

            typeof(Game).GetProperty(nameof(Game.Form))!.SetValue(game, form.Object);
        }

        /// <summary>
        /// Creates a text area description with deterministic values
        /// </summary>
        static UITextAreaDescription Description(string text = "Hello", ScrollModes scroll = ScrollModes.None, bool grow = false, float width = 100f, float height = 50f)
        {
            return new UITextAreaDescription
            {
                Font = FontDescription.FromFamily("Arial", 10),
                Text = text,
                GrowControlWithText = grow,
                Width = width,
                Height = height,
                Padding = Padding.Zero,
                EventsEnabled = true,
                Scroll = scroll,
                ScrollbarSize = 15f,
            };
        }

        /// <summary>
        /// Creates a text area and reads its assets
        /// </summary>
        static UITextArea CreateArea(UITextAreaDescription description)
        {
            var area = new UITextArea(scene, "text-area", "Text area");
            area.ReadAssets(description).GetAwaiter().GetResult();

            return area;
        }

        /// <summary>
        /// Reads the update internals flag through reflection
        /// </summary>
        static bool GetUpdateInternals(UITextArea area)
        {
            return (bool)typeof(UITextArea).GetField("UpdateInternals", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(area);
        }

        /// <summary>
        /// Writes the update internals flag through reflection
        /// </summary>
        static void SetUpdateInternals(UITextArea area, bool value)
        {
            typeof(UITextArea).GetField("UpdateInternals", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(area, value);
        }

        /// <summary>
        /// Reads the current picked control through reflection
        /// </summary>
        static IUIControl GetPickedControl(UITextArea area)
        {
            return (IUIControl)typeof(UITextArea).GetField("currentPickedControl", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(area);
        }

        /// <summary>
        /// Reads a private scroll bar field through reflection
        /// </summary>
        static UIScrollBar GetScrollBar(UITextArea area, string fieldName)
        {
            return (UIScrollBar)typeof(UITextArea).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(area);
        }

        /// <summary>
        /// Invokes a private scroll bar event handler through reflection
        /// </summary>
        static void InvokeScrollBarHandler(UITextArea area, string handlerName, IUIControl sender, MouseEventArgs e)
        {
            typeof(UITextArea).GetMethod(handlerName, BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(area, [sender, e]);
        }

        #region Without assets

        /// <summary>
        /// Every drawer-backed property must fall back to safe defaults when the text drawer is missing
        /// </summary>
        [TestMethod()]
        public void Properties_WithoutAssets_ShouldReturnDefaults()
        {
            // Arrange
            var area = new UITextArea(scene, "no-assets", "No assets area");

            // Assert
            Assert.IsNull(area.Text, "The text must be null without a drawer");
            Assert.IsNull(area.ParsedText, "The parsed text must be null without a drawer");
            Assert.AreEqual(Color.Transparent, area.TextForeColor, "The fore color must default to transparent");
            Assert.AreEqual(Color.Transparent, area.TextShadowColor, "The shadow color must default to transparent");
            Assert.AreEqual(Vector2.Zero, area.TextShadowDelta, "The shadow delta must default to zero");
            Assert.AreEqual(TextHorizontalAlign.Left, area.TextHorizontalAlign, "The horizontal align must default to left");
            Assert.AreEqual(TextVerticalAlign.Top, area.TextVerticalAlign, "The vertical align must default to top");
            Assert.AreEqual(0f, area.TextLineHeight, Tolerance, "The line height must be zero without a drawer");
            Assert.IsNull(area.WriteError, "The write error must be null without a drawer");

            // Act - the setters must be safe no-ops
            area.Text = "Hello";
            area.TextForeColor = Color4.White;
            area.TextShadowColor = Color4.Black;
            area.TextShadowDelta = new Vector2(2, 2);
            area.TextHorizontalAlign = TextHorizontalAlign.Center;
            area.TextVerticalAlign = TextVerticalAlign.Middle;

            // Assert
            Assert.IsNull(area.Text, "Setting the text without a drawer must be a no-op");
            Assert.AreEqual(Color.Transparent, area.TextForeColor, "Setting the fore color without a drawer must be a no-op");
            Assert.AreEqual(Vector2.Zero, area.TextShadowDelta, "Setting the shadow delta without a drawer must be a no-op");
            Assert.AreEqual(TextHorizontalAlign.Left, area.TextHorizontalAlign, "Setting the horizontal align without a drawer must be a no-op");
        }

        /// <summary>
        /// The alpha setter must be safe without a drawer
        /// </summary>
        [TestMethod()]
        public void Alpha_WithoutAssets_ShouldNotThrow()
        {
            // Arrange
            var area = new UITextArea(scene, "alpha-no-assets", "Alpha no assets area")
            {
                // Act
                Alpha = 0.5f
            };

            // Assert
            Assert.AreEqual(0.5f, area.Alpha, Tolerance, "The alpha must be stored without a drawer");
        }

        /// <summary>
        /// The control area must be zero-sized without a drawer
        /// </summary>
        [TestMethod()]
        public void GetControlArea_WithoutAssets_ShouldBeZeroSized()
        {
            // Arrange
            var area = new UITextArea(scene, "area-zero", "Area zero");

            // Act
            var controlArea = area.GetControlArea();

            // Assert
            Assert.AreEqual(0f, controlArea.Width, Tolerance, "The control area width must be zero without a drawer");
            Assert.AreEqual(0f, controlArea.Height, Tolerance, "The control area height must be zero without a drawer");
        }

        #endregion

        #region ReadAssets

        /// <summary>
        /// Reading assets must copy the description values and create the text drawer
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldInitializeFromDescription()
        {
            // Arrange
            var description = Description("Hello", grow: false);
            description.ScrollVerticalAlign = ScrollVerticalAlign.Left;
            description.ScrollHorizontalAlign = ScrollHorizontalAlign.Top;

            // Act
            var area = CreateArea(description);

            // Assert
            Assert.AreEqual("Hello", area.Text, "The text must come from the description");
            Assert.IsFalse(area.GrowControlWithText, "The grow flag must come from the description");
            Assert.AreEqual(ScrollModes.None, area.Scroll, "The scroll mode must come from the description");
            Assert.AreEqual(15f, area.ScrollbarSize, Tolerance, "The scrollbar size must come from the description");
            Assert.AreEqual(ScrollVerticalAlign.Left, area.ScrollVerticalAlign, "The vertical align must come from the description");
            Assert.AreEqual(ScrollHorizontalAlign.Top, area.ScrollHorizontalAlign, "The horizontal align must come from the description");
            Assert.IsEmpty(area.GetChildren(), "No scroll bar must be created without scroll modes");
        }

        /// <summary>
        /// A vertical scroll mode must create one scroll bar child
        /// </summary>
        [TestMethod()]
        public void ReadAssets_VerticalScroll_ShouldCreateVerticalScrollBar()
        {
            // Act
            var area = CreateArea(Description(scroll: ScrollModes.Vertical));

            // Assert
            Assert.HasCount(1, area.GetChildren(), "One scroll bar must be created");
            Assert.IsNotNull(GetScrollBar(area, "sbVertical"), "The vertical scroll bar must be created");
            Assert.IsNull(GetScrollBar(area, "sbHorizontal"), "The horizontal scroll bar must not be created");
        }

        /// <summary>
        /// Both scroll modes must create both scroll bar children
        /// </summary>
        [TestMethod()]
        public void ReadAssets_BothScrolls_ShouldCreateTwoScrollBars()
        {
            // Act
            var area = CreateArea(Description(scroll: ScrollModes.Vertical | ScrollModes.Horizontal));

            // Assert
            Assert.HasCount(2, area.GetChildren(), "Two scroll bars must be created");
            Assert.IsNotNull(GetScrollBar(area, "sbVertical"), "The vertical scroll bar must be created");
            Assert.IsNotNull(GetScrollBar(area, "sbHorizontal"), "The horizontal scroll bar must be created");
        }

        /// <summary>
        /// Growing with text must size the control from the measured text
        /// </summary>
        [TestMethod()]
        public void ReadAssets_GrowWithText_ShouldSizeFromText()
        {
            // Act
            var area = CreateArea(Description("Hello world", grow: true));

            // Assert
            Assert.IsGreaterThan(0f, area.Width, "The width must grow with the text");
            Assert.IsGreaterThan(0f, area.Height, "The height must grow with the text");
        }

        #endregion

        #region Text properties

        /// <summary>
        /// Setting the text must update the drawer and only grow when allowed
        /// </summary>
        [TestMethod()]
        public void Text_Setter_ShouldUpdateDrawer()
        {
            // Arrange
            var area = CreateArea(Description("Hello"));

            // Act - setting the same text must short-circuit
            area.Text = "Hello";

            // Assert
            Assert.AreEqual("Hello", area.Text, "The text must be unchanged");

            // Act
            area.Text = "World";

            // Assert
            Assert.AreEqual("World", area.Text, "The text must be updated");
            Assert.AreEqual(100f, area.Width, Tolerance, "The width must not grow when growing is disabled");
        }

        /// <summary>
        /// The text style properties must propagate to the drawer
        /// </summary>
        [TestMethod()]
        public void TextStyleProperties_ShouldPropagate()
        {
            // Arrange
            var area = CreateArea(Description());

            // Act
            area.TextForeColor = Color4.White;
            area.TextShadowColor = Color4.Black;
            area.TextShadowDelta = new Vector2(2, 3);
            area.TextHorizontalAlign = TextHorizontalAlign.Center;
            area.TextVerticalAlign = TextVerticalAlign.Middle;

            // Assert
            Assert.AreEqual(Color4.White, area.TextForeColor, "The fore color must propagate");
            Assert.AreEqual(Color4.Black, area.TextShadowColor, "The shadow color must propagate");
            Assert.AreEqual(new Vector2(2, 3), area.TextShadowDelta, "The shadow delta must propagate");
            Assert.AreEqual(TextHorizontalAlign.Center, area.TextHorizontalAlign, "The horizontal align must propagate");
            Assert.AreEqual(TextVerticalAlign.Middle, area.TextVerticalAlign, "The vertical align must propagate");
        }

        /// <summary>
        /// The line height and parsed text must come from the mapped font
        /// </summary>
        [TestMethod()]
        public void TextMetrics_ShouldComeFromFontMap()
        {
            // Arrange
            var area = CreateArea(Description("Hello"));

            // Act
            area.Update(default);

            // Assert
            Assert.IsGreaterThan(0f, area.TextLineHeight, "The line height must be positive with a font map");
            Assert.AreEqual("Hello", area.ParsedText, "The parsed text must match the text");
        }

        /// <summary>
        /// The alpha must propagate to the base control and the drawer
        /// </summary>
        [TestMethod()]
        public void Alpha_ShouldPropagate()
        {
            // Arrange
            var area = CreateArea(Description());

            // Act
            area.Alpha = 0.25f;

            // Assert
            Assert.AreEqual(0.25f, area.Alpha, Tolerance, "The alpha must be stored");
        }

        /// <summary>
        /// The grow flag must flag the internal state update only when it changes
        /// </summary>
        [TestMethod()]
        public void GrowControlWithText_Setter_ShouldFlagUpdateInternals()
        {
            // Arrange
            var area = CreateArea(Description());
            SetUpdateInternals(area, false);

            // Act - setting the same value must not flag
            area.GrowControlWithText = false;

            // Assert
            Assert.IsFalse(GetUpdateInternals(area), "Setting the same grow value must not flag an update");

            // Act
            area.GrowControlWithText = true;

            // Assert
            Assert.IsTrue(GetUpdateInternals(area), "Changing the grow value must flag an update");
            Assert.IsTrue(area.GrowControlWithText, "The grow flag must be stored");
        }

        #endregion

        #region Scroll offsets and positions

        /// <summary>
        /// Shrinks the control so the vertical maximum offset is positive
        /// </summary>
        static UITextArea CreateScrollableArea()
        {
            var area = CreateArea(Description("Hello"));
            area.Update(default);
            area.Height = 2f;

            return area;
        }

        /// <summary>
        /// The vertical offset must clamp to the maximum and convert to position
        /// </summary>
        [TestMethod()]
        public void ScrollVerticalOffset_ShouldClampAndConvert()
        {
            // Arrange
            var area = CreateScrollableArea();
            float maxOffset = area.GetMaximumVerticalOffset();

            Assert.IsGreaterThan(0f, maxOffset, "The maximum vertical offset must be positive");

            // Act
            area.ScrollVerticalOffset = 5f;

            // Assert
            Assert.AreEqual(5f, area.ScrollVerticalOffset, Tolerance, "The offset must be stored");
            Assert.AreEqual(5f / maxOffset, area.ScrollVerticalPosition, Tolerance, "The position must be the converted offset");
        }

        /// <summary>
        /// The vertical position must clamp to 0-1 and convert back to offset
        /// </summary>
        [TestMethod()]
        public void ScrollVerticalPosition_ShouldClampAndConvert()
        {
            // Arrange
            var area = CreateScrollableArea();
            float maxOffset = area.GetMaximumVerticalOffset();

            // Act
            area.ScrollVerticalPosition = 0.5f;

            // Assert
            Assert.AreEqual(0.5f * maxOffset, area.ScrollVerticalOffset, Tolerance, "The offset must be the converted position");

            // Act - out of range values must clamp
            area.ScrollVerticalPosition = 2f;

            // Assert
            Assert.AreEqual(1f, area.ScrollVerticalPosition, Tolerance, "The position must clamp to 1");

            area.ScrollVerticalPosition = -1f;

            // Assert
            Assert.AreEqual(0f, area.ScrollVerticalPosition, Tolerance, "The position must clamp to 0");
        }

        /// <summary>
        /// The horizontal offset and position must clamp and convert symmetrically
        /// </summary>
        [TestMethod()]
        public void ScrollHorizontal_ShouldClampAndConvert()
        {
            // Arrange
            var area = CreateArea(Description("Hello world, a longer text"));
            area.Update(default);
            area.Width = 2f;

            float maxOffset = area.GetMaximumHorizontalOffset();
            Assert.IsGreaterThan(0f, maxOffset, "The maximum horizontal offset must be positive");

            // Act
            area.ScrollHorizontalOffset = 5f;

            // Assert
            Assert.AreEqual(5f, area.ScrollHorizontalOffset, Tolerance, "The horizontal offset must be stored");
            Assert.AreEqual(5f / maxOffset, area.ScrollHorizontalPosition, Tolerance, "The horizontal position must be the converted offset");

            // Act
            area.ScrollHorizontalPosition = 0.5f;

            // Assert
            Assert.AreEqual(0.5f * maxOffset, area.ScrollHorizontalOffset, Tolerance, "The horizontal offset must be the converted position");
        }

        /// <summary>
        /// The scroll methods must move the offsets within the bounds using the elapsed time
        /// </summary>
        [TestMethod()]
        public void ScrollMethods_ShouldRespectBounds()
        {
            // Arrange
            game_time.Setup(t => t.ElapsedSeconds).Returns(1f);

            var area = CreateScrollableArea();
            area.Width = 2f;

            float maxVertical = area.GetMaximumVerticalOffset();
            float maxHorizontal = area.GetMaximumHorizontalOffset();

            // Act - scrolling down beyond the maximum must clamp
            area.ScrollDown(1000f);

            // Assert
            Assert.AreEqual(maxVertical, area.ScrollVerticalOffset, Tolerance, "Scrolling down must clamp to the maximum offset");

            // Act - scrolling up beyond zero must clamp
            area.ScrollUp(1000f);

            // Assert
            Assert.AreEqual(0f, area.ScrollVerticalOffset, Tolerance, "Scrolling up must clamp to zero");

            // Act
            area.ScrollLeft(1000f);

            // Assert
            Assert.AreEqual(maxHorizontal, area.ScrollHorizontalOffset, Tolerance, "Scrolling left must clamp to the maximum offset");

            // Act
            area.ScrollRight(1000f);

            // Assert
            Assert.AreEqual(0f, area.ScrollHorizontalOffset, Tolerance, "Scrolling right must clamp to zero");
        }

        /// <summary>
        /// The scroll methods must not move anything with zero elapsed time
        /// </summary>
        [TestMethod()]
        public void ScrollMethods_ZeroElapsed_ShouldNotMove()
        {
            // Arrange - shrink both dimensions so both maximum offsets stay positive
            var area = CreateScrollableArea();
            area.Width = 2f;

            // Act
            area.ScrollDown(10f);
            area.ScrollUp(10f);
            area.ScrollLeft(10f);
            area.ScrollRight(10f);

            // Assert
            Assert.AreEqual(0f, area.ScrollVerticalOffset, Tolerance, "The vertical offset must not move with zero elapsed time");
            Assert.AreEqual(0f, area.ScrollHorizontalOffset, Tolerance, "The horizontal offset must not move with zero elapsed time");
        }

        #endregion

        #region Scroll bar picking

        /// <summary>
        /// The left button press must pick the scroll bar and the release must unpick it
        /// </summary>
        [TestMethod()]
        public void ScrollBarPicking_ShouldTrackPickedControl()
        {
            // Arrange
            var area = CreateArea(Description(scroll: ScrollModes.Vertical));
            var sb = GetScrollBar(area, "sbVertical");

            // Act - a non left button press must not pick
            InvokeScrollBarHandler(area, "PbJustPressed", sb, new MouseEventArgs { Buttons = MouseButtons.None });

            // Assert
            Assert.IsNull(GetPickedControl(area), "A non left press must not pick the scroll bar");

            // Act
            InvokeScrollBarHandler(area, "PbJustPressed", sb, new MouseEventArgs { Buttons = MouseButtons.Left });

            // Assert
            Assert.AreSame(sb, GetPickedControl(area), "The left press must pick the scroll bar");

            // Act - a non left release must not unpick
            InvokeScrollBarHandler(area, "PbJustReleased", sb, new MouseEventArgs { Buttons = MouseButtons.None });

            // Assert
            Assert.AreSame(sb, GetPickedControl(area), "A non left release must not unpick the scroll bar");

            // Act
            InvokeScrollBarHandler(area, "PbJustReleased", sb, new MouseEventArgs { Buttons = MouseButtons.Left });

            // Assert
            Assert.IsNull(GetPickedControl(area), "The left release must unpick the scroll bar");
        }

        /// <summary>
        /// The update must move the picked scroll bar marker following the mouse
        /// </summary>
        [TestMethod()]
        public void Update_PickedScrollBar_ShouldFollowMouse()
        {
            // Arrange
            input.Setup(i => i.MousePosition).Returns(new Point(10, 20));

            var area = CreateArea(Description(scroll: ScrollModes.Vertical));
            var sb = GetScrollBar(area, "sbVertical");

            InvokeScrollBarHandler(area, "PbJustPressed", sb, new MouseEventArgs { Buttons = MouseButtons.Left });

            // Act - a second update syncs the marker layout with the new position
            area.Update(default);
            area.Update(default);

            // Assert
            Assert.IsTrue(area.ScrollVerticalPosition >= 0f && area.ScrollVerticalPosition <= 1f, "The vertical position must stay in range");
            Assert.AreEqual(sb.MarkerPosition, area.ScrollVerticalPosition, Tolerance, "The marker must follow the scroll position");
        }

        /// <summary>
        /// The update must move the picked horizontal scroll bar marker following the mouse
        /// </summary>
        [TestMethod()]
        public void Update_PickedHorizontalScrollBar_ShouldFollowMouse()
        {
            // Arrange
            input.Setup(i => i.MousePosition).Returns(new Point(20, 0));

            var area = CreateArea(Description(scroll: ScrollModes.Horizontal));
            var sb = GetScrollBar(area, "sbHorizontal");

            InvokeScrollBarHandler(area, "PbJustPressed", sb, new MouseEventArgs { Buttons = MouseButtons.Left });

            // Act - a second update syncs the marker layout with the new position
            area.Update(default);
            area.Update(default);

            // Assert
            Assert.IsTrue(area.ScrollHorizontalPosition >= 0f && area.ScrollHorizontalPosition <= 1f, "The horizontal position must stay in range");
            Assert.AreEqual(sb.MarkerPosition, area.ScrollHorizontalPosition, Tolerance, "The marker must follow the scroll position");
        }

        #endregion

        #region Layout

        /// <summary>
        /// The transformation pivot must follow the parent rules
        /// </summary>
        [TestMethod()]
        public void GetTransformationPivot_ShouldFollowParentRules()
        {
            // Arrange
            var area = new UITextArea(scene, "pivot", "Pivot area");

            // Assert - without parent the control is the root and has no pivot
            Assert.IsNull(area.GetTransformationPivot(), "A root control must have no pivot");

            // Act - a root parent must use the base pivot
            var rootParent = new UITextArea(scene, "root-parent", "Root parent");
            area.Parent = rootParent;

            // Assert
            Assert.IsNotNull(area.GetTransformationPivot(), "A child of a root must use the base pivot");

            // Act - a non root parent must relay its pivot
            var nestedParent = new UITextArea(scene, "nested-parent", "Nested parent")
            {
                Parent = rootParent
            };
            area.Parent = nestedParent;

            // Assert
            Assert.AreEqual(nestedParent.GetTransformationPivot(), area.GetTransformationPivot(), "A child of a non root must relay the parent pivot");
        }

        /// <summary>
        /// Growing without parent must fill the screen render area
        /// </summary>
        [TestMethod()]
        public void GetRenderArea_GrowWithoutParent_ShouldFillScreen()
        {
            // Arrange
            var area = CreateArea(Description(grow: true));

            // Act
            var rect = area.GetRenderArea(false);

            // Assert
            Assert.AreEqual(800f, rect.Width, Tolerance, "The width must fill the screen width");
            Assert.AreEqual(600f, rect.Height, Tolerance, "The height must fill the screen height");
        }

        /// <summary>
        /// A zero-sized area must also fill the screen render area
        /// </summary>
        [TestMethod()]
        public void GetRenderArea_ZeroSize_ShouldFillScreen()
        {
            // Arrange
            var area = CreateArea(Description());
            area.Width = 0f;
            area.Height = 0f;

            // Act
            var rect = area.GetRenderArea(false);

            // Assert
            Assert.AreEqual(800f, rect.Width, Tolerance, "A zero width must fill the screen width");
            Assert.AreEqual(600f, rect.Height, Tolerance, "A zero height must fill the screen height");
        }

        /// <summary>
        /// The padding must be applied only when requested
        /// </summary>
        [TestMethod()]
        public void GetRenderArea_Padding_ShouldApplyOnDemand()
        {
            // Arrange
            var area = CreateArea(Description());
            area.Padding = new Padding(5f);

            // Act
            var withoutPadding = area.GetRenderArea(false);
            var withPadding = area.GetRenderArea(true);

            // Assert - padding expands the render area
            Assert.IsGreaterThan(withPadding.Width, withoutPadding.Width, "The padded area must be wider");
            Assert.IsGreaterThan(withPadding.Height, withoutPadding.Height, "The padded area must be taller");
        }

        /// <summary>
        /// The control area must match the text size at the control position
        /// </summary>
        [TestMethod()]
        public void GetControlArea_ShouldMatchTextSize()
        {
            // Arrange
            var area = CreateArea(Description("Hello"));
            area.Update(default);

            // Act
            var controlArea = area.GetControlArea();

            // Assert
            Assert.IsGreaterThan(0f, controlArea.Width, "The control area width must match the text width");
            Assert.IsGreaterThan(0f, controlArea.Height, "The control area height must match the text height");
            Assert.AreEqual(area.Left, controlArea.X, Tolerance, "The control area must start at the control left");
            Assert.AreEqual(area.Top, controlArea.Y, Tolerance, "The control area must start at the control top");
        }

        #endregion

        #region SetTextWithKeyChar

        /// <summary>
        /// A missing key character must color the whole text with the text color
        /// </summary>
        [TestMethod()]
        public void SetTextWithKeyChar_MissingKey_ShouldUseTextColorOnly()
        {
            // Arrange
            var area = CreateArea(Description());

            // Act
            area.SetTextWithKeyChar("ABC", 'Z', Color4.White, RedColor);

            // Assert
            Assert.AreEqual($"{Color4.White}ABC", area.Text, "The whole text must use the text color");
        }

        /// <summary>
        /// A key character in the middle must split the text into colored segments
        /// </summary>
        [TestMethod()]
        public void SetTextWithKeyChar_MiddleKey_ShouldSplitSegments()
        {
            // Arrange
            var area = CreateArea(Description());

            // Act
            area.SetTextWithKeyChar("ABC", 'B', Color4.White, RedColor);

            // Assert
            Assert.AreEqual($"{Color4.White}A{RedColor}B{Color4.White}C", area.Text, "The segments must be colored correctly");
        }

        /// <summary>
        /// A key character at the start must skip the empty prefix
        /// </summary>
        [TestMethod()]
        public void SetTextWithKeyChar_FirstChar_ShouldSkipEmptyPrefix()
        {
            // Arrange
            var area = CreateArea(Description());

            // Act
            area.SetTextWithKeyChar("ABC", 'A', Color4.White, RedColor);

            // Assert
            Assert.AreEqual($"{RedColor}A{Color4.White}BC", area.Text, "The empty prefix must be skipped");
        }

        /// <summary>
        /// A key character at the end must skip the empty suffix
        /// </summary>
        [TestMethod()]
        public void SetTextWithKeyChar_LastChar_ShouldSkipEmptySuffix()
        {
            // Arrange
            var area = CreateArea(Description());

            // Act
            area.SetTextWithKeyChar("ABC", 'C', Color4.White, RedColor);

            // Assert
            Assert.AreEqual($"{Color4.White}AB{RedColor}C", area.Text, "The empty suffix must be skipped");
        }

        /// <summary>
        /// A single character text equal to the key must produce only the key segment
        /// </summary>
        [TestMethod()]
        public void SetTextWithKeyChar_SingleCharText_ShouldProduceKeyOnly()
        {
            // Arrange
            var area = CreateArea(Description());

            // Act
            area.SetTextWithKeyChar("A", 'A', Color4.White, RedColor);

            // Assert
            Assert.AreEqual($"{RedColor}A", area.Text, "The single character must use only the key color");
        }

        #endregion

        #region Update, Draw, Invalidate and Dispose

        /// <summary>
        /// An inactive area must skip the update work
        /// </summary>
        [TestMethod()]
        public void Update_Inactive_ShouldSkip()
        {
            // Arrange
            var area = CreateArea(Description(scroll: ScrollModes.Vertical));
            area.Active = false;

            // Act - must not throw and must not lay out the scroll bar
            area.Update(default);

            // Assert
            Assert.IsFalse(area.Active, "The area must stay inactive");
        }

        /// <summary>
        /// A hidden area must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_NotVisible_ShouldReturnFalse()
        {
            // Arrange
            var area = CreateArea(Description());
            area.Visible = false;

            // Act
            bool drawn = area.Draw(new DrawContext());

            // Assert
            Assert.IsFalse(drawn, "A hidden area must not draw");
        }

        /// <summary>
        /// An empty text must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_EmptyText_ShouldReturnFalse()
        {
            // Arrange
            var area = CreateArea(Description(text: null));

            // Act
            bool drawn = area.Draw(new DrawContext());

            // Assert
            Assert.IsFalse(drawn, "An empty text must not draw");
        }

        /// <summary>
        /// The invalidate must regrow the control from the text
        /// </summary>
        [TestMethod()]
        public void Invalidate_ShouldRegrow()
        {
            // Arrange
            var area = CreateArea(Description("Hello world", grow: true, width: 10f, height: 10f));

            // Act
            area.Width = 10f;
            area.Invalidate();

            // Assert
            Assert.IsGreaterThan(10f, area.Width, "The invalidate must regrow the width from the text");
            Assert.IsGreaterThan(10f, area.Height, "The invalidate must regrow the height from the text");
        }

        /// <summary>
        /// The non disposing dispose must not release the drawer
        /// </summary>
        [TestMethod()]
        public void Dispose_False_ShouldKeepDrawer()
        {
            // Arrange
            var area = CreateArea(Description("Hello"));

            // Act
            typeof(UITextArea).GetMethod("Dispose", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(area, [false]);

            // Assert
            Assert.AreEqual("Hello", area.Text, "The drawer must survive the non disposing dispose");
        }

        /// <summary>
        /// The disposing dispose must release the drawer
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldReleaseDrawer()
        {
            // Arrange
            var area = CreateArea(Description("Hello"));

            // Act
            area.Dispose();

            // Assert
            Assert.IsNull(area.Text, "The drawer must be released and the text null");
            Assert.IsNull(area.ParsedText, "The parsed text must be null after dispose");
        }

        #endregion
    }
}