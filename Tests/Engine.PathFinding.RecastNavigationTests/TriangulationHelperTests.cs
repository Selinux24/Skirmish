using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// Test class for TriangulationHelper unit tests
    /// </summary>
    [TestClass]
    public sealed class TriangulationHelperTests
    {
        private static Vector3I[] Square() =>
        [
            new(0, 0, 0),
            new(0, 0, 10),
            new(10, 0, 10),
            new(10, 0, 0),
        ];

        /// <summary>
        /// Triangulating an empty vertex list fails and returns no triangles.
        /// </summary>
        [TestMethod]
        public void Triangulate_EmptyVerts_ReturnsFalse()
        {
            bool result = TriangulationHelper.Triangulate([], out Vector3I[] tris);

            Assert.IsFalse(result);
            Assert.IsEmpty(tris);
        }

        /// <summary>
        /// A convex square triangulates into two triangles.
        /// </summary>
        [TestMethod]
        public void Triangulate_Square_ReturnsTwoTriangles()
        {
            bool result = TriangulationHelper.Triangulate(Square(), out Vector3I[] tris);

            Assert.IsTrue(result);
            Assert.HasCount(2, tris);
        }

        /// <summary>
        /// Empty indices make triangulation fail.
        /// </summary>
        [TestMethod]
        public void Triangulate_EmptyIndices_ReturnsFalse()
        {
            bool result = TriangulationHelper.Triangulate(Square(), [], out Vector3I[] tris);

            Assert.IsFalse(result);
            Assert.IsEmpty(tris);
        }

        /// <summary>
        /// Explicit sequential indices triangulate the square into two triangles.
        /// </summary>
        [TestMethod]
        public void Triangulate_ExplicitIndices_ReturnsTwoTriangles()
        {
            bool result = TriangulationHelper.Triangulate(Square(), [0, 1, 2, 3], out Vector3I[] tris);

            Assert.IsTrue(result);
            Assert.HasCount(2, tris);
        }

        /// <summary>
        /// Two crossing segments intersect.
        /// </summary>
        [TestMethod]
        public void Intersect2D_CrossingSegments_ReturnsTrue()
        {
            bool result = TriangulationHelper.Intersect2D(
                new Vector3I(0, 0, 0),
                new Vector3I(10, 0, 10),
                new Vector3I(0, 0, 10),
                new Vector3I(10, 0, 0));

            Assert.IsTrue(result);
        }

        /// <summary>
        /// Two collinear disjoint segments do not intersect.
        /// </summary>
        [TestMethod]
        public void Intersect2D_CollinearSegments_ReturnsFalse()
        {
            bool result = TriangulationHelper.Intersect2D(
                new Vector3I(0, 0, 0),
                new Vector3I(10, 0, 0),
                new Vector3I(20, 0, 0),
                new Vector3I(30, 0, 0));

            Assert.IsFalse(result);
        }

        /// <summary>
        /// A square hull triangulates into two indexed triangles.
        /// </summary>
        [TestMethod]
        public void TriangulateHull_Square_ReturnsTwoTriangles()
        {
            Vector3[] verts =
            [
                new(0, 0, 0),
                new(10, 0, 0),
                new(10, 0, 10),
                new(0, 0, 10),
            ];

            Vector3I[] tris = TriangulationHelper.TriangulateHull(verts, 4, [0, 1, 2, 3]);

            Assert.HasCount(2, tris);
        }
    }
}