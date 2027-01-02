using Engine.Mathematics;
using Engine.PathFinding;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.PathFindingTests
{
    /// <summary>
    /// Tests for the cancellation token threading through the path finding asynchronous API
    /// </summary>
    /// <remarks>
    /// Every asynchronous entry point must forward the caller token down to the input and to the graph,
    /// so that a cancelled scene abandons the work instead of computing paths over disposed geometry.
    /// </remarks>
    [TestClass()]
    public class CancellationTokenPropagationTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        static (PathFinderDescription description, TestPathFinderInput input, FakeGraph graph) CreateDescription()
        {
            var graph = new FakeGraph();
            var input = new TestPathFinderInput
            {
                Graph = graph
            };

            return (new PathFinderDescription(new TestSettings(), input, [new TestAgentType()]), input, graph);
        }

        /// <summary>
        /// The description must forward the caller token to every asynchronous input method
        /// </summary>
        [TestMethod()]
        public async Task Description_AsyncMethods_ShouldForwardCancellationToken()
        {
            // Arrange
            var (description, input, graph) = CreateDescription();
            using var source = new CancellationTokenSource();

            // Act
            await description.BuildAsync(null, source.Token);
            Assert.AreEqual(source.Token, input.LastCancellationToken, "BuildAsync must forward the token");

            await description.RefreshAsync(source.Token);
            Assert.AreEqual(source.Token, input.LastCancellationToken, "RefreshAsync must forward the token");

            await description.GetHashAsync(source.Token);
            Assert.AreEqual(source.Token, input.LastCancellationToken, "GetHashAsync must forward the token");

            await description.LoadAsync("graph.bin", null, source.Token);
            Assert.AreEqual(source.Token, input.LastCancellationToken, "LoadAsync must forward the token");

            await description.SaveAsync("graph.bin", graph, source.Token);
            Assert.AreEqual(source.Token, input.LastCancellationToken, "SaveAsync must forward the token");
        }

        /// <summary>
        /// The short overloads must forward the caller token untouched as well
        /// </summary>
        [TestMethod()]
        public async Task Description_ShortOverloads_ShouldForwardCancellationToken()
        {
            // Arrange
            var (description, input, graph) = CreateDescription();
            using var source = new CancellationTokenSource();

            // Act
            await description.BuildAsync(source.Token);
            Assert.AreEqual(source.Token, input.LastCancellationToken, "BuildAsync must forward the token");

            await description.RefreshAsync(source.Token);
            Assert.AreEqual(source.Token, input.LastCancellationToken, "RefreshAsync must forward the token");

            await description.GetHashAsync(source.Token);
            Assert.AreEqual(source.Token, input.LastCancellationToken, "GetHashAsync must forward the token");

            await description.LoadAsync("graph.bin", source.Token);
            Assert.AreEqual(source.Token, input.LastCancellationToken, "LoadAsync must forward the token");

            await description.SaveAsync("graph.bin", graph, source.Token);
            Assert.AreEqual(source.Token, input.LastCancellationToken, "SaveAsync must forward the token");
        }

        /// <summary>
        /// Reading the input triangles must be cancellable
        /// </summary>
        [TestMethod()]
        public async Task Input_GetTrianglesAsync_WithCancelledToken_ShouldBeCancelled()
        {
            // Arrange
            var input = new TestPathFinderInput(() =>
            [
                new Triangle(Vector3.Zero, Vector3.UnitX, Vector3.UnitZ),
            ]);
            using var source = new CancellationTokenSource();
            source.Cancel();

            // Act
            var task = input.GetTrianglesAsync(null, source.Token);
            var cancelled = false;

            // Assert
            try
            {
                await task;
                Assert.Fail("Should have thrown OperationCanceledException");
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
            }

            Assert.IsTrue(cancelled, "A cancelled token must cancel the triangle read");
            Assert.IsTrue(task.IsCanceled || task.IsFaulted, "The cancelled read must not complete successfully");
        }

        /// <summary>
        /// The graph must receive the caller token on the asynchronous path finding
        /// </summary>
        [TestMethod()]
        public async Task Graph_FindPathAsync_ShouldForwardCancellationToken()
        {
            // Arrange
            var graph = new FakeGraph();
            using var source = new CancellationTokenSource();

            // Act
            await graph.FindPathAsync(new TestAgentType(), Vector3.Zero, Vector3.UnitX, source.Token);

            // Assert
            Assert.AreEqual(source.Token, graph.LastCancellationToken, "FindPathAsync must forward the token");
        }

        /// <summary>
        /// The walkable scene must tie its asynchronous API to the scene lifetime token
        /// </summary>
        [TestMethod()]
        public async Task WalkableScene_AsyncApi_ShouldUseSceneToken()
        {
            // Arrange
            var scene = new TestWalkableScene(null);
            var graph = new FakeGraph();
            var input = new TestPathFinderInput
            {
                Graph = graph
            };
            var agent = new TestAgentType();

            scene.Description = new PathFinderDescription(new TestSettings(), input, [agent]);

            // Act
            await scene.UpdateNavigationGraphAsync();
            var buildToken = input.LastCancellationToken;

            await scene.FindPathAsync(agent, Vector3.Zero, Vector3.UnitX);
            var pathToken = graph.LastCancellationToken;

            // Assert
            Assert.AreEqual(scene.CancellationToken, buildToken, "The graph build must use the scene token");
            Assert.AreEqual(scene.CancellationToken, pathToken, "The path finding must use the scene token");
        }

        /// <summary>
        /// The walkable scene graph refresh must use the scene token
        /// </summary>
        [TestMethod()]
        public async Task WalkableScene_UpdateGraphAsync_ShouldUseSceneToken()
        {
            // Arrange
            var scene = new TestWalkableScene(null);
            var input = new TestPathFinderInput
            {
                Graph = new FakeGraph()
            };

            scene.Description = new PathFinderDescription(new TestSettings(), input, [new TestAgentType()]);

            // Act
            await scene.UpdateGraphAsync(Vector3.Zero);

            // Assert
            Assert.AreEqual(scene.CancellationToken, input.LastCancellationToken, "The geometry refresh must use the scene token");
        }
    }
}