using Engine;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Drawing;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the UITabPanel control
    /// </summary>
    /// <remarks>
    /// The panel creates one button and one panel per tab, lays them out over the control
    /// area, tracks the selected tab and relays the button mouse events as tab events
    /// </remarks>
    [TestClass()]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class UITabPanelTests
    {
        public TestContext TestContext { get; set; }

        const float Tolerance = 1e-3f;

        static Game game;
        static Scene scene;
        static Mock<IInput> input;
        static MouseButtons mouseButtons;
        static Point mousePosition;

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

            mouseButtons = MouseButtons.None;
            mousePosition = new Point(0, 0);

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            if (game == null)
            {
                input = new Mock<IInput>();
                input.Setup(i => i.MouseButtonsState).Returns(() => mouseButtons);
                input.Setup(i => i.MousePosition).Returns(() => mousePosition);

                EngineServiceFactory.Register<IInput, MockInputFactory>();

                game = new Game("UITabPanel testing game");
            }

            scene = new Scene(game);
        }

        /// <summary>
        /// Simulates a mouse press and release over the given control
        /// </summary>
        static void ClickControl(UIButton control, Point position, MouseButtons buttons)
        {
            mousePosition = position;

            mouseButtons = buttons;
            control.EvaluateEventsEnabledControl(out _);

            mouseButtons = MouseButtons.None;
            control.EvaluateEventsEnabledControl(out _);
        }

        /// <summary>
        /// Creates a tab panel and reads its assets
        /// </summary>
        static UITabPanel CreatePanel(UITabPanelDescription description)
        {
            var panel = new UITabPanel(scene, "tabs", "Tab panel");
            panel.ReadAssets(description).GetAwaiter().GetResult();

            return panel;
        }

        /// <summary>
        /// Creates a description with deterministic layout values
        /// </summary>
        static UITabPanelDescription ZeroLayoutDescription(int tabs)
        {
            return new UITabPanelDescription
            {
                Width = 200f,
                Height = 100f,
                Tabs = tabs,
                TabCaptions = ["Tab 1"],
                TabButtonsAreaSize = 30f,
                TabButtonsPadding = Padding.Zero,
                TabButtonsSpacing = Spacing.Zero,
                TabPanelsPadding = Padding.Zero,
                TabButtonPadding = Padding.Zero,
                TabPanelPadding = Padding.Zero,
                TabPanelSpacing = Spacing.Zero,
                Background = null,
            };
        }

        #region ReadAssets

        /// <summary>
        /// Reading assets must create one button and one panel per tab and select the first
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithTabs_ShouldCreateButtonsAndPanels()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));

            // Assert
            Assert.AreEqual(2, panel.TabCount, "The panel must create two tabs");
            Assert.HasCount(2, panel.GetTabButtons(), "Two tab buttons must exist");
            Assert.HasCount(2, panel.GetTabPanels(), "Two tab panels must exist");
            Assert.IsNull(panel.Background, "A null background description must not create a background");
            Assert.AreEqual("Tab 1", panel.GetTabButtons()[0].Caption.Text, "The first caption must come from the description");
            Assert.AreEqual("Button_1", panel.GetTabButtons()[1].Caption.Text, "Missing captions must fall back to a generated name");
        }

        /// <summary>
        /// A zero tab count must skip tab creation and layout
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ZeroTabs_ShouldSkipTabs()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(0));

            // Act
            panel.Update(default);

            // Assert
            Assert.AreEqual(0, panel.TabCount, "No tabs must be created");
            Assert.IsEmpty(panel.GetTabButtons(), "No tab buttons must exist");
        }

        /// <summary>
        /// A background description must create the background sprite
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithBackground_ShouldCreateSprite()
        {
            // Arrange
            var description = ZeroLayoutDescription(1);
            description.Background = SpriteDescription.Default();

            // Act
            var panel = CreatePanel(description);

            // Assert
            Assert.IsNotNull(panel.Background, "The background sprite must be created");
        }

        #endregion

        #region Properties

        /// <summary>
        /// Layout property setters must round trip and apply through the layout
        /// </summary>
        [TestMethod()]
        public void PropertySetters_ShouldRoundTripAndApplyLayout()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(1));

            // Act - set the layout values
            panel.TabButtonsAreaSize = 30f;
            panel.TabButtonsPadding = Padding.Zero;
            panel.TabButtonsSpacing = Spacing.Zero;
            panel.TabPanelsPadding = Padding.Zero;
            panel.SelectedColor = default;

            // Assert
            Assert.AreEqual(30f, panel.TabButtonsAreaSize, Tolerance);
            Assert.AreEqual(Padding.Zero, panel.TabButtonsPadding);
            Assert.AreEqual(Spacing.Zero, panel.TabButtonsSpacing);
            Assert.AreEqual(Padding.Zero, panel.TabPanelsPadding);

            // Act - change the values and run the layout
            panel.TabButtonsAreaSize = 50f;
            panel.TabButtonsPadding = new Padding(2f);
            panel.TabButtonsSpacing = new Spacing(3f);
            panel.TabPanelsPadding = new Padding(4f);
            panel.SelectedColor = Color4.White;
            panel.Update(default);

            // Assert
            Assert.AreEqual(46f, panel.GetTabButtons()[0].Height, Tolerance, "The area size minus the vertical button padding must apply through the layout");
            Assert.AreEqual(50f, panel.TabButtonsAreaSize, Tolerance);
            Assert.AreEqual(Color4.White, panel.SelectedColor);
        }

        /// <summary>
        /// The tab button padding must propagate to every button caption
        /// </summary>
        [TestMethod()]
        public void TabButtonPadding_ShouldPropagateToButtons()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));

            // Act
            panel.TabButtonPadding = new Padding(5f);

            // Assert
            Assert.AreEqual(new Padding(5f), panel.TabButtonPadding);
            Assert.AreEqual(new Padding(5f), panel.GetTabButtons()[0].Caption.Padding);
            Assert.AreEqual(new Padding(5f), panel.GetTabButtons()[1].Caption.Padding);
        }

        /// <summary>
        /// The tab panel padding and spacing must propagate to every panel
        /// </summary>
        [TestMethod()]
        public void TabPanelPaddingAndSpacing_ShouldPropagateToPanels()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));

            // Act
            panel.TabPanelPadding = new Padding(3f);
            panel.TabPanelSpacing = new Spacing(2f);

            // Assert
            Assert.AreEqual(new Padding(3f), panel.TabPanelPadding);
            Assert.AreEqual(new Spacing(2f), panel.TabPanelSpacing);
            Assert.AreEqual(new Padding(3f), panel.GetTabPanels()[0].Padding);
            Assert.AreEqual(new Padding(3f), panel.GetTabPanels()[1].Padding);
            Assert.AreEqual(new Spacing(2f), panel.GetTabPanels()[0].Spacing);
            Assert.AreEqual(new Spacing(2f), panel.GetTabPanels()[1].Spacing);
        }

        #endregion

        #region Layout

        /// <summary>
        /// The update must run the layout once and reset the flag
        /// </summary>
        [TestMethod()]
        public void Update_ShouldRunLayoutOnce()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));

            // Act
            panel.Update(default);

            // Assert
            Assert.AreEqual(30f, panel.GetTabButtons()[0].Height, Tolerance, "The layout must apply on the first update");

            // Act - changing the area size must relayout on the next update
            panel.TabButtonsAreaSize = 40f;
            panel.Update(default);

            // Assert
            Assert.AreEqual(40f, panel.GetTabButtons()[0].Height, Tolerance, "The new area size must apply");
        }

        /// <summary>
        /// The layout must position buttons across the width and panels below the button area
        /// </summary>
        [TestMethod()]
        public void UpdateLayout_ShouldPositionButtonsAndPanels()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));

            // Act
            panel.Update(default);

            var buttons = panel.GetTabButtons();
            var panels = panel.GetTabPanels();

            // Assert
            Assert.AreEqual(0f, buttons[0].Left, Tolerance, "The first button must start at the padding left");
            Assert.AreEqual(100f, buttons[0].Width, Tolerance, "Two tabs must split the width");
            Assert.AreEqual(30f, buttons[0].Height, Tolerance, "The button height must match the area size");
            Assert.AreEqual(100f, buttons[1].Left, Tolerance, "The second button must sit after the first");
            Assert.AreEqual(30f, panels[0].Top, Tolerance, "The panels area must start below the buttons");
            Assert.AreEqual(200f, panels[0].Width, Tolerance, "The panel must span the control width");
            Assert.AreEqual(70f, panels[0].Height, Tolerance, "The panel height must exclude the button area");
        }

        /// <summary>
        /// The layout must show only the selected panel and press only its button
        /// </summary>
        [TestMethod()]
        public void UpdateLayout_ShouldShowOnlySelectedTab()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));

            // Act
            panel.Update(default);

            var buttons = panel.GetTabButtons();
            var panels = panel.GetTabPanels();

            // Assert
            Assert.IsTrue(panels[0].Visible, "The selected panel must be visible");
            Assert.IsFalse(panels[1].Visible, "The unselected panel must be hidden");
            Assert.AreEqual(UIButtonState.Pressed, buttons[0].State, "The selected button must be pressed");
            Assert.AreEqual(UIButtonState.Released, buttons[1].State, "The unselected button must be released");
        }

        /// <summary>
        /// Resizing must keep the layout applied on the next update
        /// </summary>
        [TestMethod()]
        public void Resize_ShouldKeepLayoutApplied()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(1));

            // Act
            panel.Update(default);
            panel.Resize();
            panel.Update(default);

            // Assert
            Assert.AreEqual(30f, panel.GetTabButtons()[0].Height, Tolerance, "The layout must stay applied after resizing");
        }

        #endregion

        #region Selection

        /// <summary>
        /// Selecting a tab must show its panel and press its button after the relayout
        /// </summary>
        [TestMethod()]
        public void SetSelectedTab_ShouldShowSelectedTab()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));

            // Act
            panel.SetSelectedTab(1);
            panel.Update(default);

            var buttons = panel.GetTabButtons();
            var panels = panel.GetTabPanels();

            // Assert
            Assert.IsTrue(panels[1].Visible, "The selected panel must be visible");
            Assert.IsFalse(panels[0].Visible, "The previous panel must be hidden");
            Assert.AreEqual(UIButtonState.Pressed, buttons[1].State, "The selected button must be pressed");
            Assert.AreEqual(UIButtonState.Released, buttons[0].State, "The previous button must be released");
        }

        /// <summary>
        /// Toggling visibility must show or hide the selected panel
        /// </summary>
        [TestMethod()]
        public void Visible_ShouldToggleSelectedPanel()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));
            var panels = panel.GetTabPanels();

            // Act
            panel.Visible = true;

            // Assert
            Assert.IsTrue(panel.Visible, "The control must be visible");
            Assert.IsTrue(panels[0].Visible, "The selected panel must follow the control visibility");

            // Act
            panel.Visible = false;

            // Assert
            Assert.IsFalse(panel.Visible, "The control must be hidden");
            Assert.IsFalse(panels[0].Visible, "The selected panel must hide with the control");
        }

        /// <summary>
        /// An out of range selection must leave every panel hidden without throwing
        /// </summary>
        [TestMethod()]
        public void Visible_OutOfRangeSelection_ShouldKeepPanelsHidden()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));
            var panels = panel.GetTabPanels();
            panel.Update(default);

            // Act - an out of range selection skips the tab specific visibility logic
            panel.SetSelectedTab(5);
            panel.Visible = false;

            // Assert - the base setter cascades the hidden state to every child panel
            Assert.IsFalse(panel.Visible, "The control must be hidden");
            Assert.IsFalse(panels[0].Visible, "The base cascade must hide every panel");
            Assert.IsFalse(panels[1].Visible, "The base cascade must hide every panel");
        }

        #endregion

        #region Replacement

        /// <summary>
        /// Replacing a tab button must swap the button and flag a relayout
        /// </summary>
        [TestMethod()]
        public async Task SetTabButton_ShouldReplaceButton()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));
            var oldButton = panel.GetTabButtons()[0];

            // Act
            await panel.SetTabButton(0, UIButtonDescription.Default());

            // Assert
            Assert.AreNotSame(oldButton, panel.GetTabButtons()[0], "The button must be replaced");

            // Act - the relayout must apply to the replacement
            panel.Update(default);

            // Assert
            Assert.AreEqual(30f, panel.GetTabButtons()[0].Height, Tolerance, "The replacement must take over the tab layout");
        }

        /// <summary>
        /// Replacing a tab panel must swap the panel and flag a relayout
        /// </summary>
        [TestMethod()]
        public async Task SetTabPanel_ShouldReplacePanel()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));
            var oldPanel = panel.GetTabPanels()[0];

            // Act
            await panel.SetTabPanel(0, UIPanelDescription.Default());

            // Assert
            Assert.AreNotSame(oldPanel, panel.GetTabPanels()[0], "The panel must be replaced");

            // Act - the relayout must apply to the replacement
            panel.Update(default);

            // Assert
            Assert.IsTrue(panel.GetTabPanels()[0].Visible, "The replacement must take over the selected tab layout");
        }

        /// <summary>
        /// The getters must return copies that do not affect the internal lists
        /// </summary>
        [TestMethod()]
        public void Getters_ShouldReturnCopies()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));
            var buttons = panel.GetTabButtons();

            // Act
            buttons[0] = null;

            // Assert
            Assert.IsNotNull(panel.GetTabButtons()[0], "The internal button list must not change");
        }

        #endregion

        #region Events

        /// <summary>
        /// Clicking a tab button must select the tab and fire the click event
        /// </summary>
        [TestMethod()]
        public void ButtonClick_ShouldSelectTabAndFireEvent()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));
            panel.Update(default);
            var buttons = panel.GetTabButtons();

            UITabPanelEventArgs received = null;
            panel.TabClick += (s, e) => received = e;

            // Act - click over the second tab button
            ClickControl(buttons[1], new Point(150, 15), MouseButtons.Left);

            // Assert
            Assert.IsNotNull(received, "The click event must fire");
            Assert.AreEqual(1, received.TabIndex, "The event must carry the tab index");
            Assert.AreSame(buttons[1], received.TabButton, "The event must carry the button");

            // Act - the relayout applies the new selection
            panel.Update(default);

            // Assert
            Assert.IsTrue(panel.GetTabPanels()[1].Visible, "The click must select the tab");
            Assert.AreEqual(UIButtonState.Pressed, buttons[1].State, "The selected button must be pressed");
        }

        /// <summary>
        /// The press handlers must relay every button mouse event
        /// </summary>
        [TestMethod()]
        public void ButtonPressHandlers_ShouldFireEvents()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));
            panel.Update(default);
            var buttons = panel.GetTabButtons();

            var pressed = 0;
            var justPressed = 0;
            var justReleased = 0;
            panel.TabPressed += (s, e) => pressed++;
            panel.TabJustPressed += (s, e) => justPressed++;
            panel.TabJustReleased += (s, e) => justReleased++;

            // Act - press and release over the first tab button
            mousePosition = new Point(50, 15);

            mouseButtons = MouseButtons.Left;
            buttons[0].EvaluateEventsEnabledControl(out _);

            mouseButtons = MouseButtons.None;
            buttons[0].EvaluateEventsEnabledControl(out _);

            // Assert
            Assert.AreEqual(1, pressed, "The pressed event must fire once");
            Assert.AreEqual(1, justPressed, "The just pressed event must fire once");
            Assert.AreEqual(1, justReleased, "The just released event must fire once");
        }

        /// <summary>
        /// Foreign senders must be ignored by every button handler
        /// </summary>
        [TestMethod()]
        public async Task ButtonHandlers_WithForeignSender_ShouldBeIgnored()
        {
            // Arrange
            var panel = CreatePanel(ZeroLayoutDescription(2));
            panel.Update(default);
            var panels = panel.GetTabPanels();
            var foreignButton = await scene.CreateComponent<UIButton, UIButtonDescription>("foreign", "Foreign", UIButtonDescription.Default());
            foreignButton.Width = 50f;
            foreignButton.Height = 50f;

            var fired = 0;
            panel.TabClick += (s, e) => fired++;
            panel.TabPressed += (s, e) => fired++;

            // Act - click a button that is not a tab button
            ClickControl(foreignButton, new Point(25, 25), MouseButtons.Left);

            // Assert
            Assert.AreEqual(0, fired, "Foreign senders must not fire tab events");
            Assert.IsTrue(panels[0].Visible, "The selection must not change");
        }

        #endregion
    }
}