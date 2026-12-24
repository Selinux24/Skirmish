using Engine.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests.Common
{
    /// <summary>
    /// Tests for the unordered access view wrapper used by the compute shader state
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class EngineUnorderedAccessViewTests
    {
        /// <summary>
        /// The name must be required
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldThrowWhenTheNameIsNull()
        {
            // Act & Assert
            var exception = Assert.ThrowsExactly<ArgumentNullException>(() => new EngineUnorderedAccessView(null));
            Assert.AreEqual("name", exception.ParamName);
        }
        /// <summary>
        /// A name-only construction must start without an internal view
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldKeepTheNameAndNoResource()
        {
            // Act
            var view = new EngineUnorderedAccessView("TestUAV");

            // Assert
            Assert.AreEqual("TestUAV", view.Name);
            Assert.IsNull(view.GetResource());
            Assert.Contains("TestUAV", view.ToString());

            view.Dispose();
        }
        /// <summary>
        /// Setting a null resource must be rejected
        /// </summary>
        [TestMethod()]
        public void SetResource_ShouldThrowWhenTheViewIsNull()
        {
            // Arrange
            var view = new EngineUnorderedAccessView("TestUAV");

            // Act & Assert
            var exception = Assert.ThrowsExactly<ArgumentNullException>(() => view.SetResource(null));
            Assert.AreEqual("view", exception.ParamName);

            view.Dispose();
        }
        /// <summary>
        /// Disposing without a resource must be harmless
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeHarmlessWithoutAResource()
        {
            // Arrange
            var view = new EngineUnorderedAccessView("TestUAV");

            // Act
            view.Dispose();
            view.Dispose();

            // Assert
            Assert.IsNull(view.GetResource());
            Assert.AreEqual("TestUAV", view.Name);
        }
    }
}