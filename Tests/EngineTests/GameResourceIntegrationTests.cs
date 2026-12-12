using Engine;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Threading.Tasks;

namespace EngineTests
{
    /// <summary>
    /// Tests for the deferred resource integration cycle of the game
    /// </summary>
    /// <remarks>
    /// Processed resource groups must be deferred to the main thread: both buffer creation and
    /// resource creation are enqueued as pending work instead of being executed on the
    /// background integration thread (creating GPU resources there races with the drawing thread)
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class GameResourceIntegrationTests
    {
        public TestContext TestContext { get; set; }

        static Game game;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("Unit testing game");
        }

        static ConcurrentQueue<ILoadResourceGroup> GetResourceRequests()
        {
            var field = typeof(Game).GetField("resourceRequests", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(field, "Game resource requests queue not found");

            return (ConcurrentQueue<ILoadResourceGroup>)field.GetValue(game);
        }

        static ConcurrentQueue<string> GetPendingQueue(string fieldName)
        {
            var field = typeof(Game).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(field, $"Game {fieldName} queue not found");

            return (ConcurrentQueue<string>)field.GetValue(game);
        }
        /// <summary>
        /// Running the integration cycle with a queued group must defer its buffer and resource
        /// creation to the main thread instead of processing them inline
        /// </summary>
        [TestMethod()]
        public void IntegrateResourcesAsync_WithQueuedGroup_ShouldDequeueAndDeferWork()
        {
            var group = new StubLoadResourceGroup("DeferredIntegrationGroup");

            GetResourceRequests().Enqueue(group);

            var method = typeof(Game).GetMethod("IntegrateResourcesAsync", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(method, "Game integration method not found");

            var task = (Task<System.Collections.Generic.List<ILoadResourceGroup>>)method.Invoke(game, null);

            var integratedGroups = task.GetAwaiter().GetResult();

            Assert.HasCount(1, integratedGroups);
            Assert.AreSame(group, integratedGroups[0]);

            Assert.IsTrue(GetPendingQueue("pendingBufferCreation").TryDequeue(out var pendingBufferId));
            Assert.AreEqual("DeferredIntegrationGroup", pendingBufferId);

            Assert.IsTrue(GetPendingQueue("pendingResourceCreation").TryDequeue(out var pendingResourceId));
            Assert.AreEqual("DeferredIntegrationGroup", pendingResourceId);
        }
        /// <summary>
        /// Running the integration cycle without queued groups must be a no-op
        /// </summary>
        [TestMethod()]
        public void IntegrateResourcesAsync_WithoutQueuedGroups_ShouldBeNoOp()
        {
            var method = typeof(Game).GetMethod("IntegrateResourcesAsync", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(method, "Game integration method not found");

            var task = (Task<System.Collections.Generic.List<ILoadResourceGroup>>)method.Invoke(game, null);

            var integratedGroups = task.GetAwaiter().GetResult();

            Assert.IsEmpty(integratedGroups);
            Assert.IsFalse(GetPendingQueue("pendingBufferCreation").TryDequeue(out _));
            Assert.IsFalse(GetPendingQueue("pendingResourceCreation").TryDequeue(out _));
        }
    }

    /// <summary>
    /// Resource group stub that completes synchronously without loading any content
    /// </summary>
    class StubLoadResourceGroup(string id) : ILoadResourceGroup
    {
        public string Id { get; set; } = id;

        public Task Process() => Task.CompletedTask;

        public Task End() => Task.CompletedTask;
    }
}