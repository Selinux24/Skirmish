using Engine;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class EngineExceptionTests
    {
        [TestMethod]
        public void DefaultConstructor_IsAnException()
        {
            var exception = new EngineException();

            Assert.IsInstanceOfType<Exception>(exception);
            Assert.IsNull(exception.InnerException);
            Assert.Contains("EngineException", exception.Message, "The default message names the exception type");
        }

        [TestMethod]
        public void MessageConstructor_KeepsMessage()
        {
            var exception = new EngineException("No geometry found in description.");

            Assert.AreEqual("No geometry found in description.", exception.Message);
            Assert.IsNull(exception.InnerException);
        }

        [TestMethod]
        public void MessageAndInnerConstructor_KeepsBoth()
        {
            var inner = new InvalidOperationException("inner");
            var exception = new EngineException("outer", inner);

            Assert.AreEqual("outer", exception.Message);
            Assert.AreSame(inner, exception.InnerException);
        }

        [TestMethod]
        public void ToString_ContainsMessage()
        {
            var exception = new EngineException("broken content");

            Assert.Contains("broken content", exception.ToString());
        }
    }
}