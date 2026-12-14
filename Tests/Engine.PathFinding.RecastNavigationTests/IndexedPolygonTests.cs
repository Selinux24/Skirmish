using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// IndexedPolygon tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class IndexedPolygonTests
    {
        /// <summary>
        /// The constructor stores the capacity and initializes vertices to null.
        /// </summary>
        [TestMethod]
        public void Constructor_InitializesVerticesAsNull()
        {
            var poly = new IndexedPolygon(4);

            Assert.AreEqual(4, poly.Capacity);
            Assert.IsFalse(poly.UseAdjacency);
            Assert.IsTrue(poly.VertexIsNull(0));
            Assert.AreEqual(-1, poly.GetVertex(0));
        }

        /// <summary>
        /// Adjacency is an empty array when disabled and null-filled when enabled.
        /// </summary>
        [TestMethod]
        public void Constructor_AllocatesAdjacencyOnlyWhenEnabled()
        {
            Assert.IsEmpty(new IndexedPolygon(4).GetAdjacency());

            var withAdjacency = new IndexedPolygon(4, true);

            Assert.IsTrue(withAdjacency.UseAdjacency);
            Assert.HasCount(4, withAdjacency.GetAdjacency());
            Assert.IsTrue(withAdjacency.AdjacencyIsNull(0));
        }

        /// <summary>
        /// A non-positive capacity is rejected.
        /// </summary>
        [TestMethod]
        public void Constructor_RejectsNonPositiveCapacity()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new IndexedPolygon(0));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new IndexedPolygon(-2));
        }

        /// <summary>
        /// Vertices are stored and queried through the accessors.
        /// </summary>
        [TestMethod]
        public void VertexAccessors_StoreAndQueryVertices()
        {
            var poly = new IndexedPolygon(4);

            poly.SetVertex(0, 5);
            poly.SetVertex(1, 6);

            Assert.AreEqual(5, poly.GetVertex(0));
            Assert.AreEqual(2, poly.CountPolyVerts());
            Assert.IsTrue(poly.ContainsVertex(5));
            Assert.IsFalse(poly.ContainsVertex(9));
            Assert.IsFalse(poly.VertexIsNull(0));
        }

        /// <summary>
        /// GetVertices returns an independent copy.
        /// </summary>
        [TestMethod]
        public void GetVertices_ReturnsIndependentCopy()
        {
            var poly = new IndexedPolygon(3);
            poly.SetVertex(0, 5);

            int[] vertices = poly.GetVertices();
            vertices[0] = 99;

            Assert.AreEqual(5, poly.GetVertex(0));
        }

        /// <summary>
        /// The next index wraps to zero when the following vertex is null or the capacity ends.
        /// </summary>
        [TestMethod]
        public void NextIndex_WrapsAroundNullAndCapacity()
        {
            var poly = new IndexedPolygon(3);
            poly.SetVertex(0, 1);
            poly.SetVertex(1, 2);

            Assert.AreEqual(1, poly.GetNextIndex(0));
            Assert.AreEqual(0, poly.GetNextIndex(1), "The next vertex is null, so the index must wrap");
            Assert.AreEqual(0, poly.GetNextIndex(2));
            Assert.AreEqual(2, poly.GetNextVertex(0));
        }

        /// <summary>
        /// FindFirstFreeIndex counts leading non-null vertices.
        /// </summary>
        [TestMethod]
        public void FindFirstFreeIndex_CountsLeadingVertices()
        {
            var poly = new IndexedPolygon(4);
            poly.SetVertex(0, 1);
            poly.SetVertex(1, 2);

            Assert.AreEqual(2, poly.FindFirstFreeIndex(4));
            Assert.AreEqual(2, poly.FindFirstFreeIndex(2));
        }

        /// <summary>
        /// Copy creates an independent polygon preserving vertices and adjacency.
        /// </summary>
        [TestMethod]
        public void Copy_IsIndependent()
        {
            var poly = new IndexedPolygon(3, true);
            poly.SetVertex(0, 5);
            poly.SetAdjacency(0, 7);

            var copy = poly.Copy();

            Assert.AreEqual(3, copy.Capacity);
            Assert.IsTrue(copy.UseAdjacency);
            Assert.AreEqual(5, copy.GetVertex(0));
            Assert.AreEqual(7, copy.GetAdjacency(0));

            copy.SetVertex(0, 9);
            Assert.AreEqual(5, poly.GetVertex(0));
        }

        /// <summary>
        /// CopyVertices pads with null when the target is larger and tolerates null input.
        /// </summary>
        [TestMethod]
        public void CopyVertices_PadsAndToleratesNull()
        {
            var source = new IndexedPolygon(2);
            source.SetVertex(0, 1);
            source.SetVertex(1, 2);

            var target = new IndexedPolygon(4);
            target.CopyVertices(source);

            Assert.AreEqual(1, target.GetVertex(0));
            Assert.AreEqual(2, target.GetVertex(1));
            Assert.IsTrue(target.VertexIsNull(2));

            target.CopyVertices(null);
            Assert.AreEqual(1, target.GetVertex(0));
        }

        /// <summary>
        /// Region sentinels follow the Recast constants.
        /// </summary>
        [TestMethod]
        public void RegionSentinels_MatchRecastValues()
        {
            Assert.IsTrue(IndexedPolygon.HasMultipleRegions(0));
            Assert.IsFalse(IndexedPolygon.HasMultipleRegions(1));
            Assert.IsTrue(IndexedPolygon.IsNull(-1));
            Assert.IsFalse(IndexedPolygon.IsNull(0));
        }

        /// <summary>
        /// Adjacency flags expose external links and portal directions.
        /// </summary>
        [TestMethod]
        public void AdjacencyFlags_ExposeLinkAndDirection()
        {
            var poly = new IndexedPolygon(3, true);

            poly.SetAdjacency(0, Edge.DT_EXT_LINK | 2);
            Assert.IsTrue(poly.IsExternalLink(0));
            Assert.IsTrue(poly.HasDirection(0));
            Assert.AreEqual(2, poly.GetDirection(0));
            Assert.IsFalse(poly.AdjacencyIsNull(0));

            poly.SetAdjacency(1, Edge.DT_PORTAL_FLAG);
            Assert.IsFalse(poly.IsExternalLink(1));
            Assert.IsFalse(poly.HasDirection(1));
            Assert.AreEqual(Edge.DT_PORTAL_FLAG, poly.GetDirection(1));

            poly.SetAdjacency(2, -1);
            Assert.IsTrue(poly.AdjacencyIsNull(2));
            Assert.IsFalse(poly.IsExternalLink(2));
        }

        /// <summary>
        /// GetCenter2D averages the vertex coordinates over the polygon capacity.
        /// </summary>
        [TestMethod]
        public void GetCenter2D_AveragesVertexCoordinates()
        {
            Vector3I[] verts = [new Vector3I(2, 0, 4), new Vector3I(9, 9, 9)];
            var poly = new IndexedPolygon(2);
            poly.SetVertex(0, 0);

            var (x, y) = poly.GetCenter2D(verts);

            Assert.AreEqual(1, x);
            Assert.AreEqual(2, y);
        }

        /// <summary>
        /// Merge joins two polygons around a shared edge into a new polygon.
        /// </summary>
        [TestMethod]
        public void Merge_JoinsPolygonsAroundSharedEdge()
        {
            var pa = new IndexedPolygon(4);
            for (int i = 0; i < 4; i++)
                pa.SetVertex(i, i);

            var pb = new IndexedPolygon(4);
            pb.SetVertex(0, 1);
            pb.SetVertex(1, 0);
            pb.SetVertex(2, 4);
            pb.SetVertex(3, 5);

            var merged = IndexedPolygon.Merge(pa, pb, 0, 0);

            Assert.AreEqual(6, merged.Capacity);
            Assert.AreEqual(6, merged.CountPolyVerts());
            Assert.AreSequenceEqual([1, 2, 3, 0, 4, 5], merged.GetVertices());
        }

        /// <summary>
        /// CreateInitialPolygons builds one polygon per valid triangle.
        /// </summary>
        [TestMethod]
        public void CreateInitialPolygons_BuildsOnePolygonPerValidTriangle()
        {
            int[] indices = [10, 20, 30];
            Vector3I[] tris = [new Vector3I(0, 1, 2), new Vector3I(1, 1, 2)];

            IndexedPolygon[] polys = IndexedPolygon.CreateInitialPolygons(indices, tris);

            Assert.HasCount(1, polys);
            Assert.AreEqual(3, polys[0].CountPolyVerts());
            Assert.AreSequenceEqual([10, 20, 30], polys[0].GetVertices());

            Assert.IsEmpty(IndexedPolygon.CreateInitialPolygons(indices, []));
        }

        /// <summary>
        /// ToString reports the indices plus adjacency when enabled.
        /// </summary>
        [TestMethod]
        public void ToString_ReportsIndicesAndOptionalAdjacency()
        {
            Assert.AreEqual("Indices: -1,-1", new IndexedPolygon(2).ToString());
            Assert.AreEqual("Indices: -1,-1; Adjacency: -1,-1", new IndexedPolygon(2, true).ToString());
        }
    }
}