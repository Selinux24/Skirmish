using Engine.Mathematics;
using Engine.PathFinding.AStar;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Engine.PathFinding.AStarTests
{
    /// <summary>
    /// Tests for the <see cref="Grid"/> graph lifecycle, queries and unimplemented members.
    /// </summary>
    [TestClass]
    public class GridTests
    {
        private static GridAgentType Agent() => new();

        private static Grid NewGrid() =>
            new(new GridGenerationSettings(), new GridInput(TestGeometry.Ground));

        [TestMethod]
        public void Constructor_NullInput_Throws()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() =>
                new Grid(new GridGenerationSettings(), null));
        }

        [TestMethod]
        public void Constructor_NullSettings_Throws()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() =>
                new Grid(null, new GridInput(TestGeometry.Ground)));
        }

        [TestMethod]
        public void SetNodes_Null_Throws()
        {
            using var grid = NewGrid();

            Assert.ThrowsExactly<ArgumentNullException>(() => grid.SetNodes(null));
        }

        [TestMethod]
        public void SetNodes_Empty_LeavesNoNodes()
        {
            using var grid = NewGrid();

            grid.SetNodes([]);

            Assert.IsEmpty(grid.GetNodes());
        }

        [TestMethod]
        public void SetNodes_AddsNodesAndFillsConnections()
        {
            using var grid = NewGrid();

            var a = new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 0f);
            var b = new GridNode(new Vector3(20, 0, 10), new Vector3(10, 0, 10),
                new Vector3(10, 0, 0), new Vector3(20, 0, 0), new Vector3(15, 0, 5), 5f);

            grid.SetNodes([a, b]);

            Assert.HasCount(2, grid.GetNodes());
            Assert.HasCount(1, a.GetNodeConnections(), "FillConnections links adjacent nodes");
        }

        [TestMethod]
        public void GetNodes_ReturnsAllNodes()
        {
            using var grid = NewGrid();
            grid.SetNodes([
                new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                    new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 1f),
            ]);

            var nodes = grid.GetNodes(Agent());

            Assert.HasCount(1, nodes);
        }

        [TestMethod]
        public void GetNodes_Generic_ReturnsTypedNodes()
        {
            using var grid = NewGrid();
            grid.SetNodes([
                new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                    new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 1f),
            ]);

            var nodes = grid.GetNodes<GridNode>(Agent());

            Assert.HasCount(1, nodes);
            Assert.IsInstanceOfType<GridNode>(nodes[0]);
        }

        [TestMethod]
        public void FindNode_PointInsideNode_ReturnsNode()
        {
            using var grid = NewGrid();
            var node = new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 1f);
            grid.SetNodes([node]);

            var found = grid.FindNode(Agent(), new Vector3(5, 0, 5));

            Assert.IsNotNull(found);
            Assert.AreEqual(node.Center, found.Center);
        }

        [TestMethod]
        public void FindNode_PointOutsideAllNodes_ReturnsNull()
        {
            using var grid = NewGrid();
            grid.SetNodes([
                new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                    new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 1f),
            ]);

            Assert.IsNull(grid.FindNode(Agent(), new Vector3(500, 0, 500)));
        }

        [TestMethod]
        public void FindNode_Generic_MatchesType()
        {
            using var grid = NewGrid();
            grid.SetNodes([
                new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                    new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 1f),
            ]);

            var node = grid.FindNode<GridNode>(Agent(), new Vector3(5, 0, 5));

            Assert.IsNotNull(node);
        }

        [TestMethod]
        public void FindPath_ConnectedNodes_ReturnsPath()
        {
            using var grid = NewGrid();
            var a = new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 0f);
            var b = new GridNode(new Vector3(20, 0, 10), new Vector3(10, 0, 10),
                new Vector3(10, 0, 0), new Vector3(20, 0, 0), new Vector3(15, 0, 5), 5f);
            grid.SetNodes([a, b]);

            var path = grid.FindPath(Agent(), a.Center, b.Center);

            Assert.HasCount(2, path);
        }

        [TestMethod]
        public void IsWalkable_InsideNode_IsTrue()
        {
            using var grid = NewGrid();
            grid.SetNodes([
                new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                    new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 1f),
            ]);

            Assert.IsTrue(grid.IsWalkable(Agent(), new Vector3(5, 0, 5), 1f));
        }

        [TestMethod]
        public void IsWalkable_OutsideNodes_IsFalse()
        {
            using var grid = NewGrid();
            grid.SetNodes([
                new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                    new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 1f),
            ]);

            Assert.IsFalse(grid.IsWalkable(Agent(), new Vector3(500, 0, 500), 1f));
        }

        [TestMethod]
        public void IsWalkable_WithNearest_ReturnsCenter()
        {
            using var grid = NewGrid();
            grid.SetNodes([
                new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                    new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 1f),
            ]);

            bool walkable = grid.IsWalkable(Agent(), new Vector3(5, 0, 5), 1f, out var nearest);

            Assert.IsTrue(walkable);
            Assert.AreEqual(new Vector3(5, 0, 5), nearest);
        }

        [TestMethod]
        public void CreateGrid_BuildsInitializedGrid()
        {
            var settings = new GridGenerationSettings();
            var input = new GridInput(TestGeometry.Ground);

            using var grid = Grid.CreateGrid(settings, input, TestGeometry.Ground(), null);

            Assert.IsTrue(grid.Initialized, "Created grid must be initialized");
            Assert.IsGreaterThan(0, grid.GetNodes().Length, "Ground must produce nodes");
        }

        [TestMethod]
        public void ToString_IncludesNodeCount()
        {
            using var grid = NewGrid();

            Assert.Contains("Nodes", grid.ToString());
        }

        [TestMethod]
        public void Dispose_ClearsInputAndNodes()
        {
            var grid = NewGrid();
            grid.SetNodes([
                new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                    new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 1f),
            ]);

            grid.Dispose();

            Assert.IsNull(grid.Input);
            Assert.IsNull(grid.Settings);
            Assert.IsEmpty(grid.GetNodes());
        }

        [TestMethod]
        public void UpdateObstacles_IsNoOp()
        {
            using var grid = NewGrid();
            var before = grid.GetNodes().Length;

            grid.UpdateObstacles();

            Assert.HasCount(before, grid.GetNodes(), "UpdateObstacles leaves nodes unchanged");
        }

        [TestMethod]
        public void FindRandomPoint_ThrowsNotImplemented()
        {
            using var grid = NewGrid();
            var agent = Agent();

            Assert.ThrowsExactly<NotImplementedException>(() => grid.FindRandomPoint(agent));
            Assert.ThrowsExactly<NotImplementedException>(() => grid.FindRandomPoint(agent, new Vector3(0, 0, 0), 5f));
        }

        [TestMethod]
        public void CreateAt_ThrowsNotImplemented()
        {
            using var grid = NewGrid();

            Assert.ThrowsExactly<NotImplementedException>(() => grid.CreateAt(new Vector3(0, 0, 0)));
            Assert.ThrowsExactly<NotImplementedException>(() => grid.CreateAt(default(BoundingBox)));
            Assert.ThrowsExactly<NotImplementedException>(() => grid.CreateAt([]));
        }

        [TestMethod]
        public void UpdateAt_ThrowsNotImplemented()
        {
            using var grid = NewGrid();

            Assert.ThrowsExactly<NotImplementedException>(() => grid.UpdateAt(new Vector3(0, 0, 0)));
            Assert.ThrowsExactly<NotImplementedException>(() => grid.UpdateAt(default(BoundingBox)));
            Assert.ThrowsExactly<NotImplementedException>(() => grid.UpdateAt([]));
        }

        [TestMethod]
        public void RemoveAt_ThrowsNotImplemented()
        {
            using var grid = NewGrid();

            Assert.ThrowsExactly<NotImplementedException>(() => grid.RemoveAt(new Vector3(0, 0, 0)));
            Assert.ThrowsExactly<NotImplementedException>(() => grid.RemoveAt(default(BoundingBox)));
            Assert.ThrowsExactly<NotImplementedException>(() => grid.RemoveAt([]));
        }

        [TestMethod]
        public void AddObstacle_ThrowsNotImplemented()
        {
            using var grid = NewGrid();

            Assert.ThrowsExactly<NotImplementedException>(() => grid.AddObstacle(default(BoundingCylinder)));
            Assert.ThrowsExactly<NotImplementedException>(() => grid.AddObstacle(default(BoundingBox)));
            Assert.ThrowsExactly<NotImplementedException>(() => grid.AddObstacle(default(OrientedBoundingBox)));
        }

        [TestMethod]
        public void RemoveObstacle_ThrowsNotImplemented()
        {
            using var grid = NewGrid();

            Assert.ThrowsExactly<NotImplementedException>(() => grid.RemoveObstacle(1));
        }

        [TestMethod]
        public void GetDebugInfo_ThrowsNotImplemented()
        {
            using var grid = NewGrid();

            Assert.ThrowsExactly<NotImplementedException>(() => grid.GetDebugInfo(Agent()));
        }
    }
}