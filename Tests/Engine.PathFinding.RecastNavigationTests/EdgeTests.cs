using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// Edge tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class EdgeTests
    {
        /// <summary>
        /// IsPortal detects the four tile-border directions and rejects interior edges.
        /// </summary>
        [TestMethod]
        public void IsPortal_DetectsTileBorderPortals()
        {
            const int w = 10;
            const int h = 10;

            Assert.IsTrue(Edge.IsPortal(new Vector3I(0, 0, 0), new Vector3I(0, 1, 5), w, h, out int value));
            Assert.AreEqual(Edge.DT_EXT_LINK, value);

            Assert.IsTrue(Edge.IsPortal(new Vector3I(1, 0, h), new Vector3I(2, 1, h), w, h, out value));
            Assert.AreEqual(Edge.DT_EXT_LINK | 1, value);

            Assert.IsTrue(Edge.IsPortal(new Vector3I(w, 0, 1), new Vector3I(w, 1, 2), w, h, out value));
            Assert.AreEqual(Edge.DT_EXT_LINK | 2, value);

            Assert.IsTrue(Edge.IsPortal(new Vector3I(1, 0, 0), new Vector3I(2, 1, 0), w, h, out value));
            Assert.AreEqual(Edge.DT_EXT_LINK | 3, value);

            Assert.IsFalse(Edge.IsPortal(new Vector3I(1, 0, 1), new Vector3I(2, 1, 2), w, h, out value));
            Assert.AreEqual(-1, value);
        }

        /// <summary>
        /// CalculateVertexPortalFlag maps the direction bits to external-link values
        /// and leaves other values untouched.
        /// </summary>
        [TestMethod]
        public void CalculateVertexPortalFlag_MapsDirectionBits()
        {
            Assert.AreEqual(0, Edge.CalculateVertexPortalFlag(0x0f));
            Assert.AreEqual(Edge.DT_EXT_LINK | 4, Edge.CalculateVertexPortalFlag(0));
            Assert.AreEqual(Edge.DT_EXT_LINK | 2, Edge.CalculateVertexPortalFlag(1));
            Assert.AreEqual(Edge.DT_EXT_LINK, Edge.CalculateVertexPortalFlag(2));
            Assert.AreEqual(Edge.DT_EXT_LINK | 6, Edge.CalculateVertexPortalFlag(3));
            Assert.AreEqual(5, Edge.CalculateVertexPortalFlag(5));
            Assert.AreEqual(Edge.DT_EXT_LINK | 4, Edge.CalculateVertexPortalFlag(0x80));
        }

        /// <summary>
        /// HasDirection is true unless the direction mask is the border value.
        /// </summary>
        [TestMethod]
        public void HasDirection_ChecksDirectionMask()
        {
            Assert.IsFalse(Edge.HasDirection(0x0f));
            Assert.IsFalse(Edge.HasDirection(0x8f));
            Assert.IsTrue(Edge.HasDirection(0));
            Assert.IsTrue(Edge.HasDirection(2));
        }

        /// <summary>
        /// IsBorderVertex checks the border bit.
        /// </summary>
        [TestMethod]
        public void IsBorderVertex_ChecksBorderBit()
        {
            Assert.IsTrue(Edge.IsBorderVertex(Edge.DT_BORDER_VERTEX));
            Assert.IsTrue(Edge.IsBorderVertex(Edge.DT_BORDER_VERTEX | 1));
            Assert.IsFalse(Edge.IsBorderVertex(0));
            Assert.IsFalse(Edge.IsBorderVertex(Edge.DT_EXT_LINK));
        }

        /// <summary>
        /// IsExternalLink requires a non-negative flag with the external bit set.
        /// </summary>
        [TestMethod]
        public void IsExternalLink_RequiresNonNegativeFlagWithExtBit()
        {
            Assert.IsTrue(Edge.IsExternalLink(Edge.DT_EXT_LINK));
            Assert.IsTrue(Edge.IsExternalLink(Edge.DT_EXT_LINK | 3));
            Assert.IsFalse(Edge.IsExternalLink(0));
            Assert.IsFalse(Edge.IsExternalLink(-1));
        }

        /// <summary>
        /// GetVertexDirection masks the direction bits; PointToSide combines the
        /// external bit with a side index.
        /// </summary>
        [TestMethod]
        public void GetVertexDirection_AndPointToSide()
        {
            Assert.AreEqual(0x0f, Edge.GetVertexDirection(0x8f));
            Assert.AreEqual(5, Edge.GetVertexDirection(5));
            Assert.AreEqual(Edge.DT_EXT_LINK | 3, Edge.PointToSide(3));
        }

        /// <summary>
        /// The constructor stores the polygon, vertex and polygon-edge arrays.
        /// </summary>
        [TestMethod]
        public void Constructor_StoresArrays()
        {
            int[] poly = [1, 2];
            int[] vert = [3, 4];
            int[] polyEdge = [5, 6];
            var edge = new Edge(poly, vert, polyEdge);

            Assert.AreSame(poly, edge.Poly);
            Assert.AreSame(vert, edge.Vert);
            Assert.AreSame(polyEdge, edge.PolyEdge);
        }

        /// <summary>
        /// The text representation joins the arrays; null arrays render empty.
        /// </summary>
        [TestMethod]
        public void ToString_JoinsArrays()
        {
            Assert.AreEqual("Vert 3,4; PolyEdge 5,6; Poly 1,2", new Edge([1, 2], [3, 4], [5, 6]).ToString());
            Assert.AreEqual("Vert ; PolyEdge ; Poly ", new Edge(null, null, null).ToString());
        }
    }
}