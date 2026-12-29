using Engine;
using Engine.InputMapping;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.InputMapping
{
    /// <summary>
    /// Tests for the input entries that bind a key or a mouse button to the game input
    /// </summary>
    /// <remarks>
    /// The game input is never updated during the tests, so the bound entries report no pressed
    /// state and the default entry, which has no game nor delegates, reports nothing at all
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class InputEntryTests
    {
        static Game game;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();
            game ??= new Game("Input entry unit testing game");
        }

        /// <summary>
        /// An entry built without a game must report every state as released
        /// </summary>
        [TestMethod()]
        public void AnEntryWithoutGame_ShouldReportNoInput()
        {
            // Arrange && Act
            var keyEntry = new InputEntry(null, Keys.W);
            var mouseEntry = new InputEntry(null, MouseButtons.Left);

            // Assert
            Assert.IsFalse(keyEntry.Pressed, "An entry without game must report its key as not pressed");
            Assert.IsTrue(keyEntry.Released, "An entry without game must report its key as released");
            Assert.IsFalse(keyEntry.JustPressed, "An entry without game must report no just pressed key");
            Assert.IsFalse(keyEntry.JustReleased, "An entry without game must report no just released key");
            Assert.AreEqual("W", keyEntry.ToString(), "The key entry must report its key");
            Assert.AreEqual("Mouse Left", mouseEntry.ToString(), "The mouse entry must report its button");
        }

        /// <summary>
        /// A default entry has no game nor delegates, so it must report nothing
        /// </summary>
        [TestMethod()]
        public void ADefaultEntry_ShouldReportNothing()
        {
            // Arrange
            InputEntry entry = default;

            // Act && Assert
            Assert.IsFalse(entry.Pressed, "A default entry has no pressed function");
            Assert.IsTrue(entry.Released, "A default entry must report its state as released");
            Assert.IsFalse(entry.JustPressed, "A default entry has no just pressed function");
            Assert.IsFalse(entry.JustReleased, "A default entry has no just released function");
            Assert.AreEqual("Unspecified", entry.ToString(), "A default entry has no entry to report");
        }

        /// <summary>
        /// A key entry must follow the state of its key on the game input
        /// </summary>
        [TestMethod()]
        public void AKeyEntry_ShouldFollowTheGameInput()
        {
            // Arrange
            var entry = new InputEntry(game, Keys.W);

            // Act && Assert - the input is never updated, so the key stays released
            Assert.IsFalse(entry.Pressed, "The key must not be pressed without any input update");
            Assert.IsTrue(entry.Released, "The released state must be the opposite of the pressed one");
            Assert.IsFalse(entry.JustPressed, "The key must not be just pressed without any input update");
            Assert.IsFalse(entry.JustReleased, "The key must not be just released without any input update");
            Assert.AreEqual("W", entry.ToString(), "The key entry must report its key");
        }

        /// <summary>
        /// A mouse button entry must follow the state of its button on the game input
        /// </summary>
        [TestMethod()]
        public void AMouseButtonEntry_ShouldFollowTheGameInput()
        {
            // Arrange
            var entry = new InputEntry(game, MouseButtons.Left);

            // Act && Assert - the input is never updated, so the button stays released
            Assert.IsFalse(entry.Pressed, "The button must not be pressed without any input update");
            Assert.IsTrue(entry.Released, "The released state must be the opposite of the pressed one");
            Assert.IsFalse(entry.JustPressed, "The button must not be just pressed without any input update");
            Assert.IsFalse(entry.JustReleased, "The button must not be just released without any input update");
            Assert.AreEqual("Mouse Left", entry.ToString(), "The mouse entry must report its button");
        }
    }
}