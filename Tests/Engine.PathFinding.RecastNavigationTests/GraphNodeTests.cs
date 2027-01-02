using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// GraphNode tests
    /// </summary>
    [TestClass]
    public sealed class GraphNodeTests
    {
        private static Triangle[] _planeTriangles;
        private static NavMesh _navMesh;
        private static Graph _graph;

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void Setup()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            // Create a 10x10 plane on XZ at Y=0
            var plane = GeometryUtil.CreateXZPlane(10, 10, 0);
            _planeTriangles = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);

            var settings = BuildSettings.CreateDefault();
            var input = new InputGeometry(() => _planeTriangles);
            var description = new PathFinderDescription(settings, input, [GraphAgentType.Default]);
            _graph = description.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
            _navMesh = _graph.GetAgents()[0].NavMesh;
        }

        [TestCleanup]
        public void Cleanup()
        {
            _graph?.Dispose();
        }

        /// <summary>
        /// FindAll returns one node per tile, each with cost 1 and its triangles.
        /// </summary>
        [TestMethod]
        public void FindAll_ReturnsNodesWithCostAndTriangles()
        {
            GraphNode[] nodes = GraphNode.FindAll(_navMesh);

            Assert.IsNotEmpty(nodes);

            foreach (var node in nodes)
            {
                Assert.AreEqual(1f, node.TotalCost);
                Assert.IsNotEmpty(node.Triangles);
            }
        }

        /// <summary>
        /// FindNode returns a node for a point on the mesh.
        /// </summary>
        [TestMethod]
        public void FindNode_ReturnsNodeForPointOnMesh()
        {
            GraphNode node = GraphNode.FindNode(_navMesh, Vector3.Zero);

            Assert.IsNotNull(node);
            Assert.AreEqual(1f, node.TotalCost);
        }

        /// <summary>
        /// Contains checks membership against the node triangles.
        /// </summary>
        [TestMethod]
        public void Contains_ChecksTriangleMembership()
        {
            GraphNode node = GraphNode.FindAll(_navMesh)[0];

            Assert.IsTrue(node.Contains(node.Triangles[0].GetCenter()), "Triangle center must be inside the node");
            Assert.IsFalse(node.Contains(new Vector3(0f, 100f, 0f)), "A far point must be outside the node");
        }

        /// <summary>
        /// GetPoints returns every triangle vertex.
        /// </summary>
        [TestMethod]
        public void GetPoints_ReturnsAllVertices()
        {
            GraphNode node = GraphNode.FindAll(_navMesh)[0];

            Assert.HasCount(node.Triangles.Length * 3, node.GetPoints());
        }

        /// <summary>
        /// Center stays within the bounds of the node points.
        /// </summary>
        [TestMethod]
        public void Center_StaysWithinNodeBounds()
        {
            GraphNode node = GraphNode.FindAll(_navMesh)[0];

            Vector3[] points = node.GetPoints();
            Vector3 min = points[0];
            Vector3 max = points[0];
            foreach (var point in points)
            {
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }

            Vector3 center = node.Center;
            Assert.IsTrue(center.X >= min.X && center.X <= max.X);
            Assert.IsTrue(center.Y >= min.Y && center.Y <= max.Y);
            Assert.IsTrue(center.Z >= min.Z && center.Z <= max.Z);
        }

        /// <summary>
        /// ToString reports the center and the formatted cost.
        /// </summary>
        [TestMethod]
        public void ToString_ReportsCenterAndCost()
        {
            GraphNode node = GraphNode.FindAll(_navMesh)[0];

            string text = node.ToString();

            Assert.StartsWith("Center: ", text);
            Assert.Contains("Cost: 1", text);
        }
    }

    /// <summary>
    /// GraphNode tests using a tile-cache navigation mesh to exercise the tile-cache branch
    /// </summary>
    [TestClass]
    public sealed class GraphNodeTileCacheTests
    {
        private static Triangle[] _planeTriangles;
        private static Graph _graph;
        private static NavMesh _navMesh;

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void Setup()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            var plane = GeometryUtil.CreateXZPlane(10, 10, 0);
            _planeTriangles = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);

            var agent = GraphAgentType.Default;
            var settings = BuildSettings.CreateDefault();
            settings.UseTileCache = true;
            var input = new InputGeometry(() => _planeTriangles);
            var description = new PathFinderDescription(settings, input, [agent]);
            _graph = description.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
            _navMesh = _graph.GetAgents()[0].NavMesh;
        }

        [TestCleanup]
        public void Cleanup()
        {
            _graph?.Dispose();
        }

        /// <summary>
        /// FindAll uses the tile-cache branch and returns one node per valid tile.
        /// </summary>
        [TestMethod]
        public void FindAll_WithTileCache_ReturnsNodePerTile()
        {
            Assert.IsNotNull(_navMesh.TileCache);

            var nodes = GraphNode.FindAll(_navMesh);

            Assert.IsNotEmpty(nodes);
            Assert.AreEqual(1, nodes[0].TotalCost);
            Assert.IsNotEmpty(nodes[0].Triangles);
        }

        /// <summary>
        /// FindNode uses the tile-cache branch and returns a tile node.
        /// </summary>
        [TestMethod]
        public void FindNode_WithTileCache_ReturnsTileNode()
        {
            var node = GraphNode.FindNode(_navMesh, Vector3.Zero);

            Assert.IsNotNull(node);
            Assert.AreEqual(1, node.TotalCost);
        }
    }
}