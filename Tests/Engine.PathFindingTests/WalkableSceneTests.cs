using Engine.Mathematics;
using Engine.PathFinding;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Engine.PathFindingTests
{
    /// <summary>
    /// Tests for WalkableScene
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class WalkableSceneTests
    {
        TestWalkableScene scene;
        FakeGraph graph;
        TestPathFinderInput input;
        TestAgentType agent;

        [TestInitialize()]
        public void Setup()
        {
            scene = new TestWalkableScene(null);
            graph = new FakeGraph();
            input = new TestPathFinderInput
            {
                Graph = graph
            };
            agent = new TestAgentType();

            scene.Description = new PathFinderDescription(new TestSettings(), input, [agent]);
        }

        void AddGround(string id = "ground")
        {
            scene.Components.AddComponent(new FakeGround(scene, id), SceneObjectUsages.Ground, 0);
        }

        [TestMethod()]
        public void UpdateNavigationGraphWithoutDescription()
        {
            scene.Description = null;

            bool result = false;
            scene.UpdateNavigationGraph(ok => result = ok);

            Assert.IsFalse(result);

            result = true;
            scene.UpdateNavigationGraphAsync(ok => result = ok).Wait(TestContext.CancellationToken);

            Assert.IsFalse(result);
        }

        [TestMethod()]
        public async Task UpdateNavigationGraphWithDescription()
        {
            bool result = false;
            scene.UpdateNavigationGraph(ok => result = ok);

            Assert.IsTrue(result);
            Assert.AreEqual(1, input.CreateGraphCalls);
            Assert.IsFalse(scene.IsWalkable(agent, new Vector3(1f, 0f, 0f), 1f, out _));
        }

        [TestMethod()]
        public async Task UpdateNavigationGraphAsyncWithDescription()
        {
            bool result = false;
            await scene.UpdateNavigationGraphAsync(ok => result = ok);

            Assert.IsTrue(result);
            Assert.AreEqual(1, input.CreateGraphAsyncCalls);
        }

        [TestMethod()]
        public void UpdateNavigationGraphDisposesPreviousGraph()
        {
            var first = new FakeGraph
            {
                Initialized = true
            };
            input.Graph = first;

            scene.UpdateNavigationGraph();
            Assert.IsFalse(first.Disposed);

            var second = new FakeGraph();
            input.Graph = second;
            scene.UpdateNavigationGraph();

            Assert.IsTrue(first.Disposed);
            Assert.IsFalse(second.Disposed);
        }

        [TestMethod()]
        public async Task EnqueueNavigationGraphUpdateCompletes()
        {
            var tcs = new TaskCompletionSource<bool>();

            scene.EnqueueNavigationGraphUpdate(ok => tcs.TrySetResult(ok));

            Assert.IsTrue(await tcs.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.CancellationToken));
        }

        [TestMethod()]
        public void FindPathWithoutGraph()
        {
            scene.Description = null;

            Assert.IsNull(scene.FindPath(agent, new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f)));
            Assert.IsNull(scene.FindPathAsync(agent, new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f)).Result);
        }

        [TestMethod()]
        public void FindPathWithUninitializedGraph()
        {
            graph.Initialized = false;
            scene.UpdateNavigationGraph();

            Assert.IsNull(scene.FindPath(agent, new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f)));
            Assert.IsNull(scene.FindPathAsync(agent, new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f)).Result);
        }

        [TestMethod()]
        public void FindPathReturnsNullForShortPath()
        {
            graph.PathResolver = (_, _, _) => [new Vector3(0f, 0f, 0f)];
            scene.UpdateNavigationGraph();

            Assert.IsNull(scene.FindPath(agent, new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f)));
        }

        [TestMethod()]
        public async Task FindPathAsyncReturnsNullForShortPath()
        {
            graph.PathResolver = (_, _, _) => [new Vector3(0f, 0f, 0f)];
            await scene.UpdateNavigationGraphAsync();

            PathFindingPath path = await scene.FindPathAsync(agent, new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f));

            Assert.IsNull(path);
        }

        [TestMethod()]
        public void FindPathBuildsPath()
        {
            graph.PathResolver = (_, _, _) => [new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f)];
            scene.UpdateNavigationGraph();

            PathFindingPath path = scene.FindPath(agent, new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f));

            Assert.IsNotNull(path);
            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(Vector3.Up, path.GetNormals()[0]);
            Assert.AreEqual(new Vector3(2f, 0f, 0f), path.GetPositions()[1]);
        }

        [TestMethod()]
        public async Task FindPathAsyncBuildsPath()
        {
            graph.PathResolver = (_, _, _) => [new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f)];
            await scene.UpdateNavigationGraphAsync();

            PathFindingPath path = await scene.FindPathAsync(agent, new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f));

            Assert.IsNotNull(path);
            Assert.AreEqual(2, path.Count);
        }

        [TestMethod()]
        public void FindPathUsingGround()
        {
            AddGround();
            graph.PathResolver = (_, _, _) => [new Vector3(1f, 5f, 1f), new Vector3(2f, 5f, 2f)];
            scene.UpdateNavigationGraph();

            PathFindingPath path = scene.FindPath(agent, new Vector3(1f, 5f, 1f), new Vector3(2f, 5f, 2f), true);

            Assert.IsNotNull(path);
            Assert.AreEqual(0f, path.GetPositions()[0].Y);
            Assert.AreEqual(0f, path.GetPositions()[1].Y);
            Assert.AreEqual(1f, MathF.Abs(path.GetNormals()[0].Y));
            Assert.AreEqual(0f, path.GetNormals()[0].X);
            Assert.AreEqual(0f, path.GetNormals()[0].Z);
        }

        [TestMethod()]
        public async Task FindPathAsyncUsingGround()
        {
            AddGround();
            graph.PathResolver = (_, _, _) => [new Vector3(1f, 5f, 1f), new Vector3(2f, 5f, 2f)];
            await scene.UpdateNavigationGraphAsync();

            PathFindingPath path = await scene.FindPathAsync(agent, new Vector3(1f, 5f, 1f), new Vector3(2f, 5f, 2f), true);

            Assert.IsNotNull(path);
            Assert.AreEqual(0f, path.GetPositions()[0].Y);
        }

        [TestMethod()]
        public void IsWalkableWithoutGraph()
        {
            scene.Description = null;

            Vector3 position = new(1f, 2f, 3f);

            Assert.IsTrue(scene.IsWalkable(agent, position, 1f, out Vector3? nearest));
            Assert.AreEqual(position, nearest.Value);
        }

        [TestMethod()]
        public void IsWalkableDelegatesToGraph()
        {
            graph.WalkableResolver = (_, _, _) => true;
            graph.NearestResolver = (_, _, _) => new Vector3(4f, 0f, 0f);
            scene.UpdateNavigationGraph();

            Assert.IsTrue(scene.IsWalkable(agent, new Vector3(1f, 0f, 0f), 1f, out var nearest));
            Assert.AreEqual(new Vector3(4f, 0f, 0f), nearest.Value);
        }

        [TestMethod()]
        public void WalkWithSamePosition()
        {
            AddGround();

            Assert.IsFalse(scene.Walk(agent, new Vector3(1f, 0f, 0f), new Vector3(1f, 0f, 0f), false, out var final));
            Assert.AreEqual(new Vector3(1f, 0f, 0f), final);
        }

        [TestMethod()]
        public void WalkWithoutGround()
        {
            Assert.IsFalse(scene.Walk(agent, new Vector3(0f, 0f, 0f), new Vector3(5f, 0f, 0f), false, out var final));
            Assert.AreEqual(new Vector3(0f, 0f, 0f), final);
        }

        [TestMethod()]
        public void WalkWithWalkableTarget()
        {
            AddGround();
            graph.WalkableResolver = (_, _, _) => true;
            scene.UpdateNavigationGraph();

            Assert.IsTrue(scene.Walk(agent, new Vector3(0f, 0f, 0f), new Vector3(5f, 0f, 0f), false, out var final));
            Assert.AreEqual(new Vector3(5f, 0f, 0f), final);
        }

        [TestMethod()]
        public void WalkWithAdjustHeight()
        {
            AddGround();
            agent.Height = 1f;
            graph.WalkableResolver = (_, _, _) => true;
            scene.UpdateNavigationGraph();

            Assert.IsTrue(scene.Walk(agent, new Vector3(0f, 0f, 0f), new Vector3(5f, 1f, 0f), true, out var final));
            Assert.AreEqual(new Vector3(5f, 1f, 0f), final);
        }

        [TestMethod()]
        public void WalkWithNearestWalkablePosition()
        {
            AddGround();
            graph.WalkableResolver = (_, _, _) => false;
            graph.NearestResolver = (_, _, _) => new Vector3(3f, 0f, 0f);
            scene.UpdateNavigationGraph();

            Assert.IsTrue(scene.Walk(agent, new Vector3(0f, 0f, 0f), new Vector3(5f, 0f, 0f), false, out var final));
            Assert.AreEqual(new Vector3(3f, 0f, 0f), final);
        }

        [TestMethod()]
        public void WalkWithoutNearestWalkablePosition()
        {
            AddGround();
            graph.WalkableResolver = (_, _, _) => false;
            graph.NearestResolver = (_, _, _) => null;
            scene.UpdateNavigationGraph();

            Assert.IsFalse(scene.Walk(agent, new Vector3(0f, 0f, 0f), new Vector3(5f, 0f, 0f), false, out _));
        }

        [TestMethod()]
        public void GetTrianglesForNavigationGraphWithoutObjects()
        {
            Assert.IsEmpty(scene.GetTrianglesForNavigationGraph());
        }

        [TestMethod()]
        public void GetTrianglesForNavigationGraph()
        {
            AddGround();

            Assert.HasCount(2, scene.GetTrianglesForNavigationGraph());
        }

        [TestMethod()]
        public void GetTrianglesForNavigationGraphDeduplicates()
        {
            AddGround("ground1");
            AddGround("ground2");

            Assert.HasCount(2, scene.GetTrianglesForNavigationGraph());
        }

        [TestMethod()]
        public void AddObstaclesWithoutGraph()
        {
            Assert.AreEqual(-1, scene.AddObstacle(new BoundingCylinder(new Vector3(0f, 0f, 0f), 1f, 2f)));
            Assert.AreEqual(-1, scene.AddObstacle(new BoundingBox(new Vector3(0f, 0f, 0f), Vector3.One)));
            Assert.AreEqual(-1, scene.AddObstacle(new OrientedBoundingBox()));

            scene.RemoveObstacle(1);
        }

        [TestMethod()]
        public void AddObstaclesWithGraph()
        {
            scene.UpdateNavigationGraph();

            Assert.AreEqual(1, scene.AddObstacle(new BoundingCylinder(new Vector3(0f, 0f, 0f), 1f, 2f)));
            Assert.AreEqual(2, scene.AddObstacle(new BoundingBox(new Vector3(0f, 0f, 0f), Vector3.One)));
            Assert.AreEqual(3, scene.AddObstacle(new OrientedBoundingBox()));
            Assert.AreEqual(3, graph.ObstacleCalls);

            scene.RemoveObstacle(1);
            Assert.AreEqual(1, graph.RemoveObstacleCalls);
        }

        [TestMethod()]
        public void UpdateGraphSynchronous()
        {
            scene.UpdateNavigationGraph();
            scene.UpdateGraph(new Vector3(1f, 0f, 0f));

            Assert.AreEqual(1, input.RefreshCalls);
            Assert.AreEqual(1, graph.UpdateAtCalls);

            scene.UpdateGraph([new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f)]);
            Assert.AreEqual(2, graph.UpdateAtCalls);
        }

        [TestMethod()]
        public void UpdateGraphWithoutGraphAndDescription()
        {
            scene.Description = null;

            scene.UpdateGraph(new Vector3(1f, 0f, 0f));
            scene.UpdateGraph(null);
            scene.UpdateGraph([]);

            // Without a description, graph updates are a no-op.
            Assert.AreEqual(0, input.RefreshCalls);
            Assert.AreEqual(0, graph.UpdateAtCalls);
        }

        [TestMethod()]
        public async Task UpdateGraphAsyncSynchronousPaths()
        {
            scene.UpdateNavigationGraph();

            await scene.UpdateGraphAsync(new Vector3(1f, 0f, 0f));

            Assert.AreEqual(1, input.RefreshAsyncCalls);
            Assert.AreEqual(1, graph.UpdateAtCalls);

            await scene.UpdateGraphAsync([new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f)]);
            Assert.AreEqual(2, graph.UpdateAtCalls);
        }

        [TestMethod()]
        public async Task UpdateGraphAsyncWithoutDescription()
        {
            scene.Description = null;

            await scene.UpdateGraphAsync(new Vector3(1f, 0f, 0f));
            await scene.UpdateGraphAsync(null);
            await scene.UpdateGraphAsync([]);

            Assert.AreEqual(0, input.RefreshAsyncCalls);
            Assert.AreEqual(0, graph.UpdateAtCalls);
        }

        [TestMethod()]
        public void GetRandomPointOverSceneGround()
        {
            AddGround();

            Assert.IsTrue(scene.GetRandomPoint(new Random(12345), new Vector3(0f, 0f, 0f), out var point));
            Assert.AreEqual(0f, point.Y);
        }

        [TestMethod()]
        public void GetRandomPointWithEmptyBounds()
        {
            Assert.IsFalse(scene.GetRandomPoint(new Random(12345), new Vector3(0f, 0f, 0f), new BoundingBox(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)), out var point));
            Assert.AreEqual(new Vector3(0f, 0f, 0f), point);
        }

        [TestMethod()]
        public void GetRandomPointOutsideGround()
        {
            Assert.IsFalse(scene.GetRandomPoint(new Random(12345), new Vector3(0f, 0f, 0f), new BoundingBox(new Vector3(20f, 0f, 20f), new Vector3(30f, 0f, 30f)), out var point));
            Assert.AreEqual(new Vector3(0f, 0f, 0f), point);
        }

        [TestMethod()]
        public void GetRandomPointWithZeroRadiusSphere()
        {
            Assert.IsFalse(scene.GetRandomPoint(new Random(12345), new Vector3(0f, 0f, 0f), new BoundingSphere(new Vector3(0f, 0f, 0f), 0f), out var point));
            Assert.AreEqual(new Vector3(0f, 0f, 0f), point);
        }

        [TestMethod()]
        public void GetRandomPointWithSphere()
        {
            AddGround();

            Assert.IsTrue(scene.GetRandomPoint(new Random(12345), new Vector3(0f, 0f, 0f), new BoundingSphere(new Vector3(0f, 0f, 0f), 5f), out var point));
            Assert.AreEqual(0f, point.Y);
        }

        [TestMethod()]
        public void GetNodesAndDebugInfoWithoutGraph()
        {
            Assert.IsEmpty(scene.GetNodes(agent));
            Assert.IsNull(scene.GetDebugInfo(agent));
        }

        [TestMethod()]
        public void GetNodesAndDebugInfoWithGraph()
        {
            graph.Nodes = [new FakeGraphNode(1, new Vector3(1f, 0f, 0f))];
            graph.Debug = new FakeGraphDebug(graph, agent);
            scene.UpdateNavigationGraph();

            Assert.HasCount(1, scene.GetNodes(agent).ToList());
            Assert.IsNotNull(scene.GetDebugInfo(agent));
            Assert.AreSame(graph, scene.GetDebugInfo(agent).Graph);
        }

        [TestMethod()]
        public void SaveNavigationGraphToFile()
        {
            scene.SaveNavigationGraphToFile("graph.bin");
            scene.SaveNavigationGraphToFileAsync("graph.bin").Wait(TestContext.CancellationToken);

            Assert.AreEqual(1, input.SaveCalls);
            Assert.AreEqual(1, input.SaveAsyncCalls);
            Assert.AreEqual("graph.bin", input.SavedFile);
        }

        [TestMethod()]
        public void LoadNavigationGraphFromFileMissing()
        {
            bool result = true;
            scene.LoadNavigationGraphFromFile("not-existing-file.bin", ok => result = ok);
            scene.LoadNavigationGraphFromFileAsync("not-existing-file.bin", ok => result = ok).Wait(TestContext.CancellationToken);

            Assert.IsFalse(result);
            Assert.AreEqual(0, input.LoadCalls);
            Assert.AreEqual(0, input.LoadAsyncCalls);
        }

        [TestMethod()]
        public void LoadNavigationGraphFromFileWithGraph()
        {
            string file = Path.Combine(AppContext.BaseDirectory, "Engine.PathFindingTests.dll");

            bool result = false;
            scene.LoadNavigationGraphFromFile(file, ok => result = ok);
            scene.LoadNavigationGraphFromFileAsync(file, ok => result = ok).Wait(TestContext.CancellationToken);

            Assert.IsTrue(result);
            Assert.AreEqual(1, input.LoadCalls);
            Assert.AreEqual(1, input.LoadAsyncCalls);
            Assert.IsFalse(scene.IsWalkable(agent, new Vector3(1f, 0f, 0f), 1f, out _));
        }

        [TestMethod()]
        public void LoadNavigationGraphFromFileWithoutGraph()
        {
            input.Graph = null;
            string file = Path.Combine(AppContext.BaseDirectory, "Engine.PathFindingTests.dll");

            bool result = true;
            scene.LoadNavigationGraphFromFile(file, ok => result = ok);

            Assert.IsFalse(result);
        }

        [TestMethod()]
        public void LoadNavigationGraphFromFileAsyncWithoutGraph()
        {
            input.Graph = null;
            string file = Path.Combine(AppContext.BaseDirectory, "Engine.PathFindingTests.dll");

            bool result = true;
            scene.LoadNavigationGraphFromFileAsync(file, ok => result = ok).Wait(TestContext.CancellationToken);

            Assert.IsFalse(result);
        }

        public TestContext TestContext { get; set; }
    }
}