using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class FindPolysAroundShapeQueryTests
    {
        // Wound clockwise so Utils.IntersectSegmentPoly2D treats the shape as a valid convex polygon.
        private static readonly Vector3[] Square =
        [
            new Vector3(0, 0, 0),
            new Vector3(0, 0, 10),
            new Vector3(10, 0, 10),
            new Vector3(10, 0, 0),
        ];

        [TestMethod]
        public void Contains_CrossingSegment_ReturnsTrue()
        {
            var q = new FindPolysAroundShapeQuery(Square);
            Assert.IsTrue(q.Contains(new Vector3(5, 0, -1), new Vector3(5, 0, 11)));
        }

        [TestMethod]
        public void Contains_DisjointSegment_ReturnsFalse()
        {
            var q = new FindPolysAroundShapeQuery(Square);
            Assert.IsFalse(q.Contains(new Vector3(20, 0, 20), new Vector3(30, 0, 30)));
        }
    }
}