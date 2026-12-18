using Engine.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.Helpers
{
    /// <summary>
    /// Tests for the internal resource status item
    /// </summary>
    /// <remarks>
    /// The item type is internal to the engine, so the tests use the internal visibility
    /// granted to the test project
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ResourceStatusItemTests
    {
        public TestContext TestContext { get; set; }

        /// <summary>
        /// The item must expose its fields and format them in the text representation
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldFormatAllFields()
        {
            // Arrange
            var item = new ResourceStatusItem
            {
                Name = "texture",
                Usage = 2,
                Binding = 1,
                Size = 1024L,
                Elements = 4u,
            };

            // Act
            string text = item.ToString();

            // Assert
            Assert.AreEqual("texture --> Usage 2; Binding 1; Size 1024; Elements 4", text, "The text representation must include all the field values");
        }

        /// <summary>
        /// The default item must hold zeroed values
        /// </summary>
        [TestMethod()]
        public void NewItem_ShouldHoldDefaultValues()
        {
            // Arrange
            var item = new ResourceStatusItem();

            // Act
            string name = item.Name;
            int usage = item.Usage;
            long size = item.Size;

            // Assert
            Assert.IsNull(name, "The default name must be null");
            Assert.AreEqual(0, usage, "The default usage must be zero");
            Assert.AreEqual(0L, size, "The default size must be zero");
        }
    }
}