using Engine.Mathematics;
using Engine.PathFinding.AStar;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.AStarTests
{
    /// <summary>
    /// Tests for <see cref="GridNode"/> geometry, heading and connection behavior.
    /// </summary>
    [TestClass]
    public class GridNodeTests
    {
        /// <summary>
        /// A node occupying the [0,0]..[10,10] cell.
        /// </summary>
        private static GridNode Cell(Vector3 ne, Vector3 nw, Vector3 sw, Vector3 se, Vector3 center, float cost = 1f)
            => new(ne, nw, sw, se, center, cost);

        private static GridNode Origin() => Cell(
            new Vector3(10, 0, 10), new Vector3(0, 0, 10),
            new Vector3(0, 0, 0), new Vector3(10, 0, 0),
            new Vector3(5, 0, 5));

        [TestMethod]
        public void Constructor_StoresCornersCenterAndCost()
        {
            var node = Origin();

            Assert.AreEqual(new Vector3(10, 0, 10), node.NorthEast);
            Assert.AreEqual(new Vector3(0, 0, 10), node.NorthWest);
            Assert.AreEqual(new Vector3(0, 0, 0), node.SouthWest);
            Assert.AreEqual(new Vector3(10, 0, 0), node.SouthEast);
            Assert.AreEqual(new Vector3(5, 0, 5), node.Center);
            Assert.AreEqual(1f, node.TotalCost);
            Assert.AreEqual(GridNodeStates.Clear, node.State, "New nodes start clear");
            Assert.IsFalse(node.FullConnected, "No connections yet");
        }

        [TestMethod]
        public void GetOpposite_ReturnsInverseHeading()
        {
            Assert.AreEqual(Headings.South, GridNode.GetOpposite(Headings.North));
            Assert.AreEqual(Headings.North, GridNode.GetOpposite(Headings.South));
            Assert.AreEqual(Headings.West, GridNode.GetOpposite(Headings.East));
            Assert.AreEqual(Headings.East, GridNode.GetOpposite(Headings.West));
            Assert.AreEqual(Headings.SouthEast, GridNode.GetOpposite(Headings.NorthWest));
            Assert.AreEqual(Headings.SouthWest, GridNode.GetOpposite(Headings.NorthEast));
            Assert.AreEqual(Headings.NorthEast, GridNode.GetOpposite(Headings.SouthWest));
            Assert.AreEqual(Headings.NorthWest, GridNode.GetOpposite(Headings.SouthEast));
            Assert.AreEqual(Headings.None, GridNode.GetOpposite(Headings.None));
        }

        [TestMethod]
        public void IsConnected_MatchesCornerPositions()
        {
            var node = Origin();

            Assert.IsTrue(node.IsConnected(new Vector3(10, 0, 10)), "North east corner");
            Assert.IsTrue(node.IsConnected(new Vector3(0, 0, 0)), "South west corner");
            Assert.IsFalse(node.IsConnected(new Vector3(50, 0, 50)), "Far corner is not a node corner");
        }

        [TestMethod]
        public void GetHeadingTo_SharedCornerNode_IsNotNone()
        {
            var a = Origin();
            var b = Cell(
                new Vector3(20, 0, 10), new Vector3(10, 0, 10),
                new Vector3(10, 0, 0), new Vector3(20, 0, 0),
                new Vector3(15, 0, 5));

            Assert.AreNotEqual(Headings.None, a.GetHeadingTo(b), "Adjacent nodes share a corner");
        }

        [TestMethod]
        public void GetHeadingTo_DistantNode_IsNone()
        {
            var a = Origin();
            var far = Cell(
                new Vector3(110, 0, 110), new Vector3(100, 0, 110),
                new Vector3(100, 0, 100), new Vector3(110, 0, 100),
                new Vector3(105, 0, 105));

            Assert.AreEqual(Headings.None, a.GetHeadingTo(far), "No shared corner means no heading");
        }

        [TestMethod]
        public void TryConnect_AdjacentNodes_ConnectsBothSides()
        {
            var a = Origin();
            var b = Cell(
                new Vector3(20, 0, 10), new Vector3(10, 0, 10),
                new Vector3(10, 0, 0), new Vector3(20, 0, 0),
                new Vector3(15, 0, 5));

            a.TryConnect(b);

            Assert.HasCount(1, a.GetNodeConnections());
            Assert.HasCount(1, b.GetNodeConnections());
            Assert.IsFalse(a.FullConnected, "A single connection is not full");
        }

        [TestMethod]
        public void TryConnect_DistantNode_DoesNotConnect()
        {
            var a = Origin();
            var far = Cell(
                new Vector3(110, 0, 110), new Vector3(100, 0, 110),
                new Vector3(100, 0, 100), new Vector3(110, 0, 100),
                new Vector3(105, 0, 105));

            a.TryConnect(far);

            Assert.IsEmpty(a.GetNodeConnections(), "Distant nodes are not connected");
        }

        [TestMethod]
        public void Contains_PointInsideCell_IsTrue()
        {
            var node = Origin();

            Assert.IsTrue(node.Contains(new Vector3(5, 0, 5)), "Center is inside");
            Assert.IsTrue(node.Contains(new Vector3(0, 0, 0)), "South west corner is inside");
            Assert.IsTrue(node.Contains(new Vector3(10, 0, 10)), "North east corner is inside");
        }

        [TestMethod]
        public void Contains_PointOutsideCell_IsFalse()
        {
            var node = Origin();

            Assert.IsFalse(node.Contains(new Vector3(11, 0, 5)), "X beyond north east");
            Assert.IsFalse(node.Contains(new Vector3(5, 0, 50)), "Z beyond north east");
        }

        [TestMethod]
        public void GetPoints_ReturnsFourCorners()
        {
            var node = Origin();
            var points = node.GetPoints();

            Assert.HasCount(4, points);
            Assert.Contains(new Vector3(10, 0, 10), points);
            Assert.Contains(new Vector3(0, 0, 0), points);
        }

        [TestMethod]
        public void ToString_IncludesCenterAndCost()
        {
            var node = Origin();

            Assert.Contains("Center", node.ToString());
            Assert.Contains("Cost", node.ToString());
        }
    }
}