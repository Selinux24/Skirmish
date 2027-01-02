using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// GraphFile tests
    /// </summary>
    [TestClass]
    public sealed class GraphFileTests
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

            var description = new PathFinderDescription(_settings, _input, [GraphAgentType.Default]);
            _graph = description.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
        }

        [TestCleanup]
        public void Cleanup()
        {
            _graph?.Dispose();
        }

        /// <summary>
        /// The hash is deterministic for the same triangles and settings, and independent of triangle order.
        /// </summary>
        [TestMethod]
        public void GetHash_IsDeterministicAndOrderIndependent()
        {
            string hash = GraphFile.GetHash(_settings, _planeTriangles);
            string sameHash = GraphFile.GetHash(_settings, _planeTriangles);
            string reversedHash = GraphFile.GetHash(_settings, [.. _planeTriangles.Reverse()]);

            Assert.AreEqual(hash, sameHash);
            Assert.AreEqual(hash, reversedHash, "Hash must not depend on triangle order");
            Assert.AreEqual(16, hash.Length, "Hash uses the X16 format");
        }

        /// <summary>
        /// Different geometry produces a different hash.
        /// </summary>
        [TestMethod]
        public void GetHash_DiffersForDifferentTriangles()
        {
            string hash = GraphFile.GetHash(_settings, _planeTriangles);

            var otherPlane = GeometryUtil.CreateXZPlane(12, 12, 0);
            var otherTriangles = GeometryUtil.ComputeTriangleList(otherPlane.Vertices, otherPlane.Indices);
            string otherHash = GraphFile.GetHash(_settings, otherTriangles);

            Assert.AreNotEqual(hash, otherHash);
        }

        /// <summary>
        /// FromGraph captures settings, agents and the source hash.
        /// </summary>
        [TestMethod]
        public void FromGraph_CapturesSettingsAgentsAndHash()
        {
            var file = GraphFile.FromGraph(_graph);

            Assert.AreSame(_settings, file.Settings);
            Assert.HasCount(1, file.GraphList);
            Assert.AreEqual("Graph-Agent", file.GraphList[0].Agent.Name);
            Assert.IsFalse(string.IsNullOrEmpty(file.Hash));
        }

        /// <summary>
        /// FromGraphFile rebuilds an initialized graph with the stored agents.
        /// </summary>
        [TestMethod]
        public void FromGraphFile_RebuildsInitializedGraph()
        {
            var file = GraphFile.FromGraph(_graph);

            using var graph = GraphFile.FromGraphFile(file, _input);

            Assert.IsTrue(graph.Initialized);
            Assert.HasCount(1, graph.GetAgents());
            Assert.AreEqual("Graph-Agent", graph.GetAgents()[0].Agent.Name);
        }

        /// <summary>
        /// Compress and decompress preserve the file contents.
        /// </summary>
        [TestMethod]
        public void CompressDecompress_RoundTrips()
        {
            var file = GraphFile.FromGraph(_graph);

            byte[] buffer = file.Compress();
            var restored = buffer.Decompress<GraphFile>();

            Assert.AreEqual(file.Hash, restored.Hash);
            Assert.HasCount(1, restored.GraphList);
            Assert.AreEqual("Graph-Agent", restored.GraphList[0].Agent.Name);
            Assert.AreEqual(_settings.CellSize, restored.Settings.CellSize);
        }

        /// <summary>
        /// Saving and loading a graph file round-trips through disk.
        /// </summary>
        [TestMethod]
        public void SaveLoad_RoundTripsThroughDisk()
        {
            string fileName = Path.GetTempFileName();

            try
            {
                GraphFile.Save(fileName, _graph);
                Assert.IsGreaterThan(0, new FileInfo(fileName).Length, "Saved file must not be empty");

                var loaded = GraphFile.Load(fileName);
                Assert.AreEqual(GraphFile.FromGraph(_graph).Hash, loaded.Hash);
                Assert.HasCount(1, loaded.GraphList);
                Assert.AreEqual("Graph-Agent", loaded.GraphList[0].Agent.Name);
            }
            finally
            {
                File.Delete(fileName);
            }
        }

        /// <summary>
        /// FromGraphAsync captures settings, agents and the source hash.
        /// </summary>
        [TestMethod]
        public async System.Threading.Tasks.Task FromGraphAsync_CapturesSettingsAgentsAndHash()
        {
            var file = await GraphFile.FromGraphAsync(_graph, TestContext.CancellationToken);

            Assert.AreSame(_settings, file.Settings);
            Assert.HasCount(1, file.GraphList);
            Assert.AreEqual("Graph-Agent", file.GraphList[0].Agent.Name);
            Assert.IsFalse(string.IsNullOrEmpty(file.Hash));
        }

        /// <summary>
        /// FromGraphFileAsync rebuilds an initialized graph with the stored agents.
        /// </summary>
        [TestMethod]
        public async System.Threading.Tasks.Task FromGraphFileAsync_RebuildsInitializedGraph()
        {
            var file = GraphFile.FromGraph(_graph);

            using var graph = await GraphFile.FromGraphFileAsync(file, _input);

            Assert.IsTrue(graph.Initialized);
            Assert.HasCount(1, graph.GetAgents());
            Assert.AreEqual("Graph-Agent", graph.GetAgents()[0].Agent.Name);
        }

        /// <summary>
        /// Async save and load round-trip a graph through disk.
        /// </summary>
        [TestMethod]
        public async System.Threading.Tasks.Task SaveLoadAsync_RoundTripsThroughDisk()
        {
            string fileName = Path.GetTempFileName();

            try
            {
                await GraphFile.SaveAsync(fileName, _graph, TestContext.CancellationToken);
                Assert.IsGreaterThan(0, new FileInfo(fileName).Length, "Saved file must not be empty");

                var loaded = await GraphFile.LoadAsync(fileName);

                Assert.AreEqual(GraphFile.FromGraph(_graph).Hash, loaded.Hash);
                Assert.HasCount(1, loaded.GraphList);
                Assert.AreEqual("Graph-Agent", loaded.GraphList[0].Agent.Name);
            }
            finally
            {
                File.Delete(fileName);
            }
        }
    }
}