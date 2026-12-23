using Engine;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EngineTests
{
    /// <summary>
    /// Tests for the load resource group types
    /// </summary>
    /// <remarks>
    /// Groups run a set of load tasks, report progress and hand the aggregated
    /// task results to an action or function callback when the group ends
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class LoadResourceGroupTests
    {
        const float Tolerance = 1e-3f;

        static Func<Task> Success(int delayMs = 0) => () => Task.Delay(delayMs);

        static Func<Task> Failure(string message) => () => Task.FromException(new InvalidOperationException(message));

        static Func<Task<T>> TaskSuccess<T>(T value) => () => Task.FromResult(value);

        static Func<Task<T>> TaskFailure<T>(string message) => () => Task.FromException<T>(new InvalidOperationException(message));

        [TestMethod]
        public async Task Process_SingleTaskWithoutCallbacks_CompletesSuccessfully()
        {
            var group = LoadResourceGroup.FromTasks(Success(), id: "group-1");

            Assert.AreEqual("group-1", group.Id);

            await group.Process();
            await group.End();
        }

        [TestMethod]
        public async Task Process_WithProgressCallback_ReportsProgressForEveryTask()
        {
            var progresses = new List<LoadResourceProgress>();

            var group = LoadResourceGroup.FromTasks(
                [Success(), Success(5)],
                callback: r => { },
                progressCallback: p => progresses.Add(p),
                id: "group-2");

            await group.Process();

            Assert.HasCount(2, progresses);
            Assert.IsTrue(progresses.All(p => p.Id == "group-2"), "Every progress must carry the group identifier");
            Assert.AreSequenceEqual([0.5f, 1f], [.. progresses.Select(p => p.Progress)], SequenceOrder.InAnyOrder);
        }

        [TestMethod]
        public async Task Process_WithActionCallback_ReceivesEveryTaskResult()
        {
            LoadResourcesResult received = null;

            var group = LoadResourceGroup.FromTasks(
                [Success(), Failure("boom")],
                callback: r => { received = r; },
                id: "group-3");

            await group.Process();
            await group.End();

            Assert.IsNotNull(received, "The action callback must receive the aggregated result");

            var results = received.Results.ToArray();

            Assert.HasCount(2, results);
            Assert.ContainsSingle(r => r.Completed, results);
            Assert.ContainsSingle(r => !r.Completed, results);
            Assert.IsFalse(received.Completed);
        }

        [TestMethod]
        public async Task Process_FailingTask_StoresTaskException()
        {
            LoadResourcesResult received = null;

            var group = LoadResourceGroup.FromTasks([Failure("boom")], callback: r => { received = r; });

            await group.Process();
            await group.End();

            var result = received.Results.Single();

            Assert.IsFalse(result.Completed);
            Assert.IsNotNull(result.Exception);
            Assert.Contains("boom", result.Exception.Message);
        }

        [TestMethod]
        public async Task Process_EmptyTaskList_StoresEmptyResultsAndSkipsProgress()
        {
            int progressCalls = 0;
            LoadResourcesResult received = null;

            var group = LoadResourceGroup.FromTasks(
                [],
                callback: r => { received = r; },
                progressCallback: p => progressCalls++);

            await group.Process();
            await group.End();

            Assert.AreEqual(0, progressCalls, "No task means no progress reporting");
            Assert.IsEmpty(received.Results);
            Assert.IsTrue(received.Completed);
        }

        [TestMethod]
        public async Task End_WithFuncCallback_ReturnsCallbackTask()
        {
            Task<string> marker = Task.FromResult("done");
            LoadResourcesResult seen = null;

            var group = LoadResourceGroup.FromTasks(
                Success(),
                callback: r => { seen = r; return marker; },
                id: "group-4");

            await group.Process();

            Assert.AreEqual<Task>(marker, group.End(), "End must return the callback task");
            Assert.IsNotNull(seen);
        }

        [TestMethod]
        public async Task End_BeforeProcess_PassesNullResultToActionCallback()
        {
            LoadResourcesResult received = new();
            bool actionCalled = false;

            var group = LoadResourceGroup.FromTasks(Success(), callback: r => { received = r; actionCalled = true; });

            await group.End();

            Assert.IsTrue(actionCalled, "The action callback is always invoked on end");
            Assert.IsNull(received, "No processed group has no result yet");
        }

        [TestMethod]
        public void Id_Setter_StoresIdentifier()
        {
            var group = LoadResourceGroup.FromTasks(Success());

            Assert.IsNull(group.Id);

            group.Id = "renamed";

            Assert.AreEqual("renamed", group.Id);
        }

        [TestMethod]
        public async Task Generic_Process_StoresTypedResults()
        {
            LoadResourcesResult<int> received = null;

            var group = LoadResourceGroup<int>.FromTasks(
                [TaskSuccess(1), TaskSuccess(2)],
                callback: r => { received = r; },
                id: "generic-1");

            await group.Process();
            await group.End();

            Assert.IsNotNull(received);

            var results = received.Results.ToArray();

            Assert.HasCount(2, results);
            Assert.AreSequenceEqual([1, 2], [.. results.Select(r => r.Result)], SequenceOrder.InAnyOrder);
            Assert.IsTrue(results.All(r => r.Completed));
        }

        [TestMethod]
        public async Task Generic_Process_FailingTask_StoresDefaultResultAndException()
        {
            LoadResourcesResult<int> received = null;

            var group = LoadResourceGroup<int>.FromTasks(
                [TaskSuccess(7), TaskFailure<int>("boom")],
                callback: r => { received = r; });

            await group.Process();
            await group.End();

            var results = received.Results.ToArray();

            Assert.ContainsSingle(r => r.Completed, results);
            Assert.AreEqual(7, results.Single(r => r.Completed).Result);

            var failed = results.Single(r => !r.Completed);

            Assert.AreEqual(0, failed.Result, "Failed tasks store the default result");
            Assert.IsNotNull(failed.Exception);

            //Base members read the hidden base Results property, which stays null
            Assert.IsTrue(((LoadResourcesResult)received).Completed);
        }

        [TestMethod]
        public async Task Generic_Process_WithProgressCallback_ReportsProgressForEveryTask()
        {
            var progresses = new List<LoadResourceProgress>();

            var group = LoadResourceGroup<int>.FromTasks(
                [TaskSuccess(1), TaskSuccess(2), TaskSuccess(3)],
                callback: r => { },
                progressCallback: p => progresses.Add(p),
                id: "generic-2");

            await group.Process();

            Assert.HasCount(3, progresses);
            Assert.IsTrue(progresses.All(p => p.Id == "generic-2"));
            Assert.AreEqual(1f, progresses.Max(p => p.Progress), Tolerance);
            Assert.AreEqual(1f / 3f, progresses.Min(p => p.Progress), Tolerance);
        }

        [TestMethod]
        public async Task Generic_End_WithFuncCallback_ReturnsCallbackTask()
        {
            Task<bool> marker = Task.FromResult(true);
            LoadResourcesResult<int> seen = null;

            var group = LoadResourceGroup<int>.FromTasks(TaskSuccess(5), callback: r => { seen = r; return marker; });

            await group.Process();

            Assert.AreEqual<Task>(marker, group.End(), "End must return the callback task");
            Assert.AreEqual(5, seen.Results.Single().Result);
        }

        [TestMethod]
        public async Task Generic_End_WithoutCallbacks_CompletesSuccessfully()
        {
            var group = LoadResourceGroup<int>.FromTasks(TaskSuccess(1), id: "generic-3");

            Assert.AreEqual("generic-3", group.Id);

            await group.Process();
            await group.End();
        }

        [TestMethod]
        public async Task FromTasks_SingleTaskWithProgressCallback_ReportsProgress()
        {
            var progresses = new List<LoadResourceProgress>();

            var group = LoadResourceGroup.FromTasks(Success(2), progressCallback: p => progresses.Add(p), id: "group-5");

            await group.Process();

            Assert.HasCount(1, progresses);
            Assert.AreEqual("group-5", progresses[0].Id);
            Assert.AreEqual(1f, progresses[0].Progress, Tolerance);
        }

        [TestMethod]
        public async Task FromTasks_TaskListWithFuncCallback_ReturnsCallbackTask()
        {
            Task<string> marker = Task.FromResult("list");
            LoadResourcesResult seen = null;

            var group = LoadResourceGroup.FromTasks([Success()], callback: r => { seen = r; return marker; });

            await group.Process();

            Assert.AreEqual<Task>(marker, group.End(), "End must return the callback task");
            Assert.IsNotNull(seen);
        }

        [TestMethod]
        public async Task Generic_FromTasks_SingleTaskWithProgressCallback_ReportsProgress()
        {
            var progresses = new List<LoadResourceProgress>();

            var group = LoadResourceGroup<int>.FromTasks(TaskSuccess(3), progressCallback: p => progresses.Add(p), id: "generic-4");

            await group.Process();

            Assert.HasCount(1, progresses);
            Assert.AreEqual("generic-4", progresses[0].Id);
            Assert.AreEqual(1f, progresses[0].Progress, Tolerance);
        }

        [TestMethod]
        public async Task Generic_FromTasks_TaskListWithFuncCallback_ReturnsCallbackTask()
        {
            Task<bool> marker = Task.FromResult(true);
            LoadResourcesResult<int> seen = null;

            var group = LoadResourceGroup<int>.FromTasks([TaskSuccess(9)], callback: r => { seen = r; return marker; });

            await group.Process();

            Assert.AreEqual<Task>(marker, group.End(), "End must return the callback task");
            Assert.AreEqual(9, seen.Results.Single().Result);
        }

        [TestMethod]
        public async Task Generic_FromTasks_SingleTaskWithActionCallback_ReceivesResults()
        {
            LoadResourcesResult<int> received = null;

            var group = LoadResourceGroup<int>.FromTasks(TaskSuccess(4), callback: r => { received = r; }, id: "generic-5");

            await group.Process();
            await group.End();

            Assert.AreEqual("generic-5", group.Id);
            Assert.AreEqual(4, received.Results.Single().Result);
        }
    }
}