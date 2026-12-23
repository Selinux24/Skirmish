using Engine;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class LoadTaskResultTests
    {
        [TestMethod]
        public void Completed_True_ReportsCompleted()
        {
            var result = new LoadTaskResult { Completed = true };

            Assert.IsTrue(result.Completed);
            Assert.AreEqual("Completed", result.ToString());
        }

        [TestMethod]
        public void Completed_FalseWithException_ReportsExceptionMessage()
        {
            var result = new LoadTaskResult
            {
                Completed = false,
                Exception = new InvalidOperationException("broken texture"),
            };

            Assert.IsFalse(result.Completed);
            Assert.AreEqual("broken texture", result.ToString());
        }

        [TestMethod]
        public void Completed_FalseWithoutException_ReportsGenericError()
        {
            var result = new LoadTaskResult { Completed = false };

            Assert.AreEqual("Error", result.ToString());
        }

        [TestMethod]
        public void Properties_AreAssignable()
        {
            var exception = new ArgumentException("bad path");
            var result = new LoadTaskResult { Completed = true, Exception = exception };

            Assert.IsTrue(result.Completed);
            Assert.AreSame(exception, result.Exception);
        }

        [TestMethod]
        public void GenericResult_CarriesValueAndInheritedBehavior()
        {
            var result = new LoadTaskResult<int> { Completed = true, Result = 42 };

            Assert.AreEqual(42, result.Result);
            Assert.IsTrue(result.Completed);
            Assert.AreEqual("Completed", result.ToString());
        }

        [TestMethod]
        public void GenericResult_Failed_ReportsExceptionMessage()
        {
            var result = new LoadTaskResult<string>
            {
                Completed = false,
                Exception = new NotSupportedException("unsupported format"),
                Result = null,
            };

            Assert.IsNull(result.Result);
            Assert.AreEqual("unsupported format", result.ToString());
        }
    }
}