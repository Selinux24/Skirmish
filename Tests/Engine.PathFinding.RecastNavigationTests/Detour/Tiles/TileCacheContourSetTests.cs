using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class TileCacheContourSetTests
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

        // Square 4-vertex contour, useful for segment and geometry checks.
        private static TileCacheContour BuildContour(int regionId)
        {
            var tcl = BuildLayer(8, 8);
            Assert.IsTrue(tcl.BuildRegions(4), "The flat layer partitions into regions.");

            var verts = new VertexWithNeigbour[]
            {
                new(2, 0, 2, 0),
                new(6, 0, 2, 0),
                new(6, 0, 6, 0),
                new(2, 0, 6, 0),
            };

            var contour = new TileCacheContour { RegionId = regionId };
            contour.StoreVerts(verts, verts.Length, tcl, 4);
            return contour;
        }

        [TestMethod]
        public void EmptySet_FindContour_FallsBackToDefaultSlot()
        {
            var set = new TileCacheContourSet(2);

            Assert.IsNull(set.FindContour(5));
            Assert.IsNotNull(set.FindContour(0), "Default contours report region id 0.");
            Assert.IsFalse(set.GetContour(0).HasVertices());
            Assert.HasCount(2, set.IterateContours());
            Assert.IsEmpty(set.IterateContoursVertices());
        }

        [TestMethod]
        public void EmptySet_GetGeometryConfiguration_ReportsZero()
        {
            var set = new TileCacheContourSet(2);
            set.GetGeometryConfiguration(out int maxVertices, out int maxTris, out int maxVertsPerCont);

            Assert.AreEqual(0, maxVertices);
            Assert.AreEqual(0, maxTris);
            Assert.AreEqual(0, maxVertsPerCont);
        }

        [TestMethod]
        public void SetContour_StoresAndFindsByRegion()
        {
            var set = new TileCacheContourSet(2);
            set.SetContour(0, BuildContour(7));

            Assert.AreEqual(7, set.GetContour(0).RegionId);

            var found = set.FindContour(7);
            Assert.IsNotNull(found);
            Assert.AreEqual(7, found.Value.RegionId);
            Assert.IsNull(set.FindContour(1));
        }

        [TestMethod]
        public void IterateContoursVertices_YieldsSegments()
        {
            var set = new TileCacheContourSet(2);
            set.SetContour(0, BuildContour(1));
            set.SetContour(1, BuildContour(2));

            Assert.HasCount(2, set.IterateContours());
            Assert.HasCount(8, set.IterateContoursVertices(), "Each 4-vertex contour yields 4 segments.");
        }

        [TestMethod]
        public void GetGeometryConfiguration_SumsContourSizes()
        {
            var set = new TileCacheContourSet(2);
            set.SetContour(0, BuildContour(1));
            set.GetGeometryConfiguration(out int maxVertices, out int maxTris, out int maxVertsPerCont);

            Assert.AreEqual(4, maxVertices);
            Assert.AreEqual(2, maxTris);
            Assert.AreEqual(4, maxVertsPerCont);
        }
    }
}