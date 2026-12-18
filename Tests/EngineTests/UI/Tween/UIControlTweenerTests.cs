using Engine;
using Engine.Common;
using Engine.Mathematics;
using Engine.Tween;
using Engine.UI;
using Engine.UI.Tween;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Threading.Tasks;

namespace EngineTests.UI.Tween
{
    /// <summary>
    /// Concrete test control used to exercise the UI control tweener
    /// </summary>
    class TweenTestControl(Scene scene, string id, string name) : UIControl<TestTweenDescription>(scene, id, name)
    {
    }

    /// <summary>
    /// Minimal description for the test control
    /// </summary>
    class TestTweenDescription : UIControlDescription
    {
    }

    /// <summary>
    /// Tests for the UIControlTweener and its tween collection
    /// </summary>
    /// <remarks>
    /// The tweener registers its collection into a tween manager and schedules scale, rotation,
    /// alpha and color tasks that drive the control properties until they complete, bounce or repeat
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIControlTweenerTests
    {
        public TestContext TestContext { get; set; }

        const float Tolerance = 1e-3f;

        static Game game;
        static Scene scene;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Unit testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a control with the given layout values and reads its assets
        /// </summary>
        static TweenTestControl CreateControl(string id, float width = 100f, float height = 50f)
        {
            var control = new TweenTestControl(scene, id, "Control " + id);

            control.ReadAssets(new TestTweenDescription
            {
                Width = width,
                Height = height,
                Padding = Padding.Zero,
            }).GetAwaiter().GetResult();

            return control;
        }

        /// <summary>
        /// Creates a tween manager with a tweener registered into it
        /// </summary>
        static (UIControlTweener Tweener, Tweener Manager) CreateTweener()
        {
            var manager = new Tweener(scene, "tweener", "Tween manager");

            return (new UIControlTweener(manager), manager);
        }

        /// <summary>
        /// Drives the registered tween collections with the given elapsed seconds per update
        /// </summary>
        static void Drive(Tweener manager, float elapsedSeconds)
        {
            var time = new Mock<IGameTime>();
            time.Setup(t => t.ElapsedSeconds).Returns(elapsedSeconds);

            manager.EarlyUpdate(new UpdateContext { GameTime = time.Object });
        }

        #region Construction and registration

        /// <summary>
        /// The constructor must register the tween collection into the tween manager
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldRegisterTweenCollection()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act
            tweener.TweenScale(control, 0f, 1f, 1000, ScaleFuncs.Linear);
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0.5f, control.Scale, Tolerance, "The registered tween must drive the control");
        }

        /// <summary>
        /// An empty tween manager must update without affecting any control
        /// </summary>
        [TestMethod()]
        public void EmptyManager_ShouldUpdateWithoutSideEffects()
        {
            // Arrange
            var (_, manager) = CreateTweener();
            var control = CreateControl("ctrl");
            control.Scale = 0.7f;

            // Act
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0.7f, control.Scale, Tolerance, "An empty manager must not change the control");
        }

        #endregion

        #region Null and invalid arguments

        /// <summary>
        /// Null controls must be skipped by every tween method
        /// </summary>
        [TestMethod()]
        public void NullControls_ShouldBeSkipped()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();

            // Act - every method must tolerate a null control
            tweener.TweenScaleUp(null, 1000, ScaleFuncs.Linear);
            tweener.TweenScaleDown(null, 1000, ScaleFuncs.Linear);
            tweener.TweenScale(null, 0f, 1f, 1000, ScaleFuncs.Linear);
            tweener.TweenScaleBounce(null, 0f, 1f, 1000, ScaleFuncs.Linear);
            tweener.TweenRotate(null, 1f, 1000, ScaleFuncs.Linear);
            tweener.TweenRotateRepeat(null, 0f, 1f, 1000, ScaleFuncs.Linear);
            tweener.TweenRotateBounce(null, 0f, 1f, 1000, ScaleFuncs.Linear);
            tweener.TweenShow(null, 1000, ScaleFuncs.Linear);
            tweener.TweenHide(null, 1000, ScaleFuncs.Linear);
            tweener.TweenAlpha(null, 0f, 1f, 1000, ScaleFuncs.Linear);
            tweener.TweenAlphaBounce(null, 0f, 1f, 1000, ScaleFuncs.Linear);
            tweener.TweenBaseColor(null, Color4.Black, Color4.White, 1000, ScaleFuncs.Linear);
            tweener.TweenBaseColorBounce(null, Color4.Black, Color4.White, 1000, ScaleFuncs.Linear);

            var control = CreateControl("ctrl");
            tweener.TweenScaleUp(control, 1000, ScaleFuncs.Linear);

            // Act
            Drive(manager, 1f);

            // Assert
            Assert.AreEqual(1f, control.Scale, Tolerance, "The manager must keep working after null controls are skipped");
        }

        /// <summary>
        /// A zero duration must throw an argument exception without registering the tween
        /// </summary>
        [TestMethod()]
        public void ZeroDuration_ShouldThrowArgumentException()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act && Assert
            Assert.Throws<ArgumentException>(() => tweener.TweenScale(control, 0f, 1f, 0, ScaleFuncs.Linear));
        }

        /// <summary>
        /// A missing scale function must throw an argument null exception
        /// </summary>
        [TestMethod()]
        public void NullScaleFunc_ShouldThrowArgumentNullException()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act && Assert
            Assert.Throws<ArgumentNullException>(() => tweener.TweenScale(control, 0f, 1f, 1000, null));
        }

        #endregion

        #region Scale tweens

        /// <summary>
        /// Scaling up must start at zero and end at one, showing the control
        /// </summary>
        [TestMethod()]
        public void TweenScaleUp_ShouldScaleToOne()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act
            tweener.TweenScaleUp(control, 1000, ScaleFuncs.Linear);

            // Assert
            Assert.AreEqual(0f, control.Scale, Tolerance, "The scale must start at zero");

            // Act
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0.5f, control.Scale, Tolerance, "The scale must interpolate linearly");

            // Act
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(1f, control.Scale, Tolerance, "The scale must reach one");
            Assert.IsTrue(control.Visible, "A visible scale shows the control");
        }

        /// <summary>
        /// Scaling down must end at zero and hide the control
        /// </summary>
        [TestMethod()]
        public void TweenScaleDown_ShouldScaleToZeroAndHide()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act
            tweener.TweenScaleDown(control, 1000, ScaleFuncs.Linear);

            // Assert
            Assert.AreEqual(1f, control.Scale, Tolerance);
            Assert.IsTrue(control.Visible, "A visible scale shows the control");

            // Act
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0f, control.Scale, Tolerance, "The scale must reach zero");
            Assert.IsFalse(control.Visible, "A zero scale hides the control");
        }

        /// <summary>
        /// A custom scale range must interpolate between the given values
        /// </summary>
        [TestMethod()]
        public void TweenScale_ShouldInterpolateBetweenValues()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act
            tweener.TweenScale(control, 0.2f, 0.8f, 1000, ScaleFuncs.Linear);

            // Assert
            Assert.AreEqual(0.2f, control.Scale, Tolerance, "The scale must start at the from value");

            // Act
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0.5f, control.Scale, Tolerance, "The scale must interpolate between the values");
        }

        /// <summary>
        /// A bouncing scale must reverse at the end and never complete
        /// </summary>
        [TestMethod()]
        public void TweenScaleBounce_ShouldReverseAndRepeat()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act
            tweener.TweenScaleBounce(control, 0f, 1f, 1000, ScaleFuncs.Linear);

            // Act
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0f, control.Scale, Tolerance, "The bounce must return to the start value");
        }

        #endregion

        #region Rotation tweens

        /// <summary>
        /// Rotating must keep the current rotation at start and reach the target angle
        /// </summary>
        [TestMethod()]
        public void TweenRotate_ShouldReachTargetAngle()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");
            control.Rotation = 0f;

            // Act
            tweener.TweenRotate(control, 1.5f, 1000, ScaleFuncs.Linear);

            // Assert
            Assert.AreEqual(0f, control.Rotation, Tolerance, "The rotation must keep its current value at start");

            // Act
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0.75f, control.Rotation, Tolerance, "The rotation must interpolate linearly");

            // Act
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(1.5f, control.Rotation, Tolerance, "The rotation must reach the target");
        }

        /// <summary>
        /// A repeating rotation must restart in the same direction
        /// </summary>
        [TestMethod()]
        public void TweenRotateRepeat_ShouldRepeatInSameDirection()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");
            control.Rotation = 0f;

            // Act
            tweener.TweenRotateRepeat(control, 0f, 1f, 1000, ScaleFuncs.Linear);

            // Act
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(1f, control.Rotation, Tolerance, "The repeat restarts from zero and climbs again");
        }

        /// <summary>
        /// A bouncing rotation must reverse at the end
        /// </summary>
        [TestMethod()]
        public void TweenRotateBounce_ShouldReverse()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");
            control.Rotation = 0f;

            // Act
            tweener.TweenRotateBounce(control, 0f, 1f, 1000, ScaleFuncs.Linear);

            // Act
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0f, control.Rotation, Tolerance, "The bounce must return to the start value");
        }

        #endregion

        #region Alpha tweens

        /// <summary>
        /// Showing must fade in from zero to one
        /// </summary>
        [TestMethod()]
        public void TweenShow_ShouldFadeIn()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act
            tweener.TweenShow(control, 1000, ScaleFuncs.Linear);

            // Assert
            Assert.AreEqual(0f, control.Alpha, Tolerance, "The alpha must start at zero");

            // Act
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0.5f, control.Alpha, Tolerance, "The alpha must interpolate linearly");
            Assert.IsTrue(control.Visible, "A positive alpha shows the control");

            // Act
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(1f, control.Alpha, Tolerance, "The alpha must reach one");
        }

        /// <summary>
        /// Hiding must fade out from one to zero
        /// </summary>
        [TestMethod()]
        public void TweenHide_ShouldFadeOutAndHide()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");
            control.Alpha = 1f;

            // Act
            tweener.TweenHide(control, 1000, ScaleFuncs.Linear);

            // Assert
            Assert.AreEqual(1f, control.Alpha, Tolerance);
            Assert.IsTrue(control.Visible, "A positive alpha shows the control");

            // Act
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0f, control.Alpha, Tolerance, "The alpha must reach zero");
            Assert.IsFalse(control.Visible, "A zero alpha hides the control");
        }

        /// <summary>
        /// A bouncing alpha must reverse at the end
        /// </summary>
        [TestMethod()]
        public void TweenAlphaBounce_ShouldReverse()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act
            tweener.TweenAlphaBounce(control, 0.2f, 0.8f, 1000, ScaleFuncs.Linear);

            // Act
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0.2f, control.Alpha, Tolerance, "The bounce must return to the start value");
        }

        #endregion

        #region Color tweens

        /// <summary>
        /// Tweening the base color must interpolate every component and force full alpha
        /// </summary>
        [TestMethod()]
        public void TweenBaseColor_ShouldTweenAllComponents()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act
            tweener.TweenBaseColor(control, new Color4(0f, 0f, 0f, 1f), new Color4(1f, 1f, 1f, 1f), 1000, ScaleFuncs.Linear);

            // Assert
            Assert.AreEqual(0f, control.BaseColor.Red, Tolerance, "The color must start at the from value");
            Assert.AreEqual(1f, control.BaseColor.Alpha, Tolerance, "The tweened color must keep full alpha");

            // Act
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0.5f, control.BaseColor.Red, Tolerance);
            Assert.AreEqual(0.5f, control.BaseColor.Green, Tolerance);
            Assert.AreEqual(0.5f, control.BaseColor.Blue, Tolerance);

            // Act
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(1f, control.BaseColor.Red, Tolerance, "The color must reach the to value");
            Assert.AreEqual(1f, control.BaseColor.Green, Tolerance);
            Assert.AreEqual(1f, control.BaseColor.Blue, Tolerance);
        }

        /// <summary>
        /// A bouncing color must reverse at the end
        /// </summary>
        [TestMethod()]
        public void TweenBaseColorBounce_ShouldReverse()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act
            tweener.TweenBaseColorBounce(control, new Color4(0f, 0f, 0f, 1f), new Color4(1f, 1f, 1f, 1f), 1000, ScaleFuncs.Linear);

            // Act
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0f, control.BaseColor.Red, Tolerance, "The bounce must return to the start value");
            Assert.AreEqual(0f, control.BaseColor.Green, Tolerance);
            Assert.AreEqual(0f, control.BaseColor.Blue, Tolerance);
        }

        #endregion

        #region Collection management

        /// <summary>
        /// Clearing a control must remove all of its tasks
        /// </summary>
        [TestMethod()]
        public void ClearTween_ShouldRemoveAllTasksForControl()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act
            tweener.TweenScaleUp(control, 1000, ScaleFuncs.Linear);
            tweener.TweenRotate(control, 1f, 1000, ScaleFuncs.Linear);
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0.5f, control.Scale, Tolerance, "Both tasks must run while registered");
            Assert.AreEqual(0.5f, control.Rotation, Tolerance);

            // Act
            tweener.ClearTween(control);
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0.5f, control.Scale, Tolerance, "Clearing must stop the scale task");
            Assert.AreEqual(0.5f, control.Rotation, Tolerance, "Clearing must stop the rotate task");
        }

        /// <summary>
        /// Clearing the whole collection must remove every registered task
        /// </summary>
        [TestMethod()]
        public void ClearCollection_ShouldRemoveEveryTask()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var first = CreateControl("ctrl");
            var second = CreateControl("ctrl2");

            // Act
            tweener.TweenScaleUp(first, 1000, ScaleFuncs.Linear);
            tweener.TweenRotate(second, 1f, 1000, ScaleFuncs.Linear);
            Drive(manager, 0.5f);

            // Act
            manager.Clear();
            Drive(manager, 0.5f);

            // Assert
            Assert.AreEqual(0.5f, first.Scale, Tolerance, "Clearing the collection must stop the first task");
            Assert.AreEqual(0.5f, second.Rotation, Tolerance, "Clearing the collection must stop the second task");
        }

        /// <summary>
        /// Inactive controls must skip their tasks
        /// </summary>
        [TestMethod()]
        public void InactiveControl_ShouldSkipTasks()
        {
            // Arrange
            var (tweener, manager) = CreateTweener();
            var control = CreateControl("ctrl");

            // Act
            tweener.TweenScaleUp(control, 1000, ScaleFuncs.Linear);
            control.Active = false;

            // Act
            Drive(manager, 1f);

            // Assert
            Assert.AreEqual(0f, control.Scale, Tolerance, "Inactive controls must not tween");
        }

        #endregion

        #region Scene extension

        /// <summary>
        /// Adding the tweener extension without a tween manager must throw
        /// </summary>
        [TestMethod()]
        public void AddUIControlTweener_WithoutTweenManager_ShouldThrow()
        {
            // Act && Assert
            Assert.Throws<EngineException>(() => scene.AddUIControlTweener());
        }

        /// <summary>
        /// The extension must use the scene tween manager and schedule working tweens
        /// </summary>
        [TestMethod()]
        public async Task AddUIControlTweener_ShouldUseSceneTweenManager()
        {
            // Arrange
            await scene.AddComponent(new Tweener(scene, "tweener", "Tween manager"));
            var tweener = scene.AddUIControlTweener();
            Assert.IsNotNull(tweener, "The extension must return a tweener");

            var control = CreateControl("ctrl");

            // Act
            tweener.TweenScaleUp(control, 1000, ScaleFuncs.Linear);
            Drive(scene.Components.First<Tweener>(), 1f);

            // Assert
            Assert.AreEqual(1f, control.Scale, Tolerance, "The scene tweener must drive the control");
        }

        #endregion
    }
}