using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// ContourVertex tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class ContourVertexTests
    {
        /// <summary>
        /// The constructor stores the coordinates and the contour flag.
        /// </summary>
        [TestMethod]
        public void Constructor_StoresCoordinatesAndFlag()
        {
            var v = new ContourVertex(1, 2, 3, 4);

            Assert.AreEqual(1, v.X);
            Assert.AreEqual(2, v.Y);
            Assert.AreEqual(3, v.Z);
            Assert.AreEqual(4, v.Flag);
            Assert.AreEqual(new Vector3I(1, 2, 3), v.Coords);
            Assert.AreEqual(new Vector3I(1, 2, 3), v.Position);
        }

        /// <summary>
        /// ToInt3List converts each vertex to its integer coordinates.
        /// </summary>
        [TestMethod]
        public void ToInt3List_ConvertsVertices()
        {
            ContourVertex[] vertices = [new(1, 2, 3, 0), new(4, 5, 6, 1)];

            Vector3I[] list = ContourVertex.ToInt3List(vertices);

            Assert.HasCount(2, list);
            Assert.AreEqual(new Vector3I(1, 2, 3), list[0]);
            Assert.AreEqual(new Vector3I(4, 5, 6), list[1]);
        }

        /// <summary>
        /// Null and empty inputs yield an empty list.
        /// </summary>
        [TestMethod]
        public void ToInt3List_NullOrEmpty_ReturnsEmpty()
        {
            Assert.IsEmpty(ContourVertex.ToInt3List(null));
            Assert.IsEmpty(ContourVertex.ToInt3List([]));
        }

        /// <summary>
        /// The text representation formats coordinates and flag.
        /// </summary>
        [TestMethod]
        public void ToString_FormatsCoordinatesAndFlag()
        {
            Assert.AreEqual("X: 1; Y: 2; Z: 3; Flag: 4;", new ContourVertex(1, 2, 3, 4).ToString());
        }

        /// <summary>
        /// Equality compares all fields, including via operators and object boxing.
        /// </summary>
        [TestMethod]
        public void Equality_ComparesAllFields()
        {
            var a = new ContourVertex(1, 2, 3, 4);
            var b = new ContourVertex(1, 2, 3, 4);
            var c = new ContourVertex(1, 2, 3, 5);

            Assert.IsTrue(a == b);
            Assert.IsTrue(a.Equals(b));
            Assert.IsTrue(a.Equals(in b));
            Assert.IsTrue(a.Equals((object)b));
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());

            Assert.IsTrue(a != c);
            Assert.IsFalse(a.Equals(c));
            Assert.IsFalse(a.Equals((object)"not a vertex"));
        }
    }
}