using Engine;
using Engine.InputMapping;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;

namespace EngineTests.InputMapping
{
    /// <summary>
    /// Tests for the input mapper that loads and queries the key and mouse button bindings
    /// </summary>
    /// <remarks>
    /// The mappings are loaded from descriptions and queried by name, so the tests check the
    /// registered entries, the rejected descriptions and the states forwarded to the entries
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class InputMapperTests
    {
        static Game game;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();
            game ??= new Game("Input mapper unit testing game");
        }

        static InputEntryDescription Key(string name, Keys key) => new(name, key);

        static InputEntryDescription Mouse(string name, MouseButtons btn) => new(name, btn);

        /// <summary>
        /// Loading a mapping must register every key and mouse button entry by its name
        /// </summary>
        [TestMethod()]
        public void LoadMapping_ShouldRegisterTheKeysAndMouseButtons()
        {
            // Arrange
            var mapper = new InputMapper(game);
            var description = new InputMapperDescription
            {
                InputEntries =
                [
                    Key("forward", Keys.W),
                    Key("back", Keys.S),
                    Mouse("fire", MouseButtons.Left),
                ],
            };

            // Act
            var loaded = mapper.LoadMapping(description, out var errorMessage);

            // Assert
            Assert.IsTrue(loaded, "A description with distinct names must load");
            Assert.IsNull(errorMessage, "A loaded mapping must not report an error");
            Assert.AreEqual("W", mapper.Get("forward").ToString(), "The key entry must be registered by its name");
            Assert.AreEqual("S", mapper.Get("back").ToString(), "The key entry must be registered by its name");
            Assert.AreEqual("Mouse Left", mapper.Get("fire").ToString(), "The mouse entry must be registered by its name");
        }

        /// <summary>
        /// A mapping with duplicated entry names must be rejected
        /// </summary>
        [TestMethod()]
        public void LoadMapping_ShouldRejectDuplicatedNames()
        {
            // Arrange
            var mapper = new InputMapper(game);
            var description = new InputMapperDescription
            {
                InputEntries = [Key("forward", Keys.W), Key("forward", Keys.S)],
            };

            // Act
            var loaded = mapper.LoadMapping(description, out var errorMessage);

            // Assert
            Assert.IsFalse(loaded, "Duplicated entry names must be rejected");
            Assert.AreEqual("Entry names must be unique.", errorMessage, "The uniqueness error must be reported");
            Assert.ThrowsExactly<KeyNotFoundException>(() => mapper.Get("forward"), "The rejected entry must not be registered");
        }

        /// <summary>
        /// An entry that is neither a key nor a mouse button must be rejected
        /// </summary>
        [TestMethod()]
        public void LoadMapping_ShouldRejectAnEntryThatIsNotAKeyNorMouseButton()
        {
            // Arrange
            var mapper = new InputMapper(game);
            var description = new InputMapperDescription
            {
                InputEntries = [default],
            };

            // Act
            var loaded = mapper.LoadMapping(description, out var errorMessage);

            // Assert
            Assert.IsFalse(loaded, "An entry without a key nor a mouse button must be rejected");
            Assert.Contains("is not a valid entry", errorMessage,
                $"The entry type error must be reported but the message was '{errorMessage}'");
        }

        /// <summary>
        /// Setting the same key name twice must replace the previous entry
        /// </summary>
        [TestMethod()]
        public void Set_ShouldAddAndReplaceTheKeyEntry()
        {
            // Arrange
            var mapper = new InputMapper(game);

            // Act
            mapper.Set("forward", Keys.W);
            mapper.Set("forward", Keys.S);

            // Assert
            Assert.AreEqual("S", mapper.Get("forward").ToString(), "The last key must replace the previous one");
            Assert.IsFalse(mapper.Pressed("forward"), "The key must not be pressed without any input update");
            Assert.IsTrue(mapper.Released("forward"), "The released state must be the opposite of the pressed one");
            Assert.IsFalse(mapper.JustPressed("forward"), "The key must not be just pressed without any input update");
            Assert.IsFalse(mapper.JustReleased("forward"), "The key must not be just released without any input update");
        }

        /// <summary>
        /// Setting the same mouse button name twice must replace the previous entry
        /// </summary>
        [TestMethod()]
        public void Set_ShouldAddAndReplaceTheMouseButtonEntry()
        {
            // Arrange
            var mapper = new InputMapper(game);

            // Act
            mapper.Set("fire", MouseButtons.Left);
            mapper.Set("fire", MouseButtons.Right);

            // Assert
            Assert.AreEqual("Mouse Right", mapper.Get("fire").ToString(), "The last button must replace the previous one");
            Assert.IsFalse(mapper.Pressed("fire"), "The button must not be pressed without any input update");
            Assert.IsTrue(mapper.Released("fire"), "The released state must be the opposite of the pressed one");
            Assert.IsFalse(mapper.JustPressed("fire"), "The button must not be just pressed without any input update");
            Assert.IsFalse(mapper.JustReleased("fire"), "The button must not be just released without any input update");
        }

        /// <summary>
        /// Querying a name without a mapping must report the missing entry
        /// </summary>
        [TestMethod()]
        public void Get_ShouldThrowForANameWithoutMapping()
        {
            // Arrange
            var mapper = new InputMapper(game);

            // Act && Assert
            Assert.ThrowsExactly<KeyNotFoundException>(() => mapper.Get("unknown"), "A name without mapping must be reported");
            Assert.ThrowsExactly<KeyNotFoundException>(() => mapper.Pressed("unknown"), "A name without mapping must be reported");
            Assert.ThrowsExactly<KeyNotFoundException>(() => mapper.Released("unknown"), "A name without mapping must be reported");
            Assert.ThrowsExactly<KeyNotFoundException>(() => mapper.JustPressed("unknown"), "A name without mapping must be reported");
            Assert.ThrowsExactly<KeyNotFoundException>(() => mapper.JustReleased("unknown"), "A name without mapping must be reported");
        }

        /// <summary>
        /// The description must keep its entries and validate that their names are unique
        /// </summary>
        [TestMethod()]
        public void Description_ShouldKeepTheEntriesAndValidateTheirNames()
        {
            // Arrange
            var description = new InputMapperDescription
            {
                InputEntries = [Key("forward", Keys.W), Mouse("fire", MouseButtons.Left)],
            };

            // Act
            var valid = description.IsValid(out var errorMessage);

            // Assert
            Assert.IsTrue(valid, "Distinct entry names must be valid");
            Assert.IsNull(errorMessage, "A valid description must not report an error");
            Assert.HasCount(2, description.InputEntries, "The entries must be kept as given");
            Assert.AreEqual("forward", description.InputEntries[0].Name, "The entry name must be kept");
            Assert.IsInstanceOfType<Keys>(description.InputEntries[0].InputEntry, "The key entry must be kept as a key");
            Assert.IsInstanceOfType<MouseButtons>(description.InputEntries[1].InputEntry, "The mouse entry must be kept as a button");
        }
    }
}