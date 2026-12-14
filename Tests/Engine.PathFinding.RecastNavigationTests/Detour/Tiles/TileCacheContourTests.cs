using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class TileCacheContourTests
    {
        // Flat walkable layer so corner heights resolve to the vertex height.
        private static TileCacheLayer BuildLayer(int w, int h)
        {
            var tile = new CompressedTile
            {
                Header = new TileCacheLayerHeader { Width = w, Height = h },
                Data = new TileCacheLayerData
                {
                    Heights = new int[w * h],
                    Areas = [.. Enumerable.Repeat(AreaTypes.RC_WALKABLE_AREA, w * h)],
                    Connections = new int[w * h],
                },
            };

            return new TileCacheLayer(tile);
        }

        // Square contour in cell space on a flat 8x8 layer.
        private static TileCacheContour BuildContour()
        {
            var tcl = BuildLayer(8, 8);
            Assert.IsTrue(tcl.BuildRegions(4), "The flat layer partitions into regions.");

            // Winding must match the orientation ear clipping expects (negative signed area in XZ).
            var verts = new VertexWithNeigbour[]
            {
                new(2, 0, 2, 0),
                new(2, 0, 6, 0),
                new(6, 0, 6, 0),
                new(6, 0, 2, 0),
            };

            var contour = new TileCacheContour { RegionId = 3, Area = AreaTypes.RC_WALKABLE_AREA };
            contour.StoreVerts(verts, verts.Length, tcl, 4);
            return contour;
        }

        [TestMethod]
        public void EmptyContour_HasNoVertices()
        {
            var contour = default(TileCacheContour);

            Assert.IsFalse(contour.HasVertices());
            Assert.AreEqual(0, contour.GetVertexCount());
            Assert.IsEmpty(contour.IterateVertices());
            Assert.IsEmpty(contour.IterateSegments());
            Assert.IsEmpty(contour.IterateTriangles());
            Assert.IsEmpty(contour.Triangulate(), "An empty contour cannot be triangulated.");
        }

        [TestMethod]
        public void EmptyContour_CenterIsZero()
        {
            var center = default(TileCacheContour).GetContourCenter(Vector3.Zero, 1f, 1f);

            Assert.AreEqual(0f, center.X, 0.001f);
            Assert.AreEqual(0f, center.Y, 0.001f);
            Assert.AreEqual(0f, center.Z, 0.001f);
        }

        [TestMethod]
        public void StoreVerts_PopulatesContour()
        {
            var contour = BuildContour();

            Assert.IsTrue(contour.HasVertices());
            Assert.AreEqual(4, contour.GetVertexCount());
            Assert.AreEqual(3, contour.RegionId);
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, contour.Area);

            var v0 = contour.GetVertex(0);
            Assert.AreEqual(2, v0.X);
            Assert.AreEqual(0, v0.Y);
            Assert.AreEqual(2, v0.Z);
        }

        [TestMethod]
        public void StoreVerts_IteratesVerticesSegmentsAndTriangles()
        {
            var contour = BuildContour();

            Assert.HasCount(4, contour.IterateVertices());
            Assert.HasCount(4, contour.IterateSegments());
            Assert.HasCount(4, contour.IterateTriangles());
        }

        [TestMethod]
        public void StoreVerts_TriangulatesConvexContour()
        {
            var tris = BuildContour().Triangulate();

            // A convex quad yields n-2 = 2 triangles, each stored as one Vector3I of vertex indices.
            Assert.HasCount(2, tris, "A convex quad triangulates into two triangles.");
        }

        [TestMethod]
        public void StoreVerts_ComputesCenter()
        {
            var center = BuildContour().GetContourCenter(Vector3.Zero, 1f, 1f);

            Assert.AreEqual(4f, center.X, 0.01f);
            Assert.AreEqual(0f, center.Y, 0.01f);
            Assert.AreEqual(4f, center.Z, 0.01f);
        }

        [TestMethod]
        public void StoreVerts_ZeroCount_LeavesContourEmpty()
        {
            var contour = new TileCacheContour();
            contour.StoreVerts([], 0, BuildLayer(8, 8), 4);

            Assert.IsFalse(contour.HasVertices());
            Assert.AreEqual(0, contour.GetVertexCount());
        }
    }
}