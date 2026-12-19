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
    /// Tests for the console control
    /// </summary>
    [TestClass()]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class UIConsoleTests
    {
        static Game game;
        static Scene scene;
        static Mock<IInput> input;
        static Mock<IGameTime> game_time;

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

            game_time = new Mock<IGameTime>();
            game_time.Setup(t => t.ElapsedSeconds).Returns(1f);

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            if (game == null)
            {
                input = new Mock<IInput>();
                input.Setup(i => i.MouseButtonsState).Returns(MouseButtons.None);
                input.Setup(i => i.MousePosition).Returns(new Point(0, 0));

                EngineServiceFactory.Register<IInput, MockInputFactory>();

                game = new Game("UIConsole testing game");
            }

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a console and reads its assets
        /// </summary>
        static UIConsole CreateConsole(UIConsoleDescription description)
        {
            var console = new UIConsole(scene, "console", "Console");
            console.ReadAssets(description).GetAwaiter().GetResult();

            return console;
        }

        /// <summary>
        /// A console with background must nest the text area inside it
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithBackground_ShouldNestTextArea()
        {
            // Act
            var console = CreateConsole(UIConsoleDescription.Default());

            // Assert
            Assert.HasCount(1, console.GetChildren(), "The background must be the only child");
            Assert.HasCount(1, console.GetChildren()[0].GetChildren(), "The text area must be nested");
            Assert.AreEqual(10, console.LogLines, "The log lines must start at the small size");
        }

        /// <summary>
        /// A console without background must create the text area directly
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithoutBackground_ShouldCreateTextArea()
        {
            // Arrange
            var description = UIConsoleDescription.Default();
            description.Background = null;

            // Act
            var console = CreateConsole(description);

            // Assert
            Assert.HasCount(1, console.GetChildren(), "The text area must be the only child");
            Assert.IsInstanceOfType<UITextArea>(console.GetChildren()[0], "The child must be the text area");
        }

        /// <summary>
        /// The log lines and update interval must round trip
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var console = CreateConsole(UIConsoleDescription.Default());

            // Act
            console.LogLines = 20;
            console.UpdateInterval = TimeSpan.FromSeconds(2);

            // Assert
            Assert.AreEqual(20, console.LogLines, "The log lines must round trip");
            Assert.AreEqual(TimeSpan.FromSeconds(2), console.UpdateInterval, "The update interval must round trip");
        }

        /// <summary>
        /// The update must show the log text when the interval elapsed
        /// </summary>
        [TestMethod()]
        public void Update_WithLogEntry_ShouldShowText()
        {
            // Arrange
            var console = CreateConsole(UIConsoleDescription.Default());
            var textArea = (UITextArea)console.GetChildren()[0].GetChildren()[0];
            Game.Logger.WriteInformation(game, "Console test entry");

            // Act
            console.Update(new UpdateContext { GameTime = game_time.Object });

            // Assert
            Assert.IsFalse(string.IsNullOrWhiteSpace(textArea.Text), "The log text must be shown");
            Assert.Contains("Console test entry", textArea.Text, "The log entry must appear in the text");
        }

        /// <summary>
        /// An invisible console must not update its text area
        /// </summary>
        [TestMethod()]
        public void Update_Invisible_ShouldNotUpdate()
        {
            // Arrange
            var console = CreateConsole(UIConsoleDescription.Default());
            var textArea = (UITextArea)console.GetChildren()[0].GetChildren()[0];
            console.Visible = false;
            Game.Logger.WriteInformation(game, "Hidden entry");

            // Act
            console.Update(new UpdateContext { GameTime = game_time.Object });

            // Assert
            Assert.IsNull(textArea.Text, "The hidden console must not update the text area");
        }

        /// <summary>
        /// The toggle must cycle between the small and big sizes
        /// </summary>
        [TestMethod()]
        public void Toggle_ShouldCycleSizes()
        {
            // Arrange
            var console = CreateConsole(UIConsoleDescription.Default());
            console.Visible = true;

            // Act
            console.Toggle();
            int bigLines = console.LogLines;
            console.Toggle();
            bool hidden = console.Visible;
            console.Toggle();

            // Assert
            Assert.AreEqual(50, bigLines, "The first toggle must switch to the big size");
            Assert.IsFalse(hidden, "The second toggle must hide the console");
            Assert.IsTrue(console.Visible, "The third toggle must show the console again");
            Assert.AreEqual(10, console.LogLines, "The log lines must return to the small size");
        }
    }
}