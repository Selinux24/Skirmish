using Engine;
using Engine.BuiltIn.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the checkbox control
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UICheckboxTests
    {
        static Game game;
        static Scene scene;
        static Mock<IGameTime> game_time;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("UICheckbox testing game");
            scene = new Scene(game);

            game_time = new Mock<IGameTime>();
            game_time.Setup(t => t.ElapsedSeconds).Returns(0f);

            typeof(Game).GetProperty(nameof(Game.GameTime))!.SetValue(game, game_time.Object);
        }

        /// <summary>
        /// Creates a checkbox and reads its assets
        /// </summary>
        static UICheckbox CreateCheckbox()
        {
            var checkbox = new UICheckbox(scene, "checkbox", "Checkbox");
            checkbox.ReadAssets(UICheckboxDescription.Default()).GetAwaiter().GetResult();

            return checkbox;
        }

        /// <summary>
        /// The checkbox must create the caption and both state sprites
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldCreateChildren()
        {
            // Act
            var checkbox = CreateCheckbox();

            // Assert
            Assert.HasCount(3, checkbox.GetChildren(), "The caption and both state sprites must be created");
            Assert.IsNotNull(checkbox.Caption, "The caption must be created");
        }

        /// <summary>
        /// Setting the checked value must raise the changed event
        /// </summary>
        [TestMethod()]
        public void Checked_SetTrue_ShouldRaiseChanged()
        {
            // Arrange
            var checkbox = CreateCheckbox();
            bool raised = false;
            checkbox.OnValueChanged = value => raised = value;

            // Act
            checkbox.Checked = true;

            // Assert
            Assert.IsTrue(checkbox.Checked, "The checked value must be set");
            Assert.IsTrue(raised, "The changed event must be raised");
        }

        /// <summary>
        /// A cancelled value changing must keep the current value
        /// </summary>
        [TestMethod()]
        public void Checked_Cancelled_ShouldNotChange()
        {
            // Arrange
            var checkbox = CreateCheckbox();
            bool raised = false;
            checkbox.OnValueChanging = _ => true;
            checkbox.OnValueChanged = _ => raised = true;

            // Act
            checkbox.Checked = true;

            // Assert
            Assert.IsFalse(checkbox.Checked, "The checked value must not change");
            Assert.IsFalse(raised, "The changed event must not be raised");
        }

        /// <summary>
        /// Setting the same value must not raise the changed event twice
        /// </summary>
        [TestMethod()]
        public void Checked_SameValue_ShouldRaiseOnce()
        {
            // Arrange
            var checkbox = CreateCheckbox();
            int count = 0;
            checkbox.OnValueChanged = _ => count++;

            // Act
            checkbox.Checked = true;
            checkbox.Checked = true;

            // Assert
            Assert.AreEqual(1, count, "The changed event must be raised once");
        }

        /// <summary>
        /// The update must show the state on sprite when checked
        /// </summary>
        [TestMethod()]
        public void Update_ShouldSyncStateVisibility()
        {
            // Arrange
            var checkbox = CreateCheckbox();
            var stateOn = checkbox.GetChildren().Single(c => c.Name == "checkbox.StateOn");

            // Act
            checkbox.Update(default);
            bool before = stateOn.Visible;
            checkbox.Checked = true;
            checkbox.Update(default);

            // Assert
            Assert.IsFalse(before, "The state on sprite must be hidden while unchecked");
            Assert.IsTrue(stateOn.Visible, "The state on sprite must be visible when checked");
        }
    }
}