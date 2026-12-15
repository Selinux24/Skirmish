using Engine;
using Engine.BuiltIn.UI;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace EngineTests.UI
{
    /// <summary>
    /// Tests for the UIDialog built-in UI control
    /// </summary>
    /// <remarks>
    /// The dialog builds its back panel, text area and buttons from the description flags,
    /// relayouts its children on resize, exposes accept, cancel and close events from the
    /// corresponding button clicks and tracks its active state through ShowDialog and CloseDialog
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIDialogTests
    {
        public TestContext TestContext { get; set; }

        static Game game;
        static Scene scene;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("Unit testing game");
            scene = new Scene(game);
        }

        static UIDialogDescription CreateDescription(UIDialogButtons buttons)
        {
            return new UIDialogDescription()
            {
                Width = 400,
                Height = 300,
                Anchor = Anchors.Center,
                DialogButtons = buttons,
                Background = UIPanelDescription.Default(),
                TextArea = UITextAreaDescription.Default(),
                Buttons = new UIButtonDescription() { Width = 100, Height = 40, TwoStateButton = true },
            };
        }

        static UIButton GetButton(UIDialog dialog, string fieldName)
        {
            var field = typeof(UIDialog).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(field, "UIDialog button field not found: " + fieldName);

            return (UIButton)field.GetValue(dialog);
        }

        static UIPanel GetBackPanel(UIDialog dialog)
        {
            var field = typeof(UIDialog).GetField("backPanel", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(field, "UIDialog back panel field not found");

            return (UIPanel)field.GetValue(dialog);
        }

        static UITextArea GetDialogText(UIDialog dialog)
        {
            var field = typeof(UIDialog).GetField("dialogText", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(field, "UIDialog text area field not found");

            return (UITextArea)field.GetValue(dialog);
        }

        static void ClickButton(UIButton button)
        {
            var fireClick = typeof(UIButton).GetMethod("FireMouseClickEvent", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(fireClick, "UIControl click firing method not found");

            fireClick.Invoke(button, [new Point(20, 20), MouseButtons.Left]);
        }

        /// <summary>
        /// The default button flags must create the accept and cancel buttons with their
        /// captions and lay out the back panel, the dialog text and the buttons
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithDefaultButtons_ShouldCreateAcceptAndCancelButtons()
        {
            // Arrange
            var dialog = await scene.AddComponentUI<UIDialog, UIDialogDescription>("dialog", "Dialog", CreateDescription(UIDialogButtons.Accept | UIDialogButtons.Cancel));

            // Act - ReadAssets builds and lays out the dialog children
            var backPanel = GetBackPanel(dialog);
            var dialogText = GetDialogText(dialog);
            var accept = GetButton(dialog, "butAccept");
            var cancel = GetButton(dialog, "butClose");

            // Assert
            Assert.IsFalse(dialog.DialogActive, "A new dialog must start inactive");
            Assert.IsNotNull(accept, "The accept button must be created");
            Assert.IsNotNull(cancel, "The cancel button must be created");
            Assert.AreEqual("Accept", accept.Caption.Text);
            Assert.AreEqual("Cancel", cancel.Caption.Text);
            Assert.HasCount(1, dialog.GetChildren());
            Assert.HasCount(1, backPanel.GetChildren().OfType<UITextArea>());
            Assert.HasCount(2, backPanel.GetChildren().OfType<UIButton>());

            Assert.AreEqual(0, backPanel.Top);
            Assert.AreEqual(0, backPanel.Left);
            Assert.AreEqual(dialog.Width, backPanel.Width);
            Assert.AreEqual(dialog.Height, backPanel.Height);

            Assert.AreEqual(dialog.Padding.Top, dialogText.Top);
            Assert.AreEqual(dialog.Padding.Left, dialogText.Left);
            Assert.AreEqual(dialog.Width - dialog.Padding.Horizontal, dialogText.Width);
            Assert.AreEqual(dialog.Height - (cancel.Height + 10), dialogText.Height);

            var renderArea = dialog.GetRenderArea(false);

            Assert.AreEqual(renderArea.Height - cancel.Height - dialog.Padding.Top, cancel.Top);
            Assert.AreEqual(renderArea.Width - cancel.Width - dialog.Padding.Left, cancel.Left);
            Assert.AreEqual(renderArea.Height - accept.Height - dialog.Padding.Top, accept.Top);
            Assert.AreEqual(renderArea.Width - accept.Width - dialog.Padding.Left - (cancel.Width + Math.Max(5, (int)dialog.Padding.Left)), accept.Left);
        }

        /// <summary>
        /// With only the cancel flag, the dialog must create a cancel button and no accept button
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithCancelOnly_ShouldCreateCancelButtonWithoutAccept()
        {
            // Arrange
            var dialog = await scene.AddComponentUI<UIDialog, UIDialogDescription>("dialog", "Dialog", CreateDescription(UIDialogButtons.Cancel));

            // Act
            var accept = GetButton(dialog, "butAccept");
            var cancel = GetButton(dialog, "butClose");
            var backPanel = GetBackPanel(dialog);

            // Assert
            Assert.IsNull(accept, "No accept button must exist without the Accept flag");
            Assert.IsNotNull(cancel, "The cancel button must be created");
            Assert.AreEqual("Cancel", cancel.Caption.Text);
            Assert.HasCount(1, backPanel.GetChildren().OfType<UIButton>());
        }

        /// <summary>
        /// With only the close flag, the dialog must create a close button and no accept button
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithCloseOnly_ShouldCreateCloseButtonWithoutAccept()
        {
            // Arrange
            var dialog = await scene.AddComponentUI<UIDialog, UIDialogDescription>("dialog", "Dialog", CreateDescription(UIDialogButtons.Close));

            // Act
            var accept = GetButton(dialog, "butAccept");
            var close = GetButton(dialog, "butClose");
            var backPanel = GetBackPanel(dialog);

            // Assert
            Assert.IsNull(accept, "No accept button must exist without the Accept flag");
            Assert.IsNotNull(close, "The close button must be created");
            Assert.AreEqual("Close", close.Caption.Text);
            Assert.HasCount(1, backPanel.GetChildren().OfType<UIButton>());
        }

        /// <summary>
        /// With no button flags, the dialog must keep only the back panel and the text area
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithNoButtons_ShouldCreateOnlyBackPanelAndText()
        {
            // Arrange
            var dialog = await scene.AddComponentUI<UIDialog, UIDialogDescription>("dialog", "Dialog", CreateDescription(UIDialogButtons.None));

            // Act
            var accept = GetButton(dialog, "butAccept");
            var cancel = GetButton(dialog, "butClose");
            var backPanel = GetBackPanel(dialog);
            var dialogText = GetDialogText(dialog);

            // Assert
            Assert.IsNull(accept, "No accept button must exist without any button flag");
            Assert.IsNull(cancel, "No close or cancel button must exist without any button flag");
            Assert.HasCount(1, dialog.GetChildren());
            Assert.IsEmpty(backPanel.GetChildren().OfType<UIButton>());
            Assert.AreEqual(dialog.Height, dialogText.Height, "Without buttons the text area must keep the full dialog height");
        }

        /// <summary>
        /// Resizing must fire the resize handler and relayout the children with the new size
        /// </summary>
        [TestMethod()]
        public async Task Resize_ShouldFireResizeHandlerAndRelayoutChildren()
        {
            // Arrange
            var dialog = await scene.AddComponentUI<UIDialog, UIDialogDescription>("dialog", "Dialog", CreateDescription(UIDialogButtons.Accept | UIDialogButtons.Cancel));

            int resizeCount = 0;
            dialog.OnResizeHandler += (sender, args) => resizeCount++;

            // Act
            dialog.Width = 600;
            dialog.Height = 400;
            dialog.Resize();

            // Assert
            Assert.AreEqual(1, resizeCount, "Resize must fire the resize handler exactly once");

            var backPanel = GetBackPanel(dialog);
            var dialogText = GetDialogText(dialog);
            var accept = GetButton(dialog, "butAccept");
            var cancel = GetButton(dialog, "butClose");

            Assert.AreEqual(600, backPanel.Width);
            Assert.AreEqual(400, backPanel.Height);
            Assert.AreEqual(dialog.Width - dialog.Padding.Horizontal, dialogText.Width);
            Assert.AreEqual(dialog.Height - (cancel.Height + 10), dialogText.Height);

            var renderArea = dialog.GetRenderArea(false);

            Assert.AreEqual(renderArea.Height - cancel.Height - dialog.Padding.Top, cancel.Top);
            Assert.AreEqual(renderArea.Width - cancel.Width - dialog.Padding.Left, cancel.Left);
            Assert.AreEqual(renderArea.Width - accept.Width - dialog.Padding.Left - (cancel.Width + Math.Max(5, (int)dialog.Padding.Left)), accept.Left);
        }

        /// <summary>
        /// Showing the dialog must set its text, run the action and activate it
        /// </summary>
        [TestMethod()]
        public async Task ShowDialog_ShouldSetTextActivateDialogAndRunAction()
        {
            // Arrange
            var dialog = await scene.AddComponentUI<UIDialog, UIDialogDescription>("dialog", "Dialog", CreateDescription(UIDialogButtons.Accept | UIDialogButtons.Cancel));
            var dialogText = GetDialogText(dialog);

            int actionCount = 0;

            // Act
            dialog.ShowDialog("Game over", () => actionCount++);

            // Assert
            Assert.AreEqual("Game over", dialogText.Text);
            Assert.AreEqual(1, actionCount, "The show action must run exactly once");
            Assert.IsTrue(dialog.DialogActive, "The dialog must be active after showing");
        }

        /// <summary>
        /// Showing the dialog without an action must just set the text and activate it
        /// </summary>
        [TestMethod()]
        public async Task ShowDialog_WithoutAction_ShouldActivateWithoutFailure()
        {
            // Arrange
            var dialog = await scene.AddComponentUI<UIDialog, UIDialogDescription>("dialog", "Dialog", CreateDescription(UIDialogButtons.None));
            var dialogText = GetDialogText(dialog);

            // Act
            dialog.ShowDialog("Paused");

            // Assert
            Assert.AreEqual("Paused", dialogText.Text);
            Assert.IsTrue(dialog.DialogActive, "The dialog must be active after showing");
        }

        /// <summary>
        /// Closing the dialog must run the action and deactivate it
        /// </summary>
        [TestMethod()]
        public async Task CloseDialog_ShouldDeactivateDialogAndRunAction()
        {
            // Arrange
            var dialog = await scene.AddComponentUI<UIDialog, UIDialogDescription>("dialog", "Dialog", CreateDescription(UIDialogButtons.None));

            dialog.ShowDialog("Hello");

            int actionCount = 0;

            // Act
            dialog.CloseDialog(() => actionCount++);

            // Assert
            Assert.AreEqual(1, actionCount, "The close action must run exactly once");
            Assert.IsFalse(dialog.DialogActive, "The dialog must be inactive after closing");
        }

        /// <summary>
        /// Closing the dialog without an action must just deactivate it
        /// </summary>
        [TestMethod()]
        public async Task CloseDialog_WithoutAction_ShouldDeactivateWithoutFailure()
        {
            // Arrange
            var dialog = await scene.AddComponentUI<UIDialog, UIDialogDescription>("dialog", "Dialog", CreateDescription(UIDialogButtons.None));

            dialog.ShowDialog("Hello");

            // Act
            dialog.CloseDialog();

            // Assert
            Assert.IsFalse(dialog.DialogActive, "The dialog must be inactive after closing");
        }

        /// <summary>
        /// Clicking the accept button must fire only the accept handler
        /// </summary>
        [TestMethod()]
        public async Task AcceptButtonClick_ShouldFireOnlyAcceptHandler()
        {
            // Arrange
            var dialog = await scene.AddComponentUI<UIDialog, UIDialogDescription>("dialog", "Dialog", CreateDescription(UIDialogButtons.Accept | UIDialogButtons.Cancel));

            int acceptCount = 0;
            int cancelCount = 0;
            int closeCount = 0;

            dialog.OnAcceptHandler += (sender, args) => acceptCount++;
            dialog.OnCancelHandler += (sender, args) => cancelCount++;
            dialog.OnCloseHandler += (sender, args) => closeCount++;

            // Act
            ClickButton(GetButton(dialog, "butAccept"));

            // Assert
            Assert.AreEqual(1, acceptCount, "The accept handler must fire from the accept button click");
            Assert.AreEqual(0, cancelCount, "The cancel handler must not fire from the accept button");
            Assert.AreEqual(0, closeCount, "The close handler must not fire from the accept button");
        }

        /// <summary>
        /// Clicking the cancel button must fire only the cancel handler
        /// </summary>
        [TestMethod()]
        public async Task CancelButtonClick_ShouldFireOnlyCancelHandler()
        {
            // Arrange
            var dialog = await scene.AddComponentUI<UIDialog, UIDialogDescription>("dialog", "Dialog", CreateDescription(UIDialogButtons.Accept | UIDialogButtons.Cancel));

            int acceptCount = 0;
            int cancelCount = 0;
            int closeCount = 0;

            dialog.OnAcceptHandler += (sender, args) => acceptCount++;
            dialog.OnCancelHandler += (sender, args) => cancelCount++;
            dialog.OnCloseHandler += (sender, args) => closeCount++;

            // Act
            ClickButton(GetButton(dialog, "butClose"));

            // Assert
            Assert.AreEqual(1, cancelCount, "The cancel handler must fire from the cancel button click");
            Assert.AreEqual(0, acceptCount, "The accept handler must not fire from the cancel button");
            Assert.AreEqual(0, closeCount, "The close handler must not fire from the cancel button");
        }

        /// <summary>
        /// Clicking the close button must fire only the close handler
        /// </summary>
        [TestMethod()]
        public async Task CloseButtonClick_ShouldFireOnlyCloseHandler()
        {
            // Arrange
            var dialog = await scene.AddComponentUI<UIDialog, UIDialogDescription>("dialog", "Dialog", CreateDescription(UIDialogButtons.Close));

            int acceptCount = 0;
            int cancelCount = 0;
            int closeCount = 0;

            dialog.OnAcceptHandler += (sender, args) => acceptCount++;
            dialog.OnCancelHandler += (sender, args) => cancelCount++;
            dialog.OnCloseHandler += (sender, args) => closeCount++;

            // Act
            ClickButton(GetButton(dialog, "butClose"));

            // Assert
            Assert.AreEqual(1, closeCount, "The close handler must fire from the close button click");
            Assert.AreEqual(0, acceptCount, "The accept handler must not fire from the close button");
            Assert.AreEqual(0, cancelCount, "The cancel handler must not fire from the close button");
        }
    }
}

