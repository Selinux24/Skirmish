using Engine;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Drawing;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the slider control
    /// </summary>
    /// <remarks>
    /// The private press handlers are driven through the real mouse events fired by
    /// the input mock, so only public behavior is exercised
    /// </remarks>
    [TestClass()]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class UISliderTests
    {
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
                input.Setup(i => i.MouseX).Returns(() => mousePosition.X);

                EngineServiceFactory.Register<IInput, MockInputFactory>();

                game = new Game("UISlider testing game");
            }

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a slider and reads its assets
        /// </summary>
        static UISlider CreateSlider(UISliderDescription description)
        {
            var slider = new UISlider(scene, "slider", "Slider");
            slider.ReadAssets(description).GetAwaiter().GetResult();

            return slider;
        }

        /// <summary>
        /// A single range slider must create two bars and one selector
        /// </summary>
        [TestMethod()]
        public void ReadAssets_SingleRange_ShouldCreateChildren()
        {
            // Act
            var slider = CreateSlider(UISliderDescription.Default());

            // Assert
            Assert.HasCount(3, slider.GetChildren(), "Two bars and one selector must be created");
        }

        /// <summary>
        /// A multi range slider must create the bars and selectors
        /// </summary>
        [TestMethod()]
        public void ReadAssets_MultipleRanges_ShouldCreateChildren()
        {
            // Act
            var slider = CreateSlider(UISliderDescription.Default(2));

            // Assert
            Assert.HasCount(5, slider.GetChildren(), "Three bars and two selectors must be created");
        }

        /// <summary>
        /// A zero range count must be rejected
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ZeroRangeCount_ShouldThrow()
        {
            // Arrange
            var description = UISliderDescription.Default(0);

            // Act and assert
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateSlider(description),
                "A zero range count must be rejected");
        }

        /// <summary>
        /// The minimum, maximum and step must round trip
        /// </summary>
        [TestMethod()]
        public void ValueProperties_ShouldRoundTrip()
        {
            // Arrange
            var description = UISliderDescription.Default();
            description.Minimum = 2f;
            description.Maximum = 8f;
            description.Step = 0.5f;
            var slider = CreateSlider(description);

            // Act and assert
            Assert.AreEqual(2f, slider.Minimum, "The minimum must round trip");
            Assert.AreEqual(8f, slider.Maximum, "The maximum must round trip");
            Assert.AreEqual(0.5f, slider.Step, "The step must round trip");
        }

        /// <summary>
        /// Set and get the value must expand and collapse through the range
        /// </summary>
        [TestMethod()]
        public void SetValue_ShouldExpandAndRaise()
        {
            // Arrange
            var slider = CreateSlider(UISliderDescription.Default());
            int raisedIndex = -1;
            float raisedValue = 0f;
            slider.OnValueChanged = (index, value) => { raisedIndex = index; raisedValue = value; };

            // Act
            slider.SetValue(0, 0.5f);

            // Assert
            Assert.AreEqual(0, raisedIndex, "The changed event must raise the selector index");
            Assert.AreEqual(0.5f, raisedValue, 0.001f, "The changed event must raise the expanded value");
            Assert.AreEqual(0.5f, slider.GetValue(0), 0.001f, "The value must round trip");
        }

        /// <summary>
        /// The update must position the selectors and bars
        /// </summary>
        [TestMethod()]
        public void Update_ShouldPositionChildren()
        {
            // Arrange
            var description = UISliderDescription.Default();
            description.Width = 100f;
            var slider = CreateSlider(description);
            slider.Active = true;

            // Act
            slider.Update(default);

            // Assert
            var children = slider.GetChildren();
            Assert.AreEqual(0f, children[0].Left, "The first bar must start at zero");
            Assert.AreEqual(-2.5f, children[2].Top, 0.001f, "The selector must be centered vertically");
        }

        /// <summary>
        /// An inactive slider must not update its children
        /// </summary>
        [TestMethod()]
        public void Update_Inactive_ShouldNotUpdate()
        {
            // Arrange
            var description = UISliderDescription.Default();
            description.Width = 100f;
            var slider = CreateSlider(description);
            slider.Active = false;

            // Act
            slider.Update(default);

            // Assert
            Assert.AreEqual(0f, slider.GetChildren()[2].Left, "The selector must not be positioned");
        }

        /// <summary>
        /// Pressing a bar with the left button must update the range value
        /// </summary>
        [TestMethod()]
        public void BarJustPressed_LeftButton_ShouldUpdateValue()
        {
            // Arrange
            var description = UISliderDescription.Default();
            description.Width = 100f;
            var slider = CreateSlider(description);

            int raisedIndex = -1;
            float raisedValue = 0f;
            slider.OnValueChanged = (index, value) => { raisedIndex = index; raisedValue = value; };

            var bar = slider.GetChildren()[0];

            // Act - a left press over the bar fires the bar just pressed event
            mousePosition = new Point(40, 0);
            mouseButtons = MouseButtons.Left;
            bar.EvaluateEventsEnabledControl(out _);

            // Assert
            Assert.AreEqual(0, raisedIndex, "The press must raise the range index");
            Assert.AreEqual(0.4f, raisedValue, 0.001f, "The value must follow the mouse position");
            Assert.AreEqual(0.4f, slider.GetValue(0), 0.001f, "The stored value must be collapsed");
        }

        /// <summary>
        /// Pressing a bar with another button must be ignored
        /// </summary>
        [TestMethod()]
        public void BarJustPressed_RightButton_ShouldBeIgnored()
        {
            // Arrange
            var description = UISliderDescription.Default();
            description.Width = 100f;
            var slider = CreateSlider(description);

            bool raised = false;
            slider.OnValueChanged = (index, value) => raised = true;

            var bar = slider.GetChildren()[0];

            // Act - a right press must be ignored by the bar handler
            mouseButtons = MouseButtons.Right;
            bar.EvaluateEventsEnabledControl(out _);

            // Assert
            Assert.IsFalse(raised, "A right press must be ignored");
        }

        /// <summary>
        /// Pressing and releasing a selector must drive the update cycle
        /// </summary>
        [TestMethod()]
        public void SelectorPressRelease_ShouldDriveUpdate()
        {
            // Arrange
            var description = UISliderDescription.Default();
            description.Width = 100f;
            var slider = CreateSlider(description);

            int raisedCount = 0;
            slider.OnValueChanged = (index, value) => raisedCount++;

            var selector = slider.GetChildren()[2];

            // Act - the selector press is picked up by the update cycle and the release unpicks it
            mousePosition = new Point(25, 0);
            mouseButtons = MouseButtons.Left;
            selector.EvaluateEventsEnabledControl(out _);

            slider.Update(new UpdateContext { GameTime = game.GameTime });

            mouseButtons = MouseButtons.None;
            selector.EvaluateEventsEnabledControl(out _);

            slider.Update(new UpdateContext { GameTime = game.GameTime });

            // Assert
            Assert.AreEqual(1, raisedCount, "Only the pressed cycle must update the value");
            Assert.AreEqual(0.2f, slider.GetValue(0), 0.001f, "The value must follow the selector drag");
        }
    }
}