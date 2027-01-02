using Engine.Mathematics;
using Engine.PathFinding;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Engine.PathFindingTests
{
    /// <summary>
    /// Tests for PathFinderDescription
    /// </summary>
    [TestClass()]
    public class PathFinderDescriptionTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        static (PathFinderDescription description, TestPathFinderInput input, FakeGraph graph) Create(out TestPathFinderInput input, out FakeGraph graph)
        {
            graph = new FakeGraph();
            input = new TestPathFinderInput
            {
                Graph = graph
            };

            var settings = new TestSettings();
            var agents = new AgentType[] { new TestAgentType() };

            return (new PathFinderDescription(settings, input, agents), input, graph);
        }

        [TestMethod()]
        public void ConstructorThrowsWhenSettingsIsNull()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() =>
            {
                _ = new PathFinderDescription(null, new TestPathFinderInput(), []);
            });
        }

        [TestMethod()]
        public void ConstructorThrowsWhenInputIsNull()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() =>
            {
                _ = new PathFinderDescription(new TestSettings(), null, []);
            });
        }

        [TestMethod()]
        public void ConstructorThrowsWhenAgentsIsNull()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() =>
            {
                _ = new PathFinderDescription(new TestSettings(), new TestPathFinderInput(), null);
            });
        }

        [TestMethod()]
        public void AddAreaDelegatesToInput()
        {
            var (description, _, _) = Create(out _, out _);
            var area = new GraphAreaBox(new Vector3(-1f, -1f, -1f), new Vector3(1f, 1f, 1f));

            int id = description.AddArea(area);
            Assert.AreEqual(area.Id, id);
            Assert.HasCount(1, description.GetAreas());
            Assert.AreSame(area, description.GetArea(id));
        }

        [TestMethod()]
        public void RemoveAreaDelegatesToInput()
        {
            var (description, _, _) = Create(out _, out _);
            var area = new GraphAreaBox(new Vector3(-1f, -1f, -1f), new Vector3(1f, 1f, 1f));
            int id = description.AddArea(area);

            description.RemoveArea(id);
            Assert.IsEmpty(description.GetAreas());
            Assert.IsNull(description.GetArea(id));
        }

        [TestMethod()]
        public void ClearAreasDelegatesToInput()
        {
            var (description, _, _) = Create(out _, out _);
            description.AddArea(new GraphAreaCylinder(new Vector3(0f, 0f, 0f), 1f, 1f));
            description.AddArea(new GraphAreaPolygon([new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f)], 0f, 1f));

            description.ClearAreas();

            Assert.IsEmpty(description.GetAreas());
        }

        [TestMethod()]
        public void AddConnectionDelegatesToInput()
        {
            var (description, _, _) = Create(out _, out _);

            int id = description.AddConnection(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), 0.5f, true, TestAreaType.Ground, TestAreaFlag.Walkable);

            Assert.IsGreaterThan(0, id);
            Assert.AreEqual(1, description.GetConnectionCount());

            IGraphConnection connection = description.GetConnection(id);
            Assert.IsNotNull(connection);
            Assert.AreEqual(0.5f, connection.Radius);
            Assert.IsTrue(connection.BiDirectional);
            Assert.AreEqual((int)TestAreaType.Ground, connection.GetAreaType());
            Assert.AreEqual((int)TestAreaFlag.Walkable, connection.GetFlagType());
        }

        [TestMethod()]
        public void RemoveConnectionDelegatesToInput()
        {
            var (description, _, _) = Create(out _, out _);
            int id = description.AddConnection(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), 0.5f, false, TestAreaType.Ground, TestAreaFlag.Walkable);

            description.RemoveConnection(id);

            Assert.AreEqual(0, description.GetConnectionCount());
            Assert.IsNull(description.GetConnection(id));
        }

        [TestMethod()]
        public void ClearConnectionsDelegatesToInput()
        {
            var (description, _, _) = Create(out _, out _);
            description.AddConnection(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), 0.5f, true, TestAreaType.Ground, TestAreaFlag.Walkable);

            description.ClearConnections();

            Assert.AreEqual(0, description.GetConnectionCount());
            Assert.IsEmpty(description.GetConnections());
        }

        [TestMethod()]
        public void BuildDelegatesToInput()
        {
            var (description, input, graph) = Create(out _, out _);

            IGraph built = description.Build();

            Assert.AreSame(graph, built);
            Assert.AreEqual(1, input.CreateGraphCalls);
            Assert.IsNotNull(input.LastSettings);
        }

        [TestMethod()]
        public void BuildPassesProgressCallback()
        {
            var (description, input, _) = Create(out _, out _);

            description.Build(p => { });

            Assert.IsNotNull(input.ProgressCallback);
        }

        [TestMethod()]
        public async System.Threading.Tasks.Task BuildAsyncDelegatesToInput()
        {
            var (description, input, graph) = Create(out _, out _);

            IGraph built = await description.BuildAsync(TestContext.CancellationToken);

            Assert.AreSame(graph, built);
            Assert.AreEqual(1, input.CreateGraphAsyncCalls);
        }

        [TestMethod()]
        public void RefreshDelegatesToInput()
        {
            var (description, input, _) = Create(out _, out _);

            description.Refresh();

            Assert.AreEqual(1, input.RefreshCalls);
            Assert.IsNotNull(input.LastSettings);
        }

        [TestMethod()]
        public async System.Threading.Tasks.Task RefreshAsyncDelegatesToInput()
        {
            var (description, input, _) = Create(out _, out _);

            await description.RefreshAsync(TestContext.CancellationToken);

            Assert.AreEqual(1, input.RefreshAsyncCalls);
        }

        [TestMethod()]
        public void GetHashDelegatesToInput()
        {
            var (description, input, _) = Create(out _, out _);

            Assert.AreEqual("hash", description.GetHash());
            Assert.AreEqual(1, input.GetHashCalls);
        }

        [TestMethod()]
        public async System.Threading.Tasks.Task GetHashAsyncDelegatesToInput()
        {
            var (description, input, _) = Create(out _, out _);

            Assert.AreEqual("hash", await description.GetHashAsync(TestContext.CancellationToken));
            Assert.AreEqual(1, input.GetHashAsyncCalls);
        }

        [TestMethod()]
        public void LoadDelegatesToInput()
        {
            var (description, input, graph) = Create(out _, out _);

            Assert.AreSame(graph, description.Load("file.txt", "hash"));
            Assert.AreEqual(1, input.LoadCalls);
            Assert.AreEqual("file.txt", input.LoadedFile);
        }

        [TestMethod()]
        public async System.Threading.Tasks.Task LoadAsyncDelegatesToInput()
        {
            var (description, input, graph) = Create(out _, out _);

            Assert.AreSame(graph, await description.LoadAsync("file.txt", "hash", TestContext.CancellationToken));
            Assert.AreEqual(1, input.LoadAsyncCalls);
        }

        [TestMethod()]
        public void SaveDelegatesToInput()
        {
            var (description, input, graph) = Create(out _, out _);

            description.Save("file.txt", graph);

            Assert.AreEqual(1, input.SaveCalls);
            Assert.AreEqual("file.txt", input.SavedFile);
        }

        [TestMethod()]
        public async System.Threading.Tasks.Task SaveAsyncDelegatesToInput()
        {
            var (description, input, graph) = Create(out _, out _);

            await description.SaveAsync("file.txt", graph, TestContext.CancellationToken);

            Assert.AreEqual(1, input.SaveAsyncCalls);
            Assert.AreEqual("file.txt", input.SavedFile);
        }
    }
}