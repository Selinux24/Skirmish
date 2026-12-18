using Engine;
using Engine.BuiltIn.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Drawing;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the text box control
    /// </summary>
    [TestClass()]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class UITextBoxTests
    {
        static Game game;
        static Scene scene;
        static Mock<IInput> input;
        static string strokes;
        static Keys justReleasedKey;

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

            strokes = string.Empty;
            justReleasedKey = Keys.None;

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            if (game == null)
            {
                input = new Mock<IInput>();
                input.Setup(i => i.MouseButtonsState).Returns(MouseButtons.None);
                input.Setup(i => i.MousePosition).Returns(new Point(0, 0));
                input.Setup(i => i.KeyJustReleased(It.Is<Keys>(k => k == justReleasedKey))).Returns(true);
                input.Setup(i => i.GetStrokes()).Returns(() => strokes);

                EngineServiceFactory.Register<IInput, MockInputFactory>();

                game = new Game("UITextBox testing game");
            }

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a text box and reads its assets
        /// </summary>
        static UITextBox CreateBox(UITextBoxDescription description)
        {
            var box = new UITextBox(scene, "box", "Box");
            box.ReadAssets(description).GetAwaiter().GetResult();

            return box;
        }

        /// <summary>
        /// A text box with background must nest the text area inside it
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithBackground_ShouldNestTextArea()
        {
            // Act
            var box = CreateBox(UITextBoxDescription.Default("Hi"));

            // Assert
            Assert.HasCount(1, box.GetChildren(), "The background must be the only child");
            Assert.HasCount(1, box.GetChildren()[0].GetChildren(), "The text area must be nested");
            Assert.AreEqual("Hi", box.Text, "The text must come from the description");
        }

        /// <summary>
        /// A text box without background must create the text area directly
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithoutBackground_ShouldCreateTextArea()
        {
            // Arrange
            var description = UITextBoxDescription.Default("Hi");
            description.Background = null;

            // Act
            var box = CreateBox(description);

            // Assert
            Assert.HasCount(1, box.GetChildren(), "The text area must be the only child");
            Assert.IsInstanceOfType<UITextArea>(box.GetChildren()[0], "The child must be the text area");
        }

        /// <summary>
        /// The description values must be copied to the control
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldCopyDescriptionValues()
        {
            // Arrange
            var description = UITextBoxDescription.Default();
            description.Cursor = '_';
            description.TabSpaces = 8;
            description.Size = 50;
            description.MultiLine = true;

            // Act
            var box = CreateBox(description);

            // Assert
            Assert.AreEqual('_', box.Cursor, "The cursor must be copied");
            Assert.AreEqual(8, box.TabSpaces, "The tab spaces must be copied");
            Assert.AreEqual(50, box.Size, "The size must be copied");
            Assert.IsTrue(box.MultiLine, "The multi line flag must be copied");
        }

        /// <summary>
        /// The text property must round trip
        /// </summary>
        [TestMethod()]
        public void Text_ShouldRoundTrip()
        {
            // Arrange
            var box = CreateBox(UITextBoxDescription.Default());

            // Act
            box.Text = "New text";

            // Assert
            Assert.AreEqual("New text", box.Text, "The text must round trip");
        }

        /// <summary>
        /// The strokes must append to the text and the text area
        /// </summary>
        [TestMethod()]
        public void Update_Strokes_ShouldAppendText()
        {
            // Arrange
            var description = UITextBoxDescription.Default();
            description.Background = null;
            var box = CreateBox(description);
            strokes = "Hi";

            // Act
            box.Update(default);

            // Assert
            Assert.AreEqual("Hi", box.Text, "The strokes must append to the text");
            Assert.AreEqual("Hi", ((UITextArea)box.GetChildren()[0]).Text, "The text area must receive the text");
        }

        /// <summary>
        /// The back key must remove the last character
        /// </summary>
        [TestMethod()]
        public void Update_Back_ShouldRemoveLastCharacter()
        {
            // Arrange
            var box = CreateBox(UITextBoxDescription.Default("abc"));
            justReleasedKey = Keys.Back;

            // Act
            box.Update(default);

            // Assert
            Assert.AreEqual("ab", box.Text, "The last character must be removed");
        }

        /// <summary>
        /// The back key must remove the whole new line string
        /// </summary>
        [TestMethod()]
        public void Update_Back_OnNewLine_ShouldRemoveWholeNewLine()
        {
            // Arrange
            var box = CreateBox(UITextBoxDescription.Default("a" + Environment.NewLine));
            justReleasedKey = Keys.Back;

            // Act
            box.Update(default);

            // Assert
            Assert.AreEqual("a", box.Text, "The whole new line must be removed");
        }

        /// <summary>
        /// The enter key must do nothing on a single line box
        /// </summary>
        [TestMethod()]
        public void Update_Enter_SingleLine_ShouldNotChange()
        {
            // Arrange
            var box = CreateBox(UITextBoxDescription.Default("abc"));
            justReleasedKey = Keys.Enter;

            // Act
            box.Update(default);

            // Assert
            Assert.AreEqual("abc", box.Text, "The text must not change");
        }

        /// <summary>
        /// The enter key must add a new line on a multi line box
        /// </summary>
        [TestMethod()]
        public void Update_Enter_MultiLine_ShouldAddNewLine()
        {
            // Arrange
            var description = UITextBoxDescription.Default("abc");
            description.MultiLine = true;
            var box = CreateBox(description);
            justReleasedKey = Keys.Enter;

            // Act
            box.Update(default);

            // Assert
            Assert.AreEqual("abc" + Environment.NewLine, box.Text, "The new line must be added");
        }

        /// <summary>
        /// The tab key must add the configured spaces
        /// </summary>
        [TestMethod()]
        public void Update_Tab_ShouldAddSpaces()
        {
            // Arrange
            var description = UITextBoxDescription.Default("ab");
            description.TabSpaces = 4;
            var box = CreateBox(description);
            justReleasedKey = Keys.Tab;

            // Act
            box.Update(default);

            // Assert
            Assert.AreEqual("ab    ", box.Text, "The tab spaces must be added");
        }

        /// <summary>
        /// The size limit must reject longer texts
        /// </summary>
        [TestMethod()]
        public void Update_SizeLimit_ShouldRejectText()
        {
            // Arrange
            var description = UITextBoxDescription.Default("ab");
            description.Size = 3;
            var box = CreateBox(description);
            strokes = "cdef";

            // Act
            box.Update(default);

            // Assert
            Assert.AreEqual("ab", box.Text, "The text must not exceed the size limit");
        }

        /// <summary>
        /// Empty strokes must not change the text
        /// </summary>
        [TestMethod()]
        public void Update_EmptyStrokes_ShouldNotChange()
        {
            // Arrange
            var box = CreateBox(UITextBoxDescription.Default("keep"));

            // Act
            box.Update(default);

            // Assert
            Assert.AreEqual("keep", box.Text, "The text must not change");
        }
    }
}