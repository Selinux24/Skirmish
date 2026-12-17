using Engine.BuiltIn.UI;
using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the UI dialog description
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIDialogDescriptionTests
    {
        public TestContext TestContext { get; set; }

        /// <summary>
        /// The default dialog must expose the standard defaults
        /// </summary>
        [TestMethod()]
        public void Default_ShouldExposeStandardDefaults()
        {
            // Act
            var description = UIDialogDescription.Default(400f, 300f);

            // Assert
            Assert.AreEqual(400f, description.Width, "The width must be the given one");
            Assert.AreEqual(300f, description.Height, "The height must be the given one");
            Assert.AreEqual(Anchors.Center, description.Anchor, "The dialog must be centered by default");
            Assert.IsNotNull(description.Background, "The background description must be created");
            Assert.IsNotNull(description.TextArea, "The text area description must be created");
            Assert.IsNotNull(description.Buttons, "The buttons description must be created");
            Assert.AreEqual(UIDialogButtons.Accept | UIDialogButtons.Cancel, description.DialogButtons, "Accept and cancel buttons must be enabled by default");
            Assert.AreEqual(Anchors.Bottom | Anchors.Right, description.ButtonsAnchor, "The buttons must be anchored to the bottom right by default");
        }

        /// <summary>
        /// A new dialog must expose the field defaults
        /// </summary>
        [TestMethod()]
        public void NewDialog_ShouldExposeFieldDefaults()
        {
            // Act
            var description = new UIDialogDescription();

            // Assert
            Assert.IsNotNull(description.Background, "The background must have a default value");
            Assert.IsNotNull(description.TextArea, "The text area must have a default value");
            Assert.IsNotNull(description.Buttons, "The buttons must have a default value");
            Assert.AreEqual(UIDialogButtons.Accept | UIDialogButtons.Cancel, description.DialogButtons, "The dialog buttons must default to accept and cancel");
            Assert.AreEqual(Anchors.Bottom | Anchors.Right, description.ButtonsAnchor, "The buttons anchor must default to bottom right");
        }

        /// <summary>
        /// The dialog buttons flags must combine
        /// </summary>
        [TestMethod()]
        public void DialogButtons_ShouldCombineFlags()
        {
            // Arrange
            var description = new UIDialogDescription() { DialogButtons = UIDialogButtons.Accept | UIDialogButtons.Close };

            // Act and assert
            Assert.IsTrue(description.DialogButtons.HasFlag(UIDialogButtons.Accept), "The accept flag must be set");
            Assert.IsTrue(description.DialogButtons.HasFlag(UIDialogButtons.Close), "The close flag must be set");
            Assert.IsFalse(description.DialogButtons.HasFlag(UIDialogButtons.Cancel), "The cancel flag must not be set");
        }
    }
}