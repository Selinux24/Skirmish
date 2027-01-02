using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// InputGeometry tests
    /// </summary>
    [TestClass]
    public sealed class InputGeometryTests
    {
        private static Triangle[] _planeTriangles;
        private static BuildSettings _settings;
        private static InputGeometry _input;
        private static Graph _graph;

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void Setup()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            // Create a 10x10 plane on XZ at Y=0
            var plane = GeometryUtil.CreateXZPlane(10, 10, 0);
            _planeTriangles = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);
            _settings = BuildSettings.CreateDefault();
            _input = new InputGeometry(() => _planeTriangles);

            // Sync build covers CreateGraph and the private Create
            var description = new PathFinderDescription(_settings, _input, [GraphAgentType.Default]);
            _graph = description.Build() as Graph;
        }

        [TestCleanup]
        public void Cleanup()
        {
            _graph?.Dispose();
        }

        /// <summary>
        /// A fresh input starts without a chunky mesh.
        /// </summary>
        [TestMethod]
        public void Constructor_StartsWithNullChunkyMesh()
        {
            var input = new InputGeometry(() => _planeTriangles);

            Assert.IsNull(input.ChunkyMesh);
        }

        /// <summary>
        /// The sync build produces an initialized graph with the agent and chunky mesh.
        /// </summary>
        [TestMethod]
        public void CreateGraph_BuildsInitializedGraphWithAgent()
        {
            Assert.IsNotNull(_graph);
            Assert.IsTrue(_graph.Initialized);
            Assert.HasCount(1, _graph.GetAgents());
            Assert.IsNotNull(_input.ChunkyMesh);
        }

        /// <summary>
        /// The async build produces an initialized graph with the agent.
        /// </summary>
        [TestMethod]
        public async System.Threading.Tasks.Task CreateGraphAsync_BuildsInitializedGraph()
        {
            var input = new InputGeometry(() => _planeTriangles);
            var description = new PathFinderDescription(_settings, input, [GraphAgentType.Default]);

            using var graph = await description.BuildAsync(TestContext.CancellationToken) as Graph;

            Assert.IsNotNull(graph);
            Assert.IsTrue(graph.Initialized);
            Assert.HasCount(1, graph.GetAgents());
        }

        /// <summary>
        /// Empty geometry returns a graph without agents and not initialized.
        /// </summary>
        [TestMethod]
        public void CreateGraph_WithEmptyTriangles_ReturnsGraphWithoutAgents()
        {
            var input = new InputGeometry(() => []);

            var graph = (Graph)input.CreateGraph(_settings, [GraphAgentType.Default]);

            Assert.IsFalse(graph.Initialized);
            Assert.IsEmpty(graph.GetAgents());
        }

        /// <summary>
        /// No agent types throws ArgumentOutOfRangeException.
        /// </summary>
        [TestMethod]
        public void CreateGraph_WithNoAgents_ThrowsArgumentOutOfRange()
        {
            var input = new InputGeometry(() => _planeTriangles);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => input.CreateGraph(_settings, []));
        }

        /// <summary>
        /// A progress callback is invoked during the build.
        /// </summary>
        [TestMethod]
        public void CreateGraph_WithProgressCallback_InvokesCallback()
        {
            var input = new InputGeometry(() => _planeTriangles);
            float last = -1;

            var graph = (Graph)input.CreateGraph(_settings, [GraphAgentType.Default], p => last = p);

            Assert.IsTrue(graph.Initialized);
            Assert.IsGreaterThan(0, last);
        }

        /// <summary>
        /// Refresh rebuilds the chunky mesh synchronously.
        /// </summary>
        [TestMethod]
        public void Refresh_PopulatesChunkyMesh()
        {
            var input = new InputGeometry(() => _planeTriangles);

            input.Refresh(_settings);

            Assert.IsNotNull(input.ChunkyMesh);
        }

        /// <summary>
        /// Refresh rebuilds the chunky mesh asynchronously.
        /// </summary>
        [TestMethod]
        public async System.Threading.Tasks.Task RefreshAsync_PopulatesChunkyMesh()
        {
            var input = new InputGeometry(() => _planeTriangles);

            await input.RefreshAsync(_settings, TestContext.CancellationToken);

            Assert.IsNotNull(input.ChunkyMesh);
        }

        /// <summary>
        /// GetHash is deterministic for the same geometry.
        /// </summary>
        [TestMethod]
        public void GetHash_IsDeterministic()
        {
            var input = new InputGeometry(() => _planeTriangles);

            string hash = input.GetHash(_settings);
            string same = input.GetHash(_settings);

            Assert.AreEqual(hash, same);
            Assert.AreEqual(16, hash.Length);
        }

        /// <summary>
        /// GetHashAsync is deterministic for the same geometry.
        /// </summary>
        [TestMethod]
        public async System.Threading.Tasks.Task GetHashAsync_IsDeterministic()
        {
            var input = new InputGeometry(() => _planeTriangles);

            string hash = await input.GetHashAsync(_settings, TestContext.CancellationToken);
            string same = await input.GetHashAsync(_settings, TestContext.CancellationToken);

            Assert.AreEqual(hash, same);
        }

        /// <summary>
        /// Save and load round-trip a graph through disk.
        /// </summary>
        [TestMethod]
        public void SaveLoad_RoundTripsThroughDisk()
        {
            string fileName = Path.GetTempFileName();

            try
            {
                _input.Save(fileName, _graph);
                Assert.IsGreaterThan(0, new FileInfo(fileName).Length, "Saved file must not be empty");

                using var loaded = _input.Load(fileName) as Graph;

                Assert.IsNotNull(loaded);
                Assert.IsTrue(loaded.Initialized);
                Assert.HasCount(1, loaded.GetAgents());
            }
            finally
            {
                File.Delete(fileName);
            }
        }

        /// <summary>
        /// Loading with a mismatched hash returns null.
        /// </summary>
        [TestMethod]
        public void Load_WithMismatchedHash_ReturnsNull()
        {
            string fileName = Path.GetTempFileName();

            try
            {
                _input.Save(fileName, _graph);

                var loaded = _input.Load(fileName, "deadbeef");

                Assert.IsNull(loaded);
            }
            finally
            {
                File.Delete(fileName);
            }
        }

        /// <summary>
        /// Async load round-trips a graph through disk.
        /// </summary>
        [TestMethod]
        public async System.Threading.Tasks.Task LoadAsync_RoundTripsThroughDisk()
        {
            string fileName = Path.GetTempFileName();

            try
            {
                await _input.SaveAsync(fileName, _graph, TestContext.CancellationToken);

                using var loaded = await _input.LoadAsync(fileName, TestContext.CancellationToken) as Graph;

                Assert.IsNotNull(loaded);
                Assert.IsTrue(loaded.Initialized);
                Assert.HasCount(1, loaded.GetAgents());
            }
            finally
            {
                File.Delete(fileName);
            }
        }

        /// <summary>
        /// Saving a non-Graph instance throws ArgumentException.
        /// </summary>
        [TestMethod]
        public void Save_WithBadGraphType_ThrowsArgumentException()
        {
            string fileName = Path.GetTempFileName();

            try
            {
                Assert.ThrowsExactly<ArgumentException>(() => _input.Save(fileName, null));
            }
            finally
            {
                File.Delete(fileName);
            }
        }

        /// <summary>
        /// Async saving a non-Graph instance throws ArgumentException.
        /// </summary>
        [TestMethod]
        public async System.Threading.Tasks.Task SaveAsync_WithBadGraphType_ThrowsArgumentException()
        {
            string fileName = Path.GetTempFileName();

            try
            {
                await Assert.ThrowsExactlyAsync<ArgumentException>(() => _input.SaveAsync(fileName, null, TestContext.CancellationToken));
            }
            finally
            {
                File.Delete(fileName);
            }
        }
    }
}