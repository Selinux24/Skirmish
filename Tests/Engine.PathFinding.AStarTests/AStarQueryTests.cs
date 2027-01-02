using Engine.Mathematics;
using Engine.PathFinding.AStar;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace Engine.PathFinding.AStarTests
{
    /// <summary>
    /// Tests for <see cref="AStarQuery"/> path resolution, heuristics and caching.
    /// </summary>
    [TestClass]
    public class AStarQueryTests
    {
        private static GridAgentType Agent() => new();

        /// <summary>
        /// Builds a grid holding the given nodes so AStarQuery can resolve them.
        /// </summary>
        private static Grid BuildGrid(params GridNode[] nodes)
        {
            var grid = new Grid(new GridGenerationSettings(), new GridInput(TestGeometry.Ground));
            grid.SetNodes(nodes);
            return grid;
        }

        /// <summary>
        /// A cell at the origin. Cost is kept low so the neighbor is never skipped.
        /// </summary>
        private static GridNode Origin(float cost = 0f) => new(
            new Vector3(10, 0, 10), new Vector3(0, 0, 10),
            new Vector3(0, 0, 0), new Vector3(10, 0, 0),
            new Vector3(5, 0, 5), cost);

        /// <summary>
        /// A cell east of the origin, sharing a corner so the two are connected.
        /// </summary>
        private static GridNode East(float cost = 5f) => new(
            new Vector3(20, 0, 10), new Vector3(10, 0, 10),
            new Vector3(10, 0, 0), new Vector3(20, 0, 0),
            new Vector3(15, 0, 5), cost);

        /// <summary>
        /// A cell far away with no shared corner.
        /// </summary>
        private static GridNode Far() => new(
            new Vector3(110, 0, 110), new Vector3(100, 0, 110),
            new Vector3(100, 0, 100), new Vector3(110, 0, 100),
            new Vector3(105, 0, 105), 5f);

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod]
        public void FindPath_ConnectedNodes_ReturnsTwoPoints()
        {
            var a = Origin();
            var b = East();
            a.TryConnect(b);

            var grid = BuildGrid(a, b);
            var path = AStarQuery.FindPath(Agent(), grid, a.Center, b.Center);

            Assert.HasCount(2, path);
            Assert.AreEqual(a.Center, path[0]);
            Assert.AreEqual(b.Center, path[1]);
        }

        [TestMethod]
        public void FindPath_UnconnectedNodes_ReturnsEmpty()
        {
            var a = Origin();
            var far = Far();
            a.TryConnect(far);

            var grid = BuildGrid(a, far);
            var path = AStarQuery.FindPath(Agent(), grid, a.Center, far.Center);

            Assert.IsEmpty(path, "No connection means no path");
        }

        [TestMethod]
        public void FindPath_SameNode_ReturnsSinglePoint()
        {
            var a = Origin();
            var grid = BuildGrid(a);

            var path = AStarQuery.FindPath(Agent(), grid, a.Center, a.Center);

            Assert.HasCount(1, path);
            Assert.AreEqual(a.Center, path[0]);
        }

        [TestMethod]
        public void FindPath_MissingEndNode_ReturnsEmpty()
        {
            var a = Origin();
            var grid = BuildGrid(a);

            var path = AStarQuery.FindPath(Agent(), grid, a.Center, new Vector3(500, 0, 500));

            Assert.IsEmpty(path, "End point is not inside any node");
        }

        [TestMethod]
        public void FindPath_RepeatedCall_ReturnsCachedPath()
        {
            var a = Origin();
            var b = East();
            a.TryConnect(b);

            var grid = BuildGrid(a, b);
            var first = AStarQuery.FindPath(Agent(), grid, a.Center, b.Center);
            var second = AStarQuery.FindPath(Agent(), grid, a.Center, b.Center);

            Assert.HasCount(2, first);
            Assert.HasCount(2, second);
            Assert.AreEqual(first[1], second[1]);
        }

        [TestMethod]
        public void FindPath_Euclidean_UsesEuclideanHeuristic()
        {
            RunHeuristic(HeuristicMethods.Euclidean);
        }

        [TestMethod]
        public void FindPath_Manhattan_UsesManhattanHeuristic()
        {
            RunHeuristic(HeuristicMethods.Manhattan);
        }

        [TestMethod]
        public void FindPath_DiagonalDistance1_UsesChebyshevHeuristic()
        {
            RunHeuristic(HeuristicMethods.DiagonalDistance1);
        }

        [TestMethod]
        public void FindPath_DiagonalDistance2_UsesDefaultHeuristic()
        {
            RunHeuristic(HeuristicMethods.DiagonalDistance2);
        }

        [TestMethod]
        public void FindPath_HexDistance_UsesHexHeuristic()
        {
            RunHeuristic(HeuristicMethods.HexDistance);
        }

        /// <summary>
        /// Fresh nodes force a cache miss so the heuristic branch is exercised.
        /// </summary>
        private static void RunHeuristic(HeuristicMethods method)
        {
            var a = Origin();
            var b = East();
            a.TryConnect(b);

            var grid = BuildGrid(a, b);
            var path = AStarQuery.FindPath(Agent(), grid, a.Center, b.Center, method);

            Assert.HasCount(2, path);
        }

        [TestMethod]
        public void FindPath_InvalidHeuristic_ThrowsArgumentException()
        {
            var a = Origin();
            var b = East();
            a.TryConnect(b);

            var grid = BuildGrid(a, b);

            Assert.ThrowsExactly<ArgumentException>(() =>
                AStarQuery.FindPath(Agent(), grid, a.Center, b.Center, (HeuristicMethods)99));
        }

        [TestMethod]
        public async Task FindPathAsync_ReturnsPath()
        {
            var a = Origin();
            var b = East();
            a.TryConnect(b);

            var grid = BuildGrid(a, b);
            var path = await grid.FindPathAsync(Agent(), a.Center, b.Center, TestContext.CancellationToken);

            Assert.HasCount(2, path);
        }
    }
}