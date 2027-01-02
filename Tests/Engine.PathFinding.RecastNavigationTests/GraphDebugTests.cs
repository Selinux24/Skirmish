using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// GraphDebug tests
    /// </summary>
    [TestClass]
    public sealed class GraphDebugTests
    {
        private static Triangle[] _planeTriangles;
        private static Graph _graph;
        private static GraphAgentType _agent;

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void Setup()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            // Create a 10x10 plane on XZ at Y=0
            var plane = GeometryUtil.CreateXZPlane(10, 10, 0);
            _planeTriangles = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);

            _agent = GraphAgentType.Default;
            var settings = BuildSettings.CreateDefault();
            var input = new InputGeometry(() => _planeTriangles);
            var description = new PathFinderDescription(settings, input, [_agent]);
            _graph = description.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
        }

        [TestCleanup]
        public void Cleanup()
        {
            _graph?.Dispose();
        }

        /// <summary>
        /// Null graph and agent are rejected by the constructor.
        /// </summary>
        [TestMethod]
        public void Constructor_RejectsNullGraphAndAgent()
        {
            var exGraph = Assert.ThrowsExactly<ArgumentNullException>(() => new GraphDebug(null, _agent));
            Assert.AreEqual("graph", exGraph.ParamName);

            var exAgent = Assert.ThrowsExactly<ArgumentNullException>(() => new GraphDebug(_graph, null));
            Assert.AreEqual("agent", exAgent.ParamName);
        }

        /// <summary>
        /// The debug helper exposes its graph and agent.
        /// </summary>
        [TestMethod]
        public void Constructor_ExposesGraphAndAgent()
        {
            var debug = new GraphDebug(_graph, _agent);

            Assert.AreSame(_graph, debug.Graph);
            Assert.AreSame(_agent, debug.Agent);
        }

        /// <summary>
        /// Available debug information mirrors the enum values, excluding None.
        /// </summary>
        [TestMethod]
        public void GetAvailableDebugInformation_MirrorsEnumExcludingNone()
        {
            var debug = new GraphDebug(_graph, _agent);

            var expected = Enum.GetValues<GraphDebugTypes>()
                .Where(v => v != GraphDebugTypes.None)
                .Select(v => ((int)v, v.ToString()))
                .ToArray();

            Assert.AreSequenceEqual(expected, debug.GetAvailableDebugInformation());
        }

        /// <summary>
        /// An agent unknown to the graph yields empty debug data.
        /// </summary>
        [TestMethod]
        public void GetInfo_UnknownAgent_ReturnsEmptyData()
        {
            var debug = new GraphDebug(_graph, new GraphAgentType { Name = "Unknown" });

            var data = debug.GetInfo((int)GraphDebugTypes.Nodes, Vector3.Zero);

            Assert.IsEmpty(data.GetValues());
        }

        /// <summary>
        /// The None debug type falls through to empty data.
        /// </summary>
        [TestMethod]
        public void GetInfo_NoneType_ReturnsEmptyData()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.None, Vector3.Zero);

            Assert.IsEmpty(data.GetValues());
        }

        /// <summary>
        /// Nodes debug data contains the bounds and the node triangles.
        /// </summary>
        [TestMethod]
        public void GetInfo_Nodes_ReturnsBoundsAndTriangles()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.Nodes, Vector3.Zero);

            Assert.HasCount(2, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("GetBounds"));
            Assert.IsNotNull(data.GetValueByName("Nodes_Tris"));
        }

        /// <summary>
        /// Nodes with links also add the node lines collection.
        /// </summary>
        [TestMethod]
        public void GetInfo_NodesWithLinks_AddsLines()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.NodesWithLinks, Vector3.Zero);

            Assert.HasCount(3, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("Nodes_Lines"));
        }
    }

    /// <summary>
    /// GraphDebug solo-build tests covering the solo build-data debug cases
    /// </summary>
    [TestClass]
    public sealed class GraphDebugSoloTests
    {
        private static Triangle[] _planeTriangles;
        private static Graph _graph;
        private static GraphAgentType _agent;

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void Setup()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            var plane = GeometryUtil.CreateXZPlane(10, 10, 0);
            _planeTriangles = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);

            _agent = GraphAgentType.Default;
            var settings = BuildSettings.CreateDefault();
            settings.BuildMode = BuildModes.Solo;
            settings.EnableDebugInfo = true;
            var input = new InputGeometry(() => _planeTriangles);
            var description = new PathFinderDescription(settings, input, [_agent]);
            _graph = description.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
        }

        [TestCleanup]
        public void Cleanup()
        {
            _graph?.Dispose();
        }

        /// <summary>
        /// NavMesh debug returns bounds and node triangles without separation.
        /// </summary>
        [TestMethod]
        public void GetInfo_NavMesh_ReturnsBoundsAndTriangles()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.NavMesh, Vector3.Zero);

            Assert.HasCount(2, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("GetBounds"));
            Assert.IsNotNull(data.GetValueByName("Nodes_Tris"));
        }

        /// <summary>
        /// Heightfield debug returns the heightfield collection.
        /// </summary>
        [TestMethod]
        public void GetInfo_Heightfield_ReturnsHeightfield()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.Heightfield, Vector3.Zero);

            Assert.HasCount(1, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("GetHeightfield"));
        }

        /// <summary>
        /// Walkable heightfield debug returns the walkable heightfield collection.
        /// </summary>
        [TestMethod]
        public void GetInfo_WalkableHeightfield_ReturnsHeightfield()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.WalkableHeightfield, Vector3.Zero);

            Assert.HasCount(1, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("GetHeightfield"));
        }

        /// <summary>
        /// Raw contours debug returns bounds, regions and raw lines.
        /// </summary>
        [TestMethod]
        public void GetInfo_RawContours_ReturnsBoundsRegionsAndRawLines()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.RawContours, Vector3.Zero);

            Assert.HasCount(3, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("GetBounds"));
        }

        /// <summary>
        /// Contours debug returns bounds, regions and borders.
        /// </summary>
        [TestMethod]
        public void GetInfo_Contours_ReturnsBoundsRegionsAndBorders()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.Contours, Vector3.Zero);

            Assert.HasCount(3, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("GetBounds"));
        }

        /// <summary>
        /// PolyMesh debug returns bounds, triangles, edges and boundaries.
        /// </summary>
        [TestMethod]
        public void GetInfo_PolyMesh_ReturnsBoundsTrisEdgesBoundaries()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.PolyMesh, Vector3.Zero);

            Assert.HasCount(4, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("GetBounds"));
            Assert.IsNotNull(data.GetValueByName("PolyMesh_Tris"));
        }

        /// <summary>
        /// Detail mesh debug returns bounds, triangles and edges.
        /// </summary>
        [TestMethod]
        public void GetInfo_DetailMesh_ReturnsBoundsTrisEdges()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.DetailMesh, Vector3.Zero);

            Assert.HasCount(3, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("GetBounds"));
            Assert.IsNotNull(data.GetValueByName("DetailMesh_Tris"));
        }
    }

    /// <summary>
    /// GraphDebug tile-cache tests covering the tile-cache build-data debug cases
    /// </summary>
    [TestClass]
    public sealed class GraphDebugTileCacheTests
    {
        private static Triangle[] _planeTriangles;
        private static Graph _graph;
        private static GraphAgentType _agent;

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void Setup()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            var plane = GeometryUtil.CreateXZPlane(10, 10, 0);
            _planeTriangles = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);

            _agent = GraphAgentType.Default;
            var settings = BuildSettings.CreateDefault();
            settings.EnableDebugInfo = true;
            settings.UseTileCache = true;
            var input = new InputGeometry(() => _planeTriangles);
            var description = new PathFinderDescription(settings, input, [_agent]);
            _graph = description.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
        }

        [TestCleanup]
        public void Cleanup()
        {
            _graph?.Dispose();
        }

        /// <summary>
        /// Tile-cache layer areas debug returns bounds, layer bounds, portals and areas.
        /// </summary>
        [TestMethod]
        public void GetInfo_TileCacheLayersAreas_ReturnsLayerCollections()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.TileCacheLayersAreas, Vector3.Zero);

            Assert.HasCount(4, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("GetBounds"));
        }

        /// <summary>
        /// Tile-cache layer regions debug returns bounds, layer bounds, portals and regions.
        /// </summary>
        [TestMethod]
        public void GetInfo_TileCacheLayersRegions_ReturnsLayerCollections()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.TileCacheLayersRegions, Vector3.Zero);

            Assert.HasCount(4, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("GetBounds"));
        }

        /// <summary>
        /// Tile-cache contours debug returns bounds, regions and borders.
        /// </summary>
        [TestMethod]
        public void GetInfo_TileCacheContours_ReturnsBoundsRegionsAndBorders()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.TileCacheContours, Vector3.Zero);

            Assert.HasCount(3, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("GetBounds"));
        }

        /// <summary>
        /// Tile-cache poly mesh debug returns bounds, triangles, edges and boundaries.
        /// </summary>
        [TestMethod]
        public void GetInfo_TileCachePolyMesh_ReturnsBoundsTrisEdgesBoundaries()
        {
            var debug = new GraphDebug(_graph, _agent);

            var data = debug.GetInfo((int)GraphDebugTypes.TileCachePolyMesh, Vector3.Zero);

            Assert.HasCount(4, data.GetValues());
            Assert.IsNotNull(data.GetValueByName("GetBounds"));
        }
    }
}