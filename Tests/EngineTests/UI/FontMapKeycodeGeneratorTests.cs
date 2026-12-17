using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.UI
{
    /// <summary>
    /// Tests for the font map keycode generator
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FontMapKeycodeGeneratorTests
    {
        public TestContext TestContext { get; set; }

        /// <summary>
        /// The default generator must expose the default keys
        /// </summary>
        [TestMethod()]
        public void Default_ShouldExposeDefaultKeys()
        {
            // Act
            var generator = FontMapKeycodeGenerator.Default();

            // Assert
            Assert.HasCount(FontMapKeycodeGenerator.GetDefaultKeys().Length, generator.Keys, "The default generator must expose all default keys");
        }

        /// <summary>
        /// The default with custom generator must append the custom keys to the defaults
        /// </summary>
        [TestMethod()]
        public void DefaultWithCustom_ShouldAppendCustomKeys()
        {
            // Act
            var generator = FontMapKeycodeGenerator.DefaultWithCustom(['\u00e1', '\u00e9']);

            // Assert
            Assert.HasCount(FontMapKeycodeGenerator.GetDefaultKeys().Length + 2, generator.Keys, "The custom keys must be appended to the defaults");
            Assert.Contains('\u00e1', generator.Keys, "The first custom key must be present");
            Assert.Contains('\u00e9', generator.Keys, "The second custom key must be present");
        }

        /// <summary>
        /// A null or empty custom collection must keep only the default keys
        /// </summary>
        [TestMethod()]
        public void DefaultWithCustom_NullKeys_ShouldKeepDefaults()
        {
            // Act
            var generator = FontMapKeycodeGenerator.DefaultWithCustom(null);

            // Assert
            Assert.HasCount(FontMapKeycodeGenerator.GetDefaultKeys().Length, generator.Keys, "Null custom keys must keep only the defaults");
        }

        /// <summary>
        /// The custom generator must expose exactly the given keys
        /// </summary>
        [TestMethod()]
        public void Custom_ShouldExposeOnlyGivenKeys()
        {
            // Act
            var generator = FontMapKeycodeGenerator.Custom(['x', 'y']);

            // Assert
            Assert.HasCount(2, generator.Keys, "The custom generator must expose only the given keys");
            Assert.Contains('x', generator.Keys, "The first custom key must be present");
            Assert.Contains('y', generator.Keys, "The second custom key must be present");
        }

        /// <summary>
        /// A null custom collection must produce an empty key list
        /// </summary>
        [TestMethod()]
        public void Custom_NullKeys_ShouldProduceEmptyKeys()
        {
            // Act
            var generator = FontMapKeycodeGenerator.Custom(null);

            // Assert
            Assert.IsEmpty(generator.Keys, "Null custom keys must produce an empty list");
        }
    }
}