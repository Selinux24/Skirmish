using Engine;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class LoadResourcesResultTests
    {
        static LoadTaskResult Task(bool completed, Exception exception = null)
        {
            return new LoadTaskResult { Completed = completed, Exception = exception };
        }

        [TestMethod]
        public void Completed_NoResults_IsCompleted()
        {
            var result = new LoadResourcesResult { Results = null };

            Assert.IsTrue(result.Completed);
            Assert.AreEqual("Completed", result.ToString());
        }

        [TestMethod]
        public void Completed_AllTasksCompleted_IsCompleted()
        {
            var result = new LoadResourcesResult { Results = [Task(true), Task(true)] };

            Assert.IsTrue(result.Completed);
            Assert.AreEqual("Completed", result.ToString());
        }

        [TestMethod]
        public void Completed_SingleFailedTask_IsNotCompleted()
        {
            var result = new LoadResourcesResult { Results = [Task(true), Task(false, new Exception("missing file"))] };

            Assert.IsFalse(result.Completed);
        }

        [TestMethod]
        public void GetExceptions_NoResults_ReturnsEmptyList()
        {
            var result = new LoadResourcesResult { Results = null };

            Assert.IsEmpty(result.GetExceptions());
        }

        [TestMethod]
        public void GetExceptions_MixedTasks_ReturnsOnlyTaskExceptions()
        {
            var first = new Exception("first failure");
            var second = new Exception("second failure");
            var result = new LoadResourcesResult
            {
                Results = [Task(true), Task(false, first), Task(false, second)],
            };

            var exceptions = result.GetExceptions().ToArray();

            Assert.HasCount(2, exceptions);
            Assert.AreSame(first, exceptions[0]);
            Assert.AreSame(second, exceptions[1]);
        }

        [TestMethod]
        public void GetErrorMessage_NoExceptions_ReturnsEmptyString()
        {
            var result = new LoadResourcesResult { Results = [Task(true)] };

            Assert.AreEqual(string.Empty, result.GetErrorMessage());
        }

        [TestMethod]
        public void GetErrorMessage_WithExceptions_ContainsEveryFailure()
        {
            var result = new LoadResourcesResult
            {
                Results = [Task(false, new Exception("alpha")), Task(false, new Exception("omega"))],
            };

            var message = result.GetErrorMessage();

            Assert.Contains("alpha", message);
            Assert.Contains("omega", message);
            Assert.AreEqual(message, result.ToString());
        }

        [TestMethod]
        public void Flatten_NoExceptions_ReturnsNull()
        {
            var result = new LoadResourcesResult { Results = [Task(true)] };

            Assert.IsNull(result.Flatten());
        }

        [TestMethod]
        public void Flatten_WithExceptions_ReturnsAggregateOfFailures()
        {
            var exception = new InvalidOperationException("nested");
            var result = new LoadResourcesResult { Results = [Task(false, exception)] };

            var aggregate = result.Flatten();

            Assert.IsNotNull(aggregate);
            Assert.HasCount(1, aggregate.InnerExceptions);
            Assert.IsInstanceOfType<InvalidOperationException>(aggregate.InnerExceptions[0]);
        }

        [TestMethod]
        public void ThrowExceptions_NoExceptions_DoesNotThrow()
        {
            var result = new LoadResourcesResult { Results = [Task(true), Task(true)] };

            // MSTest has no DoesNotThrow assertion, so the completed-tasks case is asserted
            // through its observable outcome: the call must complete and record nothing.
            result.ThrowExceptions();

            Assert.IsEmpty(result.GetExceptions());
            Assert.IsNull(result.Flatten());
        }

        [TestMethod]
        public void ThrowExceptions_WithExceptions_ThrowsAggregate()
        {
            var result = new LoadResourcesResult
            {
                Results = [Task(false, new Exception("one")), Task(false, new Exception("two"))],
            };

            Assert.Throws<AggregateException>(() => result.ThrowExceptions());
        }

        [TestMethod]
        public void ThrowExceptions_WithOnlyCancellationExceptions_DoesNotThrow()
        {
            //Cancellation aborts loads of disposed scenes and is not a load error
            var result = new LoadResourcesResult
            {
                Results = [Task(false, new OperationCanceledException()), Task(false, new OperationCanceledException())],
            };

            result.ThrowExceptions();

            Assert.IsFalse(result.Completed);
        }

        [TestMethod]
        public void ThrowExceptions_WithMixedCancellationAndRealExceptions_ThrowsOnlyReal()
        {
            var result = new LoadResourcesResult
            {
                Results = [Task(false, new OperationCanceledException()), Task(false, new Exception("real failure"))],
            };

            var aggregate = Assert.Throws<AggregateException>(() => result.ThrowExceptions());

            Assert.HasCount(1, aggregate.InnerExceptions);
            Assert.Contains("real failure", aggregate.InnerExceptions[0].Message);
        }

        [TestMethod]
        public void GenericResults_TypedList_IsReadableThroughDerivedProperty()
        {
            var result = new LoadResourcesResult<int>
            {
                Results = [new LoadTaskResult<int> { Completed = true, Result = 7 }],
            };

            Assert.HasCount(1, result.Results);
            Assert.AreEqual(7, result.Results.First().Result);
        }

        [TestMethod]
        public void GenericResults_TypedListIsHiddenFromBaseMembers()
        {
            var result = new LoadResourcesResult<string>
            {
                Results = [new LoadTaskResult<string> { Completed = false, Exception = new Exception("bad") }],
            };

            // The derived Results property hides the base one, so base members still see null
            Assert.IsTrue(result.Completed);
            Assert.IsEmpty(result.GetExceptions());
            Assert.AreEqual("Completed", result.ToString());
        }

        [TestMethod]
        public void GenericResults_BaseListDrivesCompletionState()
        {
            var result = new LoadResourcesResult<string>();
            ((LoadResourcesResult)result).Results = [new LoadTaskResult { Completed = false, Exception = new Exception("bad") }];

            Assert.IsFalse(result.Completed);
            Assert.HasCount(1, result.GetExceptions());
        }

        [TestMethod]
        public void Results_IsReassignable()
        {
            var result = new LoadResourcesResult
            {
                Results = [Task(false, new Exception("late"))]
            };

            Assert.IsFalse(result.Completed);

            result.Results = [Task(true)];

            Assert.IsTrue(result.Completed);
            Assert.AreEqual(string.Empty, result.GetErrorMessage());
        }
    }
}