using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Test class for ContourHole unit tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class ContourHoleTests
    {
        [TestMethod]
        public void Defaults_AreEmpty()
        {
            var hole = new ContourHole();

            Assert.IsNull(hole.Contour);
            Assert.AreEqual(-1, hole.MinX);
            Assert.AreEqual(-1, hole.MinZ);
            Assert.AreEqual(-1, hole.Leftmost);
        }

        [TestMethod]
        public void SetContour_StoresContour()
        {
            var contour = new Contour(0, AreaTypes.RC_UNDEFINED, [], []);
            var hole = new ContourHole();
            hole.SetContour(contour);

            Assert.AreSame(contour, hole.Contour);
        }

        [TestMethod]
        public void SetHoleBounds_ComputesLeftMostVertex()
        {
            // FindLeftMostVertex reads the simplified vertices collection.
            var contour = new Contour(0, AreaTypes.RC_UNDEFINED, [],
            [
                new ContourVertex(3, 0, 3, 0),
                new ContourVertex(1, 0, 4, 0),
                new ContourVertex(1, 0, 2, 0),
            ]);

            var hole = new ContourHole();
            hole.SetContour(contour);
            hole.SetHoleBounds();

            Assert.AreEqual(1, hole.MinX);
            Assert.AreEqual(2, hole.MinZ);
            Assert.AreEqual(2, hole.Leftmost);
        }

        [TestMethod]
        public void Comparer_OrdersByMinXThenMinZ()
        {
            Assert.IsLessThan(0, ContourHole.Comparer(
                ContourHoleWithBounds(0, 5), ContourHoleWithBounds(1, 0)));
            Assert.IsGreaterThan(0, ContourHole.Comparer(
                ContourHoleWithBounds(1, 0), ContourHoleWithBounds(0, 5)));
            Assert.AreEqual(0, ContourHole.Comparer(
                ContourHoleWithBounds(2, 2), ContourHoleWithBounds(2, 2)));

            // Same MinX, compare MinZ.
            Assert.IsLessThan(0, ContourHole.Comparer(
                ContourHoleWithBounds(2, 1), ContourHoleWithBounds(2, 3)));
            Assert.IsGreaterThan(0, ContourHole.Comparer(
                ContourHoleWithBounds(2, 3), ContourHoleWithBounds(2, 1)));
        }

        // Helper to build a ContourHole with known bounds for comparer tests.
        private static ContourHole ContourHoleWithBounds(int minX, int minZ)
        {
            // A single-vertex contour: leftmost is vertex 0 at (minX, minZ).
            // FindLeftMostVertex reads the simplified vertices collection.
            var contour = new Contour(0, AreaTypes.RC_UNDEFINED, [],
                [new ContourVertex(minX, 0, minZ, 0)]);
            var hole = new ContourHole();
            hole.SetContour(contour);
            hole.SetHoleBounds();
            return hole;
        }
    }
}