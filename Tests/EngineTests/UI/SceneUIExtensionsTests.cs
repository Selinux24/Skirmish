using Engine;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Drawing;

namespace EngineTests.UI
{
    /// <summary>
    /// Control that reports canned values for the scene UI evaluation pipeline
    /// </summary>
    class FakeControl(Scene scene, string id) : UIControl<FakeDescription>(scene, id, "Fake " + id)
    {
        /// <summary>
        /// Value returned by IsEvaluable
        /// </summary>
        public bool Evaluable = true;

        /// <summary>
        /// Value returned by Contains
        /// </summary>
        public bool ContainsResult;

        /// <summary>
        /// Top-most control reported by EvaluateTopMostControl
        /// </summary>
        public IUIControl TopMostReport;

        /// <summary>
        /// Focused control reported by EvaluateTopMostControl
        /// </summary>
        public IUIControl FocusedReport;

        /// <summary>
        /// InitControlState invocation counter
        /// </summary>
        public int InitCalls;

        /// <inheritdoc/>
        public override bool IsEvaluable()
        {
            return Evaluable;
        }
        /// <inheritdoc/>
        public override bool Contains(Point point)
        {
            return ContainsResult;
        }
        /// <inheritdoc/>
        public override void InitControlState()
        {
            InitCalls++;

            base.InitControlState();
        }
        /// <inheritdoc/>
        public override void EvaluateTopMostControl(out IUIControl topMostControl, out IUIControl focusedControl)
        {
            topMostControl = TopMostReport;
            focusedControl = FocusedReport;
        }
    }

    /// <summary>
    /// Minimal description for the fake control
    /// </summary>
    class FakeDescription : UIControlDescription
    {
    }

    /// <summary>
    /// Tests for the SceneUIExtensions class
    /// </summary>
    /// <remarks>
    /// The extensions evaluate the input over the scene controls to select the top-most
    /// control and update the scene focus, firing the set and lost focus events accordingly
    /// </remarks>
    [TestClass()]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class SceneUIExtensionsTests
    {
        public TestContext TestContext { get; set; }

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

            //The game owns the D3D device, so it is built once per class and reused by
            //every test; only the scene is fresh to avoid leaking controls between tests
            if (game == null)
            {
                input = new Mock<IInput>();
                input.Setup(i => i.MouseButtonsState).Returns(() => mouseButtons);
                input.Setup(i => i.MousePosition).Returns(() => mousePosition);

                EngineServiceFactory.Register<IInput, MockInputFactory>();

                game = new Game("Unit testing game");
            }

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a fake control and adds it to the scene component collection
        /// </summary>
        static FakeControl AddControl(string id)
        {
            var control = new FakeControl(scene, id);

            scene.Components.AddComponent(control, SceneObjectUsages.Object, 0);

            return control;
        }

        [TestMethod]
        public void EvaluateInput_ShouldDoNothingWithoutEvaluableControls()
        {
            var control = AddControl("notEvaluable");
            control.Evaluable = false;
            scene.TopMostControl = control;

            scene.EvaluateInput();

            //The non-evaluable control is skipped, so the top-most control is reset and
            //no control state is initialized
            Assert.IsNull(scene.TopMostControl);
            Assert.AreEqual(0, control.InitCalls);
        }

        [TestMethod]
        public void EvaluateInput_ShouldDoNothingWhenNoControlIsMouseOver()
        {
            var control = AddControl("mouseOut");
            control.ContainsResult = false;

            scene.EvaluateInput();

            Assert.IsNull(scene.TopMostControl);
            Assert.AreEqual(1, control.InitCalls);
            Assert.IsFalse(control.IsMouseOver);
        }

        [TestMethod]
        public void EvaluateInput_ShouldSetTheTopMostControlAndFocusIt()
        {
            var control = AddControl("click");
            control.ContainsResult = true;
            control.TopMostReport = control;
            control.FocusedReport = control;

            bool focusFired = false;
            control.SetFocus += (_, _) => focusFired = true;

            scene.EvaluateInput();

            Assert.AreSame(control, scene.TopMostControl);
            Assert.AreSame(control, scene.FocusedControl);
            Assert.IsTrue(focusFired);
            Assert.AreEqual(1, control.InitCalls);
        }

        [TestMethod]
        public void EvaluateInput_ShouldContinueToTheNextControlWhenTheFirstReportsNothing()
        {
            var first = AddControl("first");
            var second = AddControl("second");

            first.ContainsResult = true;
            first.TopMostReport = first;
            first.FocusedReport = first;

            second.ContainsResult = true;
            second.TopMostReport = null;
            second.FocusedReport = null;

            scene.EvaluateInput();

            //The controls are processed in reverse order, so the second one is evaluated
            //first and reports nothing, then the first one reports itself as the top-most
            Assert.AreEqual(1, second.InitCalls);
            Assert.AreEqual(1, first.InitCalls);
            Assert.AreSame(first, scene.TopMostControl);
            Assert.AreSame(first, scene.FocusedControl);
        }

        [TestMethod]
        public void EvaluateInput_ShouldNotSetFocusWhenNoControlIsReported()
        {
            var control = AddControl("reportsNothing");
            control.ContainsResult = true;

            scene.EvaluateInput();

            Assert.IsNull(scene.TopMostControl);
            Assert.IsNull(scene.FocusedControl);
            Assert.AreEqual(1, control.InitCalls);
        }

        [TestMethod]
        public void EvaluateFocus_ShouldLoseFocusWhenClickingOutsideTheFocusedControl()
        {
            var control = AddControl("focus");
            scene.SetFocus(control);

            bool lostFired = false;
            control.LostFocus += (_, _) => lostFired = true;

            control.ContainsResult = false;
            mouseButtons = MouseButtons.Left;

            scene.EvaluateFocus(null);

            Assert.IsNull(scene.FocusedControl);
            Assert.IsTrue(lostFired);
        }

        [TestMethod]
        public void EvaluateFocus_ShouldKeepFocusWhenClickingOverTheFocusedControl()
        {
            var control = AddControl("focus");
            scene.SetFocus(control);

            bool lostFired = false;
            control.LostFocus += (_, _) => lostFired = true;

            control.ContainsResult = true;
            mouseButtons = MouseButtons.Left;

            scene.EvaluateFocus(null);

            Assert.AreSame(control, scene.FocusedControl);
            Assert.IsFalse(lostFired);
        }

        [TestMethod]
        public void EvaluateFocus_ShouldSwitchFocusWithoutClick()
        {
            var current = AddControl("current");
            var next = AddControl("next");
            scene.SetFocus(current);

            bool lostFired = false;
            current.LostFocus += (_, _) => lostFired = true;

            bool setFired = false;
            next.SetFocus += (_, _) => setFired = true;

            //No mouse button is pressed, so the current focus is kept and the new
            //control just takes it
            scene.EvaluateFocus(next);

            Assert.AreSame(next, scene.FocusedControl);
            Assert.IsFalse(lostFired);
            Assert.IsTrue(setFired);
        }

        [TestMethod]
        public void EvaluateFocus_ShouldNotRefocusTheAlreadyFocusedControl()
        {
            var control = AddControl("focus");
            scene.SetFocus(control);

            bool setFired = false;
            control.SetFocus += (_, _) => setFired = true;

            control.ContainsResult = true;
            mouseButtons = MouseButtons.Left;

            scene.EvaluateFocus(control);

            Assert.AreSame(control, scene.FocusedControl);
            Assert.IsFalse(setFired);
        }

        [TestMethod]
        public void SetFocusAndClearFocus_ShouldUpdateTheSceneFocus()
        {
            var control = AddControl("focus");

            scene.SetFocus(control);
            Assert.AreSame(control, scene.FocusedControl);

            scene.ClearFocus();
            Assert.IsNull(scene.FocusedControl);
        }
    }
}