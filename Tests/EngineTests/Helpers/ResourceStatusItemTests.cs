using Engine.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.Helpers
{
    /// <summary>
    /// Tests for the internal resource status item
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ResourceStatusItemTests
    {
        public TestContext TestContext { get; set; }

        /// <summary>
        /// Gets the internal ResourceStatusItem type
        /// </summary>
        private static Type GetItemType()
        {
            return typeof(HelperShaders).Assembly.GetType("Engine.Helpers.ResourceStatusItem");
        }

        /// <summary>
        /// The item must expose its fields and format them in the text representation
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldFormatAllFields()
        {
            // Arrange
            Type itemType = GetItemType();
            Assert.IsNotNull(itemType, "The ResourceStatusItem type must exist");

            object item = Activator.CreateInstance(itemType);

            itemType.GetField("Name").SetValue(item, "texture");
            itemType.GetField("Usage").SetValue(item, 2);
            itemType.GetField("Binding").SetValue(item, 1);
            itemType.GetField("Size").SetValue(item, 1024L);
            itemType.GetField("Elements").SetValue(item, 4u);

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
            Type itemType = GetItemType();
            object item = Activator.CreateInstance(itemType);

            // Act
            string name = (string)itemType.GetField("Name").GetValue(item);
            int usage = (int)itemType.GetField("Usage").GetValue(item);
            long size = (long)itemType.GetField("Size").GetValue(item);

            // Assert
            Assert.IsNull(name, "The default name must be null");
            Assert.AreEqual(0, usage, "The default usage must be zero");
            Assert.AreEqual(0L, size, "The default size must be zero");
        }
    }
}