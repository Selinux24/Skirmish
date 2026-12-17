using Engine;
using Engine.Common;
using Engine.Mathematics;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Reflection;

namespace EngineTests.UI
{
    /// <summary>
    /// Concrete test control used to exercise the abstract UIControl base class
    /// </summary>
    [ExcludeFromCodeCoverage]
    class TestControl(Scene scene, string id, string name) : UIControl<TestDescription>(scene, id, name)
    {
        /// <summary>
        /// Value returned by the overridden draw
        /// </summary>
        public bool DrawResult;

        /// <inheritdoc/>
        public override bool Draw(DrawContext context)
        {
            return DrawResult;
        }
    }

    /// <summary>
    /// Control without overrides, used to exercise the base UIControl behavior
    /// </summary>
    [ExcludeFromCodeCoverage]
    class PlainControl(Scene scene, string id, string name) : UIControl<TestDescription>(scene, id, name)
    {
    }

    /// <summary>
    /// Minimal description for the test control
    /// </summary>
    [ExcludeFromCodeCoverage]
    class TestDescription : UIControlDescription
    {
    }

    /// <summary>
    /// Tests for the UIControl base class
    /// </summary>
    /// <remarks>
    /// The control tracks layout state, cascades visual properties to children, validates
    /// child management operations, evaluates mouse events against the injected input and
    /// fires the mouse and focus events accordingly
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIControlTests
    {
        public TestContext TestContext { get; set; }

        const float Tolerance = 1e-3f;

        static Game game;
        static Scene scene;
        static Mock<IInput> input;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("Unit testing game");
            scene = new Scene(game);

            input = new Mock<IInput>();
            input.Setup(i => i.MouseButtonsState).Returns(MouseButtons.None);
            input.Setup(i => i.MousePosition).Returns(new Point(0, 0));

            typeof(Game).GetProperty(nameof(Game.Input))!.SetValue(game, input.Object);
        }

        /// <summary>
        /// Creates a control with the given layout values and reads its assets
        /// </summary>
        static TestControl CreateControl(string id, float width = 100f, float height = 50f, float left = 0f, float top = 0f, bool eventsEnabled = true)
        {
            var control = new TestControl(scene, id, "Control " + id);

            control.ReadAssets(new TestDescription
            {
                Width = width,
                Height = height,
                Left = left,
                Top = top,
                Padding = Padding.Zero,
                EventsEnabled = eventsEnabled,
            }).GetAwaiter().GetResult();

            return control;
        }

        /// <summary>
        /// Creates a control without a draw override, used to test the base draw behavior
        /// </summary>
        static PlainControl CreatePlainControl(string id)
        {
            var control = new PlainControl(scene, id, "Control " + id);

            control.ReadAssets(new TestDescription
            {
                Padding = Padding.Zero,
            }).GetAwaiter().GetResult();

            return control;
        }

        /// <summary>
        /// Clears the update internals flag through reflection
        /// </summary>
        static void ClearUpdateInternals(TestControl control)
        {
            typeof(UIControl<TestDescription>).GetField("UpdateInternals", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(control, false);
        }

        /// <summary>
        /// Reads the update internals flag through reflection
        /// </summary>
        static bool GetUpdateInternals(TestControl control)
        {
            return (bool)typeof(UIControl<TestDescription>).GetField("UpdateInternals", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(control);
        }

        /// <summary>
        /// Sets the pressed mouse state through reflection
        /// </summary>
        static void SetPressedState(TestControl control, MouseButtons buttons)
        {
            typeof(UIControl<TestDescription>).GetProperty("PressedState")!.SetValue(control, buttons);
        }

        /// <summary>
        /// Sets the mouse over flag through reflection
        /// </summary>
        static void SetIsMouseOver(TestControl control, bool value)
        {
            typeof(UIControl<TestDescription>).GetProperty("IsMouseOver")!.SetValue(control, value);
        }

        /// <summary>
        /// Sets the previous mouse over flag through reflection
        /// </summary>
        static void SetPrevIsMouseOver(TestControl control, bool value)
        {
            typeof(UIControl<TestDescription>).GetField("prevIsMouseOver", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(control, value);
        }

        /// <summary>
        /// Gets the manipulator through reflection
        /// </summary>
        static Manipulator2D GetManipulator(TestControl control)
        {
            return (Manipulator2D)typeof(UIControl<TestDescription>).GetProperty("Manipulator", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(control);
        }

        /// <summary>
        /// Invokes the protected click firing method through reflection
        /// </summary>
        static void Click(TestControl control, Point position, MouseButtons buttons)
        {
            typeof(UIControl<TestDescription>).GetMethod("FireMouseClickEvent", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(control, [position, buttons]);
        }

        /// <summary>
        /// Injects a mock game time into the game
        /// </summary>
        static void InjectGameTime(Mock<IGameTime> time)
        {
            typeof(Game).GetProperty(nameof(Game.GameTime))!.SetValue(game, time.Object);
        }

        #region ReadAssets

        /// <summary>
        /// Reading assets must apply the description layout, colors and event settings
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldApplyDescriptionValues()
        {
            // Arrange
            var control = new TestControl(scene, "ctrl", "Control");

            // Act
            control.ReadAssets(new TestDescription
            {
                Width = 200f,
                Height = 100f,
                Left = 30f,
                Top = 40f,
                Padding = new Padding(5f, 10f),
                Anchor = Anchors.Center,
                BaseColor = new Color4(0.25f, 0.5f, 0.75f, 1f),
                TintColor = new Color4(1f, 0f, 0f, 1f),
                EventsEnabled = false,
            }).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(200f, control.Width, Tolerance);
            Assert.AreEqual(100f, control.Height, Tolerance);
            Assert.AreEqual(30f, control.Left, Tolerance);
            Assert.AreEqual(40f, control.Top, Tolerance);
            Assert.AreEqual(5f, control.Padding.Left, Tolerance);
            Assert.AreEqual(10f, control.Padding.Top, Tolerance);
            Assert.AreEqual(Anchors.Center, control.Anchor);
            Assert.AreEqual(0.25f, control.BaseColor.Red, Tolerance);
            Assert.AreEqual(0.75f, control.BaseColor.Blue, Tolerance);
            Assert.AreEqual(1f, control.TintColor.Red, Tolerance);
            Assert.IsFalse(control.EventsEnabled, "Events must be disabled by the description");
            Assert.IsTrue(control.Active, "The control must start active");
            Assert.IsTrue(control.Visible, "The control must start visible");
            Assert.IsTrue(GetUpdateInternals(control), "Reading assets must flag the internals for update");
        }

        /// <summary>
        /// Fitting with parent without a parent must take the game form render size
        /// </summary>
        [TestMethod()]
        public void ReadAssets_FitParentWithoutParent_ShouldUseFormRenderSize()
        {
            // Arrange
            var control = new TestControl(scene, "ctrl", "Control");

            // Act
            control.ReadAssets(new TestDescription
            {
                FitParent = true,
                Left = 99f,
                Top = 99f,
                Width = 99f,
                Height = 99f,
            }).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(0f, control.Left, Tolerance);
            Assert.AreEqual(0f, control.Top, Tolerance);
            Assert.AreEqual(game.Form.RenderWidth, control.Width, Tolerance);
            Assert.AreEqual(game.Form.RenderHeight, control.Height, Tolerance);
        }

        /// <summary>
        /// Fitting with parent with a parent must take the parent size
        /// </summary>
        [TestMethod()]
        public void ReadAssets_FitParentWithParent_ShouldUseParentSize()
        {
            // Arrange
            var parent = CreateControl("parent", 300f, 150f);
            var control = new TestControl(scene, "ctrl", "Control")
            {
                Parent = parent
            };

            // Act
            control.ReadAssets(new TestDescription { FitParent = true }).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(0f, control.Left, Tolerance);
            Assert.AreEqual(0f, control.Top, Tolerance);
            Assert.AreEqual(300f, control.Width, Tolerance);
            Assert.AreEqual(150f, control.Height, Tolerance);
        }

        /// <summary>
        /// Each control must receive a distinct and increasing update order
        /// </summary>
        [TestMethod()]
        public void GetUpdateOrder_ShouldIncreaseBetweenControls()
        {
            // Arrange && Act
            var first = CreateControl("first");
            var second = CreateControl("second");

            // Assert
            Assert.IsGreaterThan(0, first.GetUpdateOrder(), "The update order must be positive");
            Assert.IsGreaterThan(first.GetUpdateOrder(), second.GetUpdateOrder(), "The second control must get a later update order");
        }

        #endregion

        #region Properties and flags

        /// <summary>
        /// Changing width must flag the internals, keeping the same value must not
        /// </summary>
        [TestMethod()]
        public void WidthSetter_ShouldFlagInternalsOnlyOnChange()
        {
            // Arrange
            var control = CreateControl("ctrl");
            ClearUpdateInternals(control);

            // Act
            control.Width = 200f;

            // Assert
            Assert.IsTrue(GetUpdateInternals(control), "Changing the width must flag the internals");

            // Act
            ClearUpdateInternals(control);
            control.Width = 200f;

            // Assert
            Assert.IsFalse(GetUpdateInternals(control), "Keeping the same width must not flag the internals");
        }

        /// <summary>
        /// Changing height must flag the internals, keeping the same value must not
        /// </summary>
        [TestMethod()]
        public void HeightSetter_ShouldFlagInternalsOnlyOnChange()
        {
            // Arrange
            var control = CreateControl("ctrl");
            ClearUpdateInternals(control);

            // Act
            control.Height = 200f;

            // Assert
            Assert.IsTrue(GetUpdateInternals(control), "Changing the height must flag the internals");

            // Act
            ClearUpdateInternals(control);
            control.Height = 200f;

            // Assert
            Assert.IsFalse(GetUpdateInternals(control), "Keeping the same height must not flag the internals");
        }

        /// <summary>
        /// Changing scale must flag the internals, keeping the same value must not
        /// </summary>
        [TestMethod()]
        public void ScaleSetter_ShouldFlagInternalsOnlyOnChange()
        {
            // Arrange
            var control = CreateControl("ctrl");
            ClearUpdateInternals(control);

            // Act
            control.Scale = 2f;

            // Assert
            Assert.AreEqual(2f, control.Scale, Tolerance);
            Assert.IsTrue(GetUpdateInternals(control), "Changing the scale must flag the internals");

            // Act
            ClearUpdateInternals(control);
            control.Scale = 2f;

            // Assert
            Assert.IsFalse(GetUpdateInternals(control), "Keeping the same scale must not flag the internals");
        }

        /// <summary>
        /// The rotation setter must wrap the value into the full circle range
        /// </summary>
        [TestMethod()]
        public void RotationSetter_ShouldWrapValueIntoCircleRange()
        {
            // Arrange
            var control = CreateControl("ctrl");
            ClearUpdateInternals(control);

            // Act
            control.Rotation = 3f * MathUtils.TwoPi / 2f;

            // Assert
            Assert.AreEqual(MathUtils.TwoPi / 2f, control.Rotation, Tolerance);
            Assert.IsTrue(GetUpdateInternals(control), "Changing the rotation must flag the internals");

            // Act
            ClearUpdateInternals(control);
            control.Rotation = MathUtils.TwoPi / 2f;

            // Assert
            Assert.IsFalse(GetUpdateInternals(control), "Keeping the wrapped rotation must not flag the internals");
        }

        /// <summary>
        /// Changing left and top positions must flag the internals
        /// </summary>
        [TestMethod()]
        public void LeftAndTopSetters_ShouldFlagInternalsOnChange()
        {
            // Arrange
            var control = CreateControl("ctrl");
            ClearUpdateInternals(control);

            // Act
            control.Left = 10f;
            control.Top = 20f;

            // Assert
            Assert.AreEqual(10f, control.Left, Tolerance);
            Assert.AreEqual(20f, control.Top, Tolerance);
            Assert.IsTrue(GetUpdateInternals(control), "Changing the position must flag the internals");
        }

        /// <summary>
        /// Changing the pivot anchor must flag the internals, keeping it must not
        /// </summary>
        [TestMethod()]
        public void PivotAnchorSetter_ShouldFlagInternalsOnlyOnChange()
        {
            // Arrange
            var control = CreateControl("ctrl");
            ClearUpdateInternals(control);

            // Act
            control.PivotAnchor = PivotAnchors.TopLeft;

            // Assert
            Assert.AreEqual(PivotAnchors.TopLeft, control.PivotAnchor);
            Assert.IsTrue(GetUpdateInternals(control), "Changing the pivot anchor must flag the internals");

            // Act
            ClearUpdateInternals(control);
            control.PivotAnchor = PivotAnchors.TopLeft;

            // Assert
            Assert.IsFalse(GetUpdateInternals(control), "Keeping the same pivot anchor must not flag the internals");
        }

        /// <summary>
        /// Changing anchor, fit with parent and padding must flag the internals
        /// </summary>
        [TestMethod()]
        public void LayoutSetters_ShouldFlagInternalsOnChange()
        {
            // Arrange
            var control = CreateControl("ctrl");
            ClearUpdateInternals(control);

            // Act
            control.Anchor = Anchors.Center;
            control.FitWithParent = true;
            control.Padding = new Padding(4f);

            // Assert
            Assert.AreEqual(Anchors.Center, control.Anchor);
            Assert.IsTrue(control.FitWithParent);
            Assert.AreEqual(4f, control.Padding.Left, Tolerance);
            Assert.IsTrue(GetUpdateInternals(control), "Changing the layout settings must flag the internals");
        }

        /// <summary>
        /// Changing spacing must flag the internals when the value differs
        /// </summary>
        [TestMethod()]
        public void SpacingSetter_ShouldFlagInternalsOnChange()
        {
            // Arrange
            var control = CreateControl("ctrl");
            ClearUpdateInternals(control);

            // Act
            control.Spacing = new Spacing(3f);

            // Assert
            Assert.IsTrue(GetUpdateInternals(control), "Changing the spacing must flag the internals");
        }

        /// <summary>
        /// The parent, root, has parent and is root flags must chain through the hierarchy
        /// </summary>
        [TestMethod()]
        public void ParentHierarchy_ShouldChainRootAndFlags()
        {
            // Arrange
            var root = CreateControl("root");
            var child = CreateControl("child");

            // Act
            child.Parent = root;

            // Assert
            Assert.IsTrue(child.HasParent, "The child must have a parent");
            Assert.IsFalse(child.IsRoot, "The child must not be the root");
            Assert.AreSame(root, child.Root, "The child root must be the parent");
            Assert.IsTrue(root.IsRoot, "The parent must be the root");
            Assert.IsNull(root.Root, "The root must not have a root");
        }

        /// <summary>
        /// Setting the active flag must cascade to the children
        /// </summary>
        [TestMethod()]
        public void ActiveSetter_ShouldCascadeToChildren()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);

            // Act
            parent.Active = true;

            // Assert
            Assert.IsTrue(child.Active, "The child must follow the parent active state");

            // Act
            parent.Active = false;

            // Assert
            Assert.IsFalse(child.Active, "The child must follow the parent active state");
        }

        /// <summary>
        /// Setting the visible flag must cascade to the children
        /// </summary>
        [TestMethod()]
        public void VisibleSetter_ShouldCascadeToChildren()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);

            // Act
            parent.Visible = false;

            // Assert
            Assert.IsFalse(child.Visible, "The child must follow the parent visible state");

            // Act
            parent.Visible = true;

            // Assert
            Assert.IsTrue(child.Visible, "The child must follow the parent visible state");
        }

        /// <summary>
        /// Setting the base color must cascade to the children
        /// </summary>
        [TestMethod()]
        public void BaseColorSetter_ShouldCascadeToChildren()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);

            // Act
            parent.BaseColor = new Color4(0.2f, 0.4f, 0.6f, 1f);

            // Assert
            Assert.AreEqual(0.2f, child.BaseColor.Red, Tolerance);
            Assert.AreEqual(0.6f, child.BaseColor.Blue, Tolerance);
        }

        /// <summary>
        /// Setting the tint color must cascade to the children
        /// </summary>
        [TestMethod()]
        public void TintColorSetter_ShouldCascadeToChildren()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);

            // Act
            parent.TintColor = new Color4(1f, 0.5f, 0.25f, 1f);

            // Assert
            Assert.AreEqual(0.5f, child.TintColor.Green, Tolerance);
        }

        /// <summary>
        /// Setting the alpha must cascade to the children
        /// </summary>
        [TestMethod()]
        public void AlphaSetter_ShouldCascadeToChildren()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);

            // Act
            parent.Alpha = 0.5f;

            // Assert
            Assert.AreEqual(0.5f, child.Alpha, Tolerance);
        }

        /// <summary>
        /// The tooltip text must be gettable and settable
        /// </summary>
        [TestMethod()]
        public void TooltipText_ShouldBeSettable()
        {
            // Arrange
            var control = CreateControl("ctrl");

            // Act
            control.TooltipText = "Hello";

            // Assert
            Assert.AreEqual("Hello", control.TooltipText);
        }

        /// <summary>
        /// The absolute scale, rotation and position must accumulate through the parent chain
        /// </summary>
        [TestMethod()]
        public void AbsoluteValues_ShouldAccumulateThroughParent()
        {
            // Arrange
            var parent = CreateControl("parent", 100f, 50f, 10f, 20f);
            var child = CreateControl("child", 40f, 20f, 5f, 5f);
            child.Parent = parent;

            // Act
            parent.Scale = 2f;
            parent.Rotation = 0.5f;
            child.Scale = 3f;
            child.Rotation = 0.25f;

            // Assert
            Assert.AreEqual(2f, parent.AbsoluteScale, Tolerance);
            Assert.AreEqual(6f, child.AbsoluteScale, Tolerance);
            Assert.AreEqual(0.5f, parent.AbsoluteRotation, Tolerance);
            Assert.AreEqual(0.75f, child.AbsoluteRotation, Tolerance);
            Assert.AreEqual(15f, child.AbsoluteLeft, Tolerance);
            Assert.AreEqual(25f, child.AbsoluteTop, Tolerance);
        }

        #endregion

        #region Rectangles and centers

        /// <summary>
        /// The local rectangle and center must be relative to the control origin
        /// </summary>
        [TestMethod()]
        public void LocalRectangleAndCenter_ShouldBeRelative()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f, 30f, 40f);

            // Act
            var rect = control.LocalRectangle;

            // Assert
            Assert.AreEqual(0f, rect.Left, Tolerance);
            Assert.AreEqual(0f, rect.Top, Tolerance);
            Assert.AreEqual(100f, rect.Width, Tolerance);
            Assert.AreEqual(50f, rect.Height, Tolerance);
            Assert.AreEqual(50f, control.LocalCenter.X, Tolerance);
            Assert.AreEqual(25f, control.LocalCenter.Y, Tolerance);
        }

        /// <summary>
        /// The absolute rectangle and center must accumulate the parent offsets
        /// </summary>
        [TestMethod()]
        public void AbsoluteRectangleAndCenter_ShouldAccumulateParent()
        {
            // Arrange
            var parent = CreateControl("parent", 200f, 100f, 10f, 20f);
            var child = CreateControl("child", 40f, 20f, 5f, 5f);
            child.Parent = parent;

            // Act
            var rect = child.AbsoluteRectangle;

            // Assert
            Assert.AreEqual(15f, rect.Left, Tolerance);
            Assert.AreEqual(25f, rect.Top, Tolerance);
            Assert.AreEqual(40f, rect.Width, Tolerance);
            Assert.AreEqual(20f, rect.Height, Tolerance);
            Assert.AreEqual(35f, child.AbsoluteCenter.X, Tolerance);
            Assert.AreEqual(35f, child.AbsoluteCenter.Y, Tolerance);
        }

        /// <summary>
        /// The relative to parent rectangle must use the raw position values
        /// </summary>
        [TestMethod()]
        public void RelativeToParentRectangle_ShouldUseRawValues()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f, 30f, 40f);

            // Act
            var rect = control.RelativeToParentRectangle;

            // Assert
            Assert.AreEqual(30f, rect.Left, Tolerance);
            Assert.AreEqual(40f, rect.Top, Tolerance);
        }

        /// <summary>
        /// The relative to root rectangle must subtract the root offsets when a root exists
        /// </summary>
        [TestMethod()]
        public void RelativeToRootRectangle_ShouldSubtractRootOffset()
        {
            // Arrange
            var root = CreateControl("root", 500f, 300f, 100f, 50f);
            var child = CreateControl("child", 40f, 20f, 5f, 5f);
            child.Parent = root;

            // Act
            var rect = child.RelativeToRootRectangle;

            // Assert
            Assert.AreEqual(5f, rect.Left, Tolerance);
            Assert.AreEqual(5f, rect.Top, Tolerance);
            Assert.AreEqual(40f, rect.Width, Tolerance);
        }

        /// <summary>
        /// A root control relative rectangle must be its absolute rectangle
        /// </summary>
        [TestMethod()]
        public void RelativeToRootRectangle_WithoutRoot_ShouldBeAbsolute()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f, 30f, 40f);

            // Act
            var rect = control.RelativeToRootRectangle;

            // Assert
            Assert.AreEqual(30f, rect.Left, Tolerance);
            Assert.AreEqual(40f, rect.Top, Tolerance);
        }

        #endregion

        #region Children management

        /// <summary>
        /// Adding a valid child must link it and set the pivot anchor
        /// </summary>
        [TestMethod()]
        public void AddChild_Valid_ShouldLinkChild()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");

            // Act
            bool added = parent.AddChild(child, true);

            // Assert
            Assert.IsTrue(added, "Adding a valid child must succeed");
            Assert.AreSame(parent, child.Parent, "The child parent must be the adding control");
            Assert.IsTrue(child.FitWithParent, "The fit flag must follow the parameter");
            Assert.AreEqual(PivotAnchors.Default, child.PivotAnchor);
            Assert.HasCount(1, parent.GetChildren());
        }

        /// <summary>
        /// Adding null, the control itself or a duplicated child must fail
        /// </summary>
        [TestMethod()]
        public void AddChild_Invalid_ShouldFail()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);

            // Act && Assert
            Assert.IsFalse(parent.AddChild(null), "Adding null must fail");
            Assert.IsFalse(parent.AddChild(parent), "Adding the control itself must fail");
            Assert.IsFalse(parent.AddChild(child), "Adding a duplicated child must fail");
            Assert.HasCount(1, parent.GetChildren());
        }

        /// <summary>
        /// Adding an empty or invalid list must fail, a valid list must succeed
        /// </summary>
        [TestMethod()]
        public void AddChildren_ShouldValidateList()
        {
            // Arrange
            var parent = CreateControl("parent");
            var first = CreateControl("first");
            var second = CreateControl("second");

            // Act && Assert
            Assert.IsFalse(parent.AddChildren([]), "Adding an empty list must fail");
            Assert.IsFalse(parent.AddChildren([null]), "Adding a list with null must fail");
            Assert.IsTrue(parent.AddChildren([first, second]), "Adding a valid list must succeed");
            Assert.HasCount(2, parent.GetChildren());
        }

        /// <summary>
        /// Removing a contained child must unlink it, invalid removals must fail
        /// </summary>
        [TestMethod()]
        public void RemoveChild_ShouldValidateContainment()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            var stranger = CreateControl("stranger");
            parent.AddChild(child);

            // Act && Assert
            Assert.IsFalse(parent.RemoveChild(null), "Removing null must fail");
            Assert.IsFalse(parent.RemoveChild(stranger), "Removing a non contained child must fail");
            Assert.IsTrue(parent.RemoveChild(child), "Removing a contained child must succeed");
            Assert.IsNull(child.Parent, "The removed child must lose its parent");
            Assert.IsFalse(child.FitWithParent, "The removed child must stop fitting the parent");
            Assert.IsEmpty(parent.GetChildren());
        }

        /// <summary>
        /// Removing an empty or non contained list must fail, a valid list must succeed
        /// </summary>
        [TestMethod()]
        public void RemoveChildren_ShouldValidateContainment()
        {
            // Arrange
            var parent = CreateControl("parent");
            var first = CreateControl("first");
            var stranger = CreateControl("stranger");
            parent.AddChild(first);

            // Act && Assert
            Assert.IsFalse(parent.RemoveChildren([]), "Removing an empty list must fail");
            Assert.IsFalse(parent.RemoveChildren([stranger]), "Removing a non contained list must fail");
            Assert.IsTrue(parent.RemoveChildren([first]), "Removing a contained list must succeed");
            Assert.IsEmpty(parent.GetChildren());
        }

        /// <summary>
        /// Inserting at an out of range index or with an invalid child must fail
        /// </summary>
        [TestMethod()]
        public void InsertChild_ShouldValidateIndexAndChild()
        {
            // Arrange
            var parent = CreateControl("parent");
            var first = CreateControl("first");
            var second = CreateControl("second");
            parent.AddChild(first);

            // Act && Assert
            Assert.IsFalse(parent.InsertChild(-1, second), "Inserting at a negative index must fail");
            Assert.IsFalse(parent.InsertChild(1, second), "Inserting at the count index must fail");
            Assert.IsFalse(parent.InsertChild(0, first), "Inserting a duplicated child must fail");
            Assert.HasCount(1, parent.GetChildren());
        }

        /// <summary>
        /// Inserting valid children at an index must place them in order
        /// </summary>
        [TestMethod()]
        public void InsertChild_Valid_ShouldPlaceAtPosition()
        {
            // Arrange
            var parent = CreateControl("parent");
            var first = CreateControl("first");
            var second = CreateControl("second");
            parent.AddChild(first);

            // Act
            bool inserted = parent.InsertChild(0, second);

            // Assert
            Assert.IsTrue(inserted, "Inserting a valid child must succeed");
            var children = parent.GetChildren();
            Assert.HasCount(2, children);
            Assert.AreSame(second, children[0]);
            Assert.AreSame(first, children[1]);
        }

        /// <summary>
        /// Inserting a list must validate the index and every child
        /// </summary>
        [TestMethod()]
        public void InsertChildren_ShouldValidateIndexAndList()
        {
            // Arrange
            var parent = CreateControl("parent");
            var first = CreateControl("first");
            var second = CreateControl("second");
            parent.AddChild(first);

            // Act && Assert
            Assert.IsFalse(parent.InsertChildren(-1, [second]), "Inserting a list at a negative index must fail");
            Assert.IsFalse(parent.InsertChildren(1, [second]), "Inserting a list at the count index must fail");
            Assert.IsFalse(parent.InsertChildren(0, [null]), "Inserting a list with null must fail");
            Assert.IsTrue(parent.InsertChildren(0, [second]), "Inserting a valid list must succeed");
            Assert.HasCount(2, parent.GetChildren());
        }

        /// <summary>
        /// The children collection copy must not affect the internal list
        /// </summary>
        [TestMethod()]
        public void GetChildren_ShouldReturnCopy()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);

            // Act
            var children = parent.GetChildren();
            children[0] = null;

            // Assert
            Assert.HasCount(1, parent.GetChildren());
            Assert.AreSame(child, parent.GetChildren()[0]);
        }

        #endregion

        #region Update and internal state

        /// <summary>
        /// An inactive control must skip the update entirely
        /// </summary>
        [TestMethod()]
        public void Update_Inactive_ShouldSkip()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);
            parent.Active = false;
            child.Width = 300f;

            // Act
            parent.Update(default);

            // Assert
            Assert.IsTrue(GetUpdateInternals(parent), "The inactive parent must keep its internals flag");
            Assert.IsTrue(GetUpdateInternals(child), "The inactive parent must not update the children");
        }

        /// <summary>
        /// An active control must process its internals and update its children
        /// </summary>
        [TestMethod()]
        public void Update_Active_ShouldProcessInternalsAndChildren()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);
            child.Width = 300f;

            // Act
            parent.Update(default);

            // Assert
            Assert.IsFalse(GetUpdateInternals(parent), "The parent internals flag must reset");
            Assert.IsFalse(GetUpdateInternals(child), "The child must process its own internals");
        }

        /// <summary>
        /// The internal state update must apply the render area to the manipulator
        /// </summary>
        [TestMethod()]
        public void UpdateInternalState_ShouldApplyRenderAreaToManipulator()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f, 10f, 20f);
            control.Scale = 2f;
            control.Rotation = 0.5f;

            // Act
            control.Update(default);

            // Assert
            var manipulator = GetManipulator(control);
            Assert.AreEqual(100f, manipulator.Size.X, Tolerance);
            Assert.AreEqual(50f, manipulator.Size.Y, Tolerance);
            Assert.AreEqual(10f, manipulator.Position.X, Tolerance);
            Assert.AreEqual(20f, manipulator.Position.Y, Tolerance);
            Assert.AreEqual(2f, manipulator.Scale.X, Tolerance);
            Assert.AreEqual(0.5f, manipulator.Rotation, Tolerance);
        }

        /// <summary>
        /// The parent update must invalidate its children
        /// </summary>
        [TestMethod()]
        public void Update_ShouldInvalidateChildren()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);
            child.Active = false;

            // Act
            parent.Update(default);

            // Assert
            Assert.IsTrue(GetUpdateInternals(child), "The inactive child must be invalidated by the parent");
        }

        /// <summary>
        /// A none anchor must not move the control
        /// </summary>
        [TestMethod()]
        public void UpdateAnchorPositions_None_ShouldNotMove()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f, 30f, 40f);

            // Act
            control.Update(default);

            // Assert
            Assert.AreEqual(30f, control.Left, Tolerance);
            Assert.AreEqual(40f, control.Top, Tolerance);
        }

        /// <summary>
        /// The top and bottom anchors must position against the root render rectangle
        /// </summary>
        [TestMethod()]
        public void UpdateAnchorPositions_VerticalFlags_ShouldPositionAgainstRootArea()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f);
            var area = game.Form.RenderRectangle;

            // Act
            control.Anchor = Anchors.Top;
            control.Update(default);

            // Assert
            Assert.AreEqual(area.Top, control.Top, Tolerance);

            // Act
            control.Anchor = Anchors.Bottom;
            control.Update(default);

            // Assert
            Assert.AreEqual(area.Bottom - 50f, control.Top, Tolerance);

            // Act
            control.Anchor = Anchors.VerticalCenter;
            control.Update(default);

            // Assert
            Assert.AreEqual(area.Center.Y - 25f, control.Top, Tolerance);
        }

        /// <summary>
        /// The left, right and horizontal center anchors must position against the root render rectangle
        /// </summary>
        [TestMethod()]
        public void UpdateAnchorPositions_HorizontalFlags_ShouldPositionAgainstRootArea()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f);
            var area = game.Form.RenderRectangle;

            // Act
            control.Anchor = Anchors.Left;
            control.Update(default);

            // Assert
            Assert.AreEqual(area.Left, control.Left, Tolerance);

            // Act
            control.Anchor = Anchors.Right;
            control.Update(default);

            // Assert
            Assert.AreEqual(area.Right - 100f, control.Left, Tolerance);

            // Act
            control.Anchor = Anchors.HorizontalCenter;
            control.Update(default);

            // Assert
            Assert.AreEqual(area.Center.X - 50f, control.Left, Tolerance);
        }

        /// <summary>
        /// A child anchor must position against the root absolute rectangle
        /// </summary>
        [TestMethod()]
        public void UpdateAnchorPositions_WithRoot_ShouldUseRootAbsoluteRectangle()
        {
            // Arrange
            var root = CreateControl("root", 500f, 300f, 100f, 50f);
            var child = CreateControl("child", 40f, 20f);
            child.Parent = root;

            // Act
            child.Anchor = Anchors.Top;
            child.Update(default);

            // Assert
            Assert.AreEqual(50f, child.Top, Tolerance);
        }

        #endregion

        #region Transformation pivot

        /// <summary>
        /// A root control must not have a transformation pivot
        /// </summary>
        [TestMethod()]
        public void GetTransformationPivot_Root_ShouldBeNull()
        {
            // Arrange
            var control = CreateControl("ctrl");

            // Act
            var pivot = control.GetTransformationPivot();

            // Assert
            Assert.IsNull(pivot, "The root pivot must be null");
        }

        /// <summary>
        /// The default pivot must be the center of the absolute rectangle
        /// </summary>
        [TestMethod()]
        public void GetTransformationPivot_Default_ShouldBeAbsoluteCenter()
        {
            // Arrange
            var parent = CreateControl("parent", 200f, 100f, 10f, 20f);
            var child = CreateControl("child", 40f, 20f, 5f, 5f);
            child.Parent = parent;
            child.PivotAnchor = PivotAnchors.Center;

            // Act
            var pivot = child.GetTransformationPivot();

            // Assert
            Assert.IsNotNull(pivot);
            Assert.AreEqual(35f, pivot.Value.X, Tolerance);
            Assert.AreEqual(35f, pivot.Value.Y, Tolerance);
        }

        /// <summary>
        /// The corner pivots must take the corresponding corner of the absolute rectangle
        /// </summary>
        [TestMethod()]
        public void GetTransformationPivot_Corners_ShouldTakeAbsoluteCorners()
        {
            // Arrange
            var parent = CreateControl("parent", 200f, 100f, 10f, 20f);
            var child = CreateControl("child", 40f, 20f, 5f, 5f);
            child.Parent = parent;

            // Act && Assert
            child.PivotAnchor = PivotAnchors.TopLeft;
            Assert.AreEqual(15f, child.GetTransformationPivot().Value.X, Tolerance);
            Assert.AreEqual(25f, child.GetTransformationPivot().Value.Y, Tolerance);

            child.PivotAnchor = PivotAnchors.BottomRight;
            Assert.AreEqual(55f, child.GetTransformationPivot().Value.X, Tolerance);
            Assert.AreEqual(45f, child.GetTransformationPivot().Value.Y, Tolerance);
        }

        /// <summary>
        /// The root and parent flags must swap the reference rectangle, and only exact corner
        /// values select a corner - combined flags fall back to the center pivot
        /// </summary>
        [TestMethod()]
        public void GetTransformationPivot_RootAndParentFlags_ShouldSwapRectangle()
        {
            // Arrange - grandParent (10,20,200,100), parent (15,25,80,60), child (17,27,40,20)
            var grandParent = CreateControl("grandParent", 200f, 100f, 10f, 20f);
            var parent = CreateControl("parent", 80f, 60f, 5f, 5f);
            parent.Parent = grandParent;
            var child = CreateControl("child", 40f, 20f, 2f, 2f);
            child.Parent = parent;

            // Act && Assert - the root flag pivots over the root rectangle center
            child.PivotAnchor = PivotAnchors.Root;
            Assert.AreEqual(110f, child.GetTransformationPivot().Value.X, Tolerance);
            Assert.AreEqual(70f, child.GetTransformationPivot().Value.Y, Tolerance);

            // Act && Assert - the parent flag pivots over the parent rectangle center
            child.PivotAnchor = PivotAnchors.Parent;
            Assert.AreEqual(55f, child.GetTransformationPivot().Value.X, Tolerance);
            Assert.AreEqual(55f, child.GetTransformationPivot().Value.Y, Tolerance);

            // Act && Assert - combined flags do not match a corner case, falling back to the center
            child.PivotAnchor = PivotAnchors.Root | PivotAnchors.TopLeft;
            Assert.AreEqual(110f, child.GetTransformationPivot().Value.X, Tolerance);
            Assert.AreEqual(70f, child.GetTransformationPivot().Value.Y, Tolerance);
        }

        #endregion

        #region Draw and transform

        /// <summary>
        /// An invisible control must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_Invisible_ShouldReturnFalse()
        {
            // Arrange
            var control = CreatePlainControl("ctrl");
            control.Visible = false;

            // Act
            bool drawn = control.Draw(default);

            // Assert
            Assert.IsFalse(drawn, "An invisible control must not draw");
        }

        /// <summary>
        /// A visible control must accumulate its children draw results
        /// </summary>
        [TestMethod()]
        public void Draw_Visible_ShouldAccumulateChildren()
        {
            // Arrange
            var parent = CreatePlainControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);
            child.DrawResult = true;

            // Act
            bool drawn = parent.Draw(default);

            // Assert
            Assert.IsTrue(drawn, "The parent must report the drawn child");

            // Act
            child.DrawResult = false;
            drawn = parent.Draw(default);

            // Assert
            Assert.IsFalse(drawn, "Without drawn children the parent must report false");
        }

        /// <summary>
        /// A fitting child must take the parent transform, otherwise its own manipulator transform
        /// </summary>
        [TestMethod()]
        public void GetTransform_ShouldFollowFitWithParent()
        {
            // Arrange
            var parent = CreateControl("parent", 200f, 100f);
            var child = CreateControl("child", 40f, 20f);
            parent.Update(default);

            // Act && Assert - without parent the control uses its own manipulator
            Assert.IsTrue(child.GetTransform() == GetManipulator(child).LocalTransform, "A root control must use its own transform");

            // Act
            child.Parent = parent;
            child.FitWithParent = true;

            // Assert
            Assert.IsTrue(child.GetTransform() == parent.GetTransform(), "A fitting child must use the parent transform");
        }

        #endregion

        #region Contains and render areas

        /// <summary>
        /// The contains check must evaluate the scaled render area
        /// </summary>
        [TestMethod()]
        public void Contains_ShouldEvaluateScaledRenderArea()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f);

            // Act && Assert
            Assert.IsTrue(control.Contains(new Point(50, 25)), "The center point must be contained");
            Assert.IsFalse(control.Contains(new Point(150, 25)), "An outside point must not be contained");

            // Act
            control.Scale = 2f;

            // Assert
            Assert.IsTrue(control.Contains(new Point(150, 75)), "The scaled area must contain the doubled point");
            Assert.IsFalse(control.Contains(new Point(250, 25)), "A point outside the scaled area must not be contained");
        }

        /// <summary>
        /// The render area without padding must be the absolute rectangle
        /// </summary>
        [TestMethod()]
        public void GetRenderArea_WithoutPadding_ShouldBeAbsoluteRectangle()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f, 30f, 40f);

            // Act
            var area = control.GetRenderArea(false);

            // Assert
            Assert.AreEqual(30f, area.Left, Tolerance);
            Assert.AreEqual(40f, area.Top, Tolerance);
            Assert.AreEqual(100f, area.Width, Tolerance);
            Assert.AreEqual(50f, area.Height, Tolerance);
            Assert.IsTrue(control.GetControlArea() == control.GetRenderArea(false), "The control area must equal the unpadded render area");
        }

        /// <summary>
        /// The render area with padding must inset the absolute rectangle
        /// </summary>
        [TestMethod()]
        public void GetRenderArea_WithPadding_ShouldInsetRectangle()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f, 30f, 40f);
            control.Padding = new Padding(10f, 5f);

            // Act
            var area = control.GetRenderArea(true);

            // Assert
            Assert.AreEqual(40f, area.Left, Tolerance);
            Assert.AreEqual(45f, area.Top, Tolerance);
            Assert.AreEqual(80f, area.Width, Tolerance);
            Assert.AreEqual(40f, area.Height, Tolerance);
        }

        /// <summary>
        /// A fitting child render area must be the padded parent area
        /// </summary>
        [TestMethod()]
        public void GetRenderArea_FitWithParent_ShouldUseParentArea()
        {
            // Arrange
            var parent = CreateControl("parent", 200f, 100f, 10f, 20f);
            var child = CreateControl("child", 40f, 20f);
            child.Parent = parent;
            child.FitWithParent = true;

            // Act
            var area = child.GetRenderArea(false);

            // Assert
            Assert.AreEqual(10f, area.Left, Tolerance);
            Assert.AreEqual(20f, area.Top, Tolerance);
            Assert.AreEqual(200f, area.Width, Tolerance);
            Assert.AreEqual(100f, area.Height, Tolerance);
        }

        /// <summary>
        /// The evaluable flag must require active and visible
        /// </summary>
        [TestMethod()]
        public void IsEvaluable_ShouldRequireActiveAndVisible()
        {
            // Arrange
            var control = CreateControl("ctrl");

            // Act && Assert
            Assert.IsTrue(control.IsEvaluable(), "An active visible control must be evaluable");

            // Act
            control.Visible = false;

            // Assert
            Assert.IsFalse(control.IsEvaluable(), "An invisible control must not be evaluable");
        }

        #endregion

        #region Move and positioning

        /// <summary>
        /// The move methods must shift the position by the elapsed distance
        /// </summary>
        [TestMethod()]
        public void MoveMethods_ShouldShiftPosition()
        {
            // Arrange
            var control = CreateControl("ctrl");
            var time = new Mock<IGameTime>();
            time.Setup(t => t.ElapsedSeconds).Returns(0.5f);
            InjectGameTime(time);

            // Act
            control.MoveLeft(time.Object, 10f);

            // Assert
            Assert.AreEqual(-5f, control.Left, Tolerance);

            // Act
            control.MoveRight(time.Object, 10f);

            // Assert
            Assert.AreEqual(0f, control.Left, Tolerance);

            // Act
            control.MoveUp(time.Object, 10f);

            // Assert
            Assert.AreEqual(-5f, control.Top, Tolerance);

            // Act
            control.MoveDown(time.Object, 10f);

            // Assert
            Assert.AreEqual(0f, control.Top, Tolerance);
        }

        /// <summary>
        /// Setting the position must clear the anchor and flag the internals
        /// </summary>
        [TestMethod()]
        public void SetPosition_ShouldClearAnchorAndFlag()
        {
            // Arrange
            var control = CreateControl("ctrl");
            control.Anchor = Anchors.Center;

            // Act
            control.SetPosition(10f, 20f);

            // Assert
            Assert.AreEqual(10f, control.Left, Tolerance);
            Assert.AreEqual(20f, control.Top, Tolerance);
            Assert.AreEqual(Anchors.None, control.Anchor);
            Assert.IsTrue(GetUpdateInternals(control), "Setting the position must flag the internals");

            // Act
            control.SetPosition(new Vector2(30f, 40f));

            // Assert
            Assert.AreEqual(30f, control.Left, Tolerance);
            Assert.AreEqual(40f, control.Top, Tolerance);
        }

        /// <summary>
        /// Setting the rectangle must apply all values and clear the anchor
        /// </summary>
        [TestMethod()]
        public void SetRectangle_ShouldApplyAllValues()
        {
            // Arrange
            var control = CreateControl("ctrl");
            control.Anchor = Anchors.Center;

            // Act
            control.SetRectangle(new Rect(1f, 2f, 30f, 40f));

            // Assert
            Assert.AreEqual(1f, control.Left, Tolerance);
            Assert.AreEqual(2f, control.Top, Tolerance);
            Assert.AreEqual(30f, control.Width, Tolerance);
            Assert.AreEqual(40f, control.Height, Tolerance);
            Assert.AreEqual(Anchors.None, control.Anchor);
            Assert.IsTrue(GetUpdateInternals(control), "Setting the rectangle must flag the internals");
        }

        #endregion

        #region Input evaluation and events

        /// <summary>
        /// The init state must detect the mouse over control
        /// </summary>
        [TestMethod()]
        public void InitControlState_ShouldDetectMouseOver()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f);
            input.Setup(i => i.MousePosition).Returns(new Point(10, 10));

            // Act
            control.InitControlState();

            // Assert
            Assert.IsTrue(control.IsMouseOver, "The control under the mouse must be over");
        }

        /// <summary>
        /// Leaving the control must fire the leave event
        /// </summary>
        [TestMethod()]
        public void InitControlState_MouseLeave_ShouldFireEvent()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f);
            input.Setup(i => i.MousePosition).Returns(new Point(500, 500));
            SetPrevIsMouseOver(control, true);

            int leaveCount = 0;
            control.MouseLeave += (sender, args) => leaveCount++;

            // Act
            control.InitControlState();

            // Assert
            Assert.AreEqual(1, leaveCount, "The leave event must fire once");
            Assert.IsFalse(control.IsMouseOver, "The control must not be over");
        }

        /// <summary>
        /// Releasing outside the control must fire the just released event
        /// </summary>
        [TestMethod()]
        public void InitControlState_JustReleased_ShouldFireEvent()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f);
            input.Setup(i => i.MousePosition).Returns(new Point(500, 500));
            SetPressedState(control, MouseButtons.Left);

            int releasedCount = 0;
            control.MouseJustReleased += (sender, args) => releasedCount++;

            // Act
            control.InitControlState();

            // Assert
            Assert.AreEqual(1, releasedCount, "The just released event must fire once");
            Assert.AreEqual(MouseButtons.None, control.PressedState, "The pressed state must reset");
        }

        /// <summary>
        /// Disabled events must reset the evaluation state
        /// </summary>
        [TestMethod()]
        public void InitControlState_DisabledEvents_ShouldResetState()
        {
            // Arrange
            var control = CreateControl("ctrl", 100f, 50f, eventsEnabled: false);
            SetPressedState(control, MouseButtons.Left);
            SetPrevIsMouseOver(control, true);

            // Act
            control.InitControlState();

            // Assert
            Assert.AreEqual(MouseButtons.None, control.PressedState, "Disabled events must reset the pressed state");
        }

        /// <summary>
        /// The init state must cascade to the children
        /// </summary>
        [TestMethod()]
        public void InitControlState_ShouldCascadeToChildren()
        {
            // Arrange
            var parent = CreateControl("parent", 100f, 50f);
            var child = CreateControl("child", 20f, 20f, 200f, 200f);
            parent.AddChild(child);
            input.Setup(i => i.MousePosition).Returns(new Point(10, 10));

            // Act
            parent.InitControlState();

            // Assert
            Assert.IsTrue(parent.IsMouseOver, "The parent under the mouse must be over");
            Assert.IsFalse(child.IsMouseOver, "The far child must not be over");
        }

        /// <summary>
        /// The top most evaluation must walk the evaluable mouse over children
        /// </summary>
        [TestMethod()]
        public void EvaluateTopMostControl_ShouldWalkChildren()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);
            SetIsMouseOver(child, true);

            // Act
            parent.EvaluateTopMostControl(out var topMost, out var focused);

            // Assert
            Assert.AreSame(child, topMost, "The mouse over child must be the top most control");
            Assert.IsNull(focused, "Without a release there must be no focus change");
        }

        /// <summary>
        /// A released child must become the focused control
        /// </summary>
        [TestMethod()]
        public void EvaluateTopMostControl_ReleasedChild_ShouldFocus()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);
            SetIsMouseOver(child, true);
            SetPressedState(child, MouseButtons.Left);

            // Act
            parent.EvaluateTopMostControl(out var topMost, out var focused);

            // Assert
            Assert.AreSame(child, topMost, "The mouse over child must be the top most control");
            Assert.AreSame(child, focused, "The released child must take the focus");
        }

        /// <summary>
        /// Evaluating with no buttons must fire over and enter only
        /// </summary>
        [TestMethod()]
        public void EvaluateEventsEnabledControl_NoButtons_ShouldFireOverAndEnter()
        {
            // Arrange
            var control = CreateControl("ctrl");

            int overCount = 0;
            int enterCount = 0;
            int clickCount = 0;
            control.MouseOver += (sender, args) => overCount++;
            control.MouseEnter += (sender, args) => enterCount++;
            control.MouseClick += (sender, args) => clickCount++;

            // Act
            control.EvaluateEventsEnabledControl(out var focused);

            // Assert
            Assert.AreEqual(1, overCount, "The over event must fire");
            Assert.AreEqual(1, enterCount, "The enter event must fire on first evaluation");
            Assert.AreEqual(0, clickCount, "Without released buttons there must be no click");
            Assert.IsNull(focused, "Without a release there must be no focus change");
            Assert.AreEqual(MouseButtons.None, control.PressedState, "The pressed state must stay none");
        }

        /// <summary>
        /// Evaluating with pressed buttons must fire pressed and just pressed
        /// </summary>
        [TestMethod()]
        public void EvaluateEventsEnabledControl_PressedButtons_ShouldFirePressedEvents()
        {
            // Arrange
            var control = CreateControl("ctrl");
            input.Setup(i => i.MouseButtonsState).Returns(MouseButtons.Left);

            int pressedCount = 0;
            int justPressedCount = 0;
            int clickCount = 0;
            control.MousePressed += (sender, args) => pressedCount++;
            control.MouseJustPressed += (sender, args) => justPressedCount++;
            control.MouseClick += (sender, args) => clickCount++;

            // Act
            control.EvaluateEventsEnabledControl(out var focused);

            // Assert
            Assert.AreEqual(1, pressedCount, "The pressed event must fire");
            Assert.AreEqual(1, justPressedCount, "The just pressed event must fire");
            Assert.AreEqual(0, clickCount, "Without released buttons there must be no click");
            Assert.IsNull(focused, "Without a release there must be no focus change");
            Assert.AreEqual(MouseButtons.Left, control.PressedState, "The pressed state must track the input");
        }

        /// <summary>
        /// Evaluating a released button must fire the click and take the focus
        /// </summary>
        [TestMethod()]
        public void EvaluateEventsEnabledControl_Released_ShouldClickAndFocus()
        {
            // Arrange
            var control = CreateControl("ctrl");
            SetPressedState(control, MouseButtons.Left);

            int releasedCount = 0;
            int clickCount = 0;
            control.MouseJustReleased += (sender, args) => releasedCount++;
            control.MouseClick += (sender, args) => clickCount++;

            // Act
            control.EvaluateEventsEnabledControl(out var focused);

            // Assert
            Assert.AreEqual(1, releasedCount, "The just released event must fire");
            Assert.AreEqual(1, clickCount, "The click event must fire");
            Assert.AreSame(control, focused, "The released control must take the focus");
        }

        /// <summary>
        /// Two clicks within the double click window must fire the double click event
        /// </summary>
        [TestMethod()]
        public void FireMouseClickEvent_WithinWindow_ShouldFireDoubleClick()
        {
            // Arrange
            var control = CreateControl("ctrl");
            var time = new Mock<IGameTime>();
            time.SetupSequence(t => t.TotalTime)
                .Returns(TimeSpan.Zero)
                .Returns(TimeSpan.FromMilliseconds(100));
            InjectGameTime(time);

            int clickCount = 0;
            int doubleClickCount = 0;
            control.MouseClick += (sender, args) => clickCount++;
            control.MouseDoubleClick += (sender, args) => doubleClickCount++;

            // Act
            Click(control, new Point(10, 10), MouseButtons.Left);
            Click(control, new Point(10, 10), MouseButtons.Left);

            // Assert
            Assert.AreEqual(2, clickCount, "Both clicks must fire");
            Assert.AreEqual(1, doubleClickCount, "The second click must fire the double click event");
        }

        /// <summary>
        /// Clicks with different buttons must not fire the double click event
        /// </summary>
        [TestMethod()]
        public void FireMouseClickEvent_DifferentButtons_ShouldNotDoubleClick()
        {
            // Arrange
            var control = CreateControl("ctrl");

            int clickCount = 0;
            int doubleClickCount = 0;
            control.MouseClick += (sender, args) => clickCount++;
            control.MouseDoubleClick += (sender, args) => doubleClickCount++;

            // Act
            Click(control, new Point(10, 10), MouseButtons.Left);
            Click(control, new Point(10, 10), MouseButtons.Right);

            // Assert
            Assert.AreEqual(2, clickCount, "Both clicks must fire");
            Assert.AreEqual(0, doubleClickCount, "Different buttons must not double click");
        }

        /// <summary>
        /// Clicks beyond the double click time window must not fire the double click event
        /// </summary>
        [TestMethod()]
        public void FireMouseClickEvent_OutsideTimeWindow_ShouldNotDoubleClick()
        {
            // Arrange - TotalTime is read twice per click (condition check and record)
            var control = CreateControl("ctrl");
            var time = new Mock<IGameTime>();
            time.SetupSequence(t => t.TotalTime)
                .Returns(TimeSpan.Zero)
                .Returns(TimeSpan.Zero)
                .Returns(TimeSpan.FromMilliseconds(1000))
                .Returns(TimeSpan.FromMilliseconds(1000));
            InjectGameTime(time);

            int doubleClickCount = 0;
            control.MouseDoubleClick += (sender, args) => doubleClickCount++;

            // Act
            Click(control, new Point(10, 10), MouseButtons.Left);
            Click(control, new Point(10, 10), MouseButtons.Left);

            // Assert
            Assert.AreEqual(0, doubleClickCount, "Clicks beyond the window must not double click");
        }

        /// <summary>
        /// Setting the focus must focus the control in the scene and fire the event
        /// </summary>
        [TestMethod()]
        public void SetFocusControl_ShouldFocusAndFireEvent()
        {
            // Arrange
            var control = CreateControl("ctrl");

            int focusCount = 0;
            control.SetFocus += (sender, args) => focusCount++;

            // Act
            control.SetFocusControl();

            // Assert
            Assert.AreSame(control, scene.FocusedControl, "The scene must focus the control");
            Assert.AreEqual(1, focusCount, "The set focus event must fire");
        }

        /// <summary>
        /// Losing the focus must clear the scene focus and fire the event
        /// </summary>
        [TestMethod()]
        public void SetFocusLost_ShouldClearFocusAndFireEvent()
        {
            // Arrange
            var control = CreateControl("ctrl");
            control.SetFocusControl();

            int lostCount = 0;
            control.LostFocus += (sender, args) => lostCount++;

            // Act
            control.SetFocusLost();

            // Assert
            Assert.IsNull(scene.FocusedControl, "The scene must clear the focus");
            Assert.AreEqual(1, lostCount, "The lost focus event must fire");
        }

        #endregion

        #region Resize and dispose

        /// <summary>
        /// Resizing must flag the control and cascade to the children
        /// </summary>
        [TestMethod()]
        public void Resize_ShouldFlagAndCascade()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);
            ClearUpdateInternals(parent);
            ClearUpdateInternals(child);

            // Act
            parent.Resize();

            // Assert
            Assert.IsTrue(GetUpdateInternals(parent), "Resizing must flag the control");
            Assert.IsTrue(GetUpdateInternals(child), "Resizing must cascade to the children");
        }

        /// <summary>
        /// Invalidating must flag the internals
        /// </summary>
        [TestMethod()]
        public void Invalidate_ShouldFlagInternals()
        {
            // Arrange
            var control = CreateControl("ctrl");
            ClearUpdateInternals(control);

            // Act
            control.Invalidate();

            // Assert
            Assert.IsTrue(GetUpdateInternals(control), "Invalidating must flag the internals");
        }

        /// <summary>
        /// Disposing must dispose the children and clear the collection
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldDisposeChildrenAndClearCollection()
        {
            // Arrange
            var parent = CreateControl("parent");
            var child = CreateControl("child");
            parent.AddChild(child);

            // Act
            parent.Dispose();

            // Assert
            Assert.IsEmpty(parent.GetChildren(), "The children collection must be cleared");
        }

        #endregion
    }
}