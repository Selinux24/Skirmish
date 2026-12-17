using Engine;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the slider control
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UISliderTests
    {
        static Game game;
        static Scene scene;
        static Mock<IGameTime> game_time;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("UISlider testing game");
            scene = new Scene(game);

            game_time = new Mock<IGameTime>();
            game_time.Setup(t => t.ElapsedSeconds).Returns(0f);

            typeof(Game).GetProperty(nameof(Game.GameTime))!.SetValue(game, game_time.Object);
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

            var input = new Mock<IInput>();
            input.Setup(i => i.MouseX).Returns(40);
            typeof(Game).GetProperty(nameof(Game.Input))!.SetValue(game, input.Object);

            int raisedIndex = -1;
            float raisedValue = 0f;
            slider.OnValueChanged = (index, value) => { raisedIndex = index; raisedValue = value; };

            var bar = slider.GetChildren()[0];

            // Act
            InvokePrivate(slider, "BarJustPressed", bar, new MouseEventArgs { Buttons = MouseButtons.Left });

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

            // Act
            InvokePrivate(slider, "BarJustPressed", bar, new MouseEventArgs { Buttons = MouseButtons.Right });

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

            var input = new Mock<IInput>();
            input.Setup(i => i.MouseX).Returns(25);
            typeof(Game).GetProperty(nameof(Game.Input))!.SetValue(game, input.Object);

            int raisedCount = 0;
            slider.OnValueChanged = (index, value) => raisedCount++;

            var selector = slider.GetChildren()[2];
            var args = new MouseEventArgs { Buttons = MouseButtons.Left };

            // Act
            InvokePrivate(slider, "SelectorPressed", selector, args);
            slider.Update(new UpdateContext { GameTime = game_time.Object });
            InvokePrivate(slider, "SelectorReleased", selector, args);
            slider.Update(new UpdateContext { GameTime = game_time.Object });

            // Assert
            Assert.AreEqual(1, raisedCount, "Only the pressed cycle must update the value");
            Assert.AreEqual(0.2f, slider.GetValue(0), 0.001f, "The value must follow the selector drag");
        }

        /// <summary>
        /// The range index resolution must handle selectors, bars and the last bar
        /// </summary>
        [TestMethod()]
        public void GetRangeIndex_ShouldResolveAllSprites()
        {
            // Arrange
            var description = UISliderDescription.Default(2);
            description.Width = 100f;
            var slider = CreateSlider(description);
            var children = slider.GetChildren();

            // Act
            int selectorIndex = (int)InvokePrivate(slider, "GetRangeIndex", children[4]);
            int firstBarIndex = (int)InvokePrivate(slider, "GetRangeIndex", children[0]);
            int lastBarIndex = (int)InvokePrivate(slider, "GetRangeIndex", children[2]);

            // Assert
            Assert.AreEqual(1, selectorIndex, "The selector index must be its position");
            Assert.AreEqual(0, firstBarIndex, "The first bar maps to the first range");
            Assert.AreEqual(1, lastBarIndex, "The last bar maps to the previous range");
        }

        /// <summary>
        /// Invokes a private instance method by name
        /// </summary>
        static object InvokePrivate(object instance, string methodName, params object[] args)
        {
            var method = instance.GetType().GetMethod(methodName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, $"The {methodName} method must exist");

            return method.Invoke(instance, args);
        }
    }
}