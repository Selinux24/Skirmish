using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class TileCacheLayerTests
    {
        // Flat walkable layer by default; heights/areas/connections can be overridden.
        private static TileCacheLayer BuildLayer(int w, int h, int[] heights = null, AreaTypes[] areas = null, int[] connections = null)
        {
            heights ??= [.. Enumerable.Repeat(0, w * h)];
            areas ??= [.. Enumerable.Repeat(AreaTypes.RC_WALKABLE_AREA, w * h)];
            connections ??= new int[w * h];

            var tile = new CompressedTile
            {
                Header = new TileCacheLayerHeader { Width = w, Height = h },
                Data = new TileCacheLayerData { Heights = heights, Areas = areas, Connections = connections },
            };

            return new TileCacheLayer(tile);
        }

        [TestMethod]
        public void Constructor_PopulatesHeaderAndData()
        {
            var tcl = BuildLayer(4, 4);

            Assert.AreEqual(4, tcl.Header.Width);
            Assert.AreEqual(4, tcl.Header.Height);
            Assert.AreEqual(0, tcl.GetHeight(0));
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, tcl.GetArea(0));
            Assert.AreEqual(0, tcl.GetConnection(0));
            Assert.HasCount(16, tcl.IterateLayer(), "A 4x4 layer iterates 16 cells.");
        }

        [TestMethod]
        public void SetArea_RoundTrip()
        {
            var tcl = BuildLayer(4, 4);
            tcl.SetArea(3, AreaTypes.RC_NULL_AREA);

            Assert.AreEqual(AreaTypes.RC_NULL_AREA, tcl.GetArea(3));
        }

        [TestMethod]
        public void BuildRegions_FlatLayer_Succeeds()
        {
            var tcl = BuildLayer(8, 8);

            Assert.IsTrue(tcl.BuildRegions(4), "A flat walkable layer partitions into a region.");
            Assert.AreNotEqual(LayerMonotoneRegion.NULL_ID, tcl.GetRegion(0));
        }

        [TestMethod]
        public void BuildRegions_MixedAreasAndHeights_Succeeds()
        {
            var heights = Enumerable.Repeat(0, 64).ToArray();
            heights[36] = 5; heights[37] = 5; heights[44] = 5; heights[45] = 5; // raised 2x2 block
            var areas = Enumerable.Repeat(AreaTypes.RC_WALKABLE_AREA, 64).ToArray();
            areas[0] = AreaTypes.RC_NULL_AREA; // one unwalkable cell

            var tcl = BuildLayer(8, 8, heights, areas);

            Assert.IsTrue(tcl.BuildRegions(4), "Mixed layer still partitions.");
            Assert.AreNotEqual(LayerMonotoneRegion.NULL_ID, tcl.GetRegion(36));
        }

        [TestMethod]
        public void GetCornerHeight_AfterBuildRegions()
        {
            var tcl = BuildLayer(8, 8);
            Assert.IsTrue(tcl.BuildRegions(4));

            int height = tcl.GetCornerHeight(new VertexWithNeigbour(2, 0, 2, 0), 4, out _);

            Assert.AreEqual(0, height, "Flat layer corner height is zero.");
        }

        [TestMethod]
        public void GetCornerHeight_SkipsSteppedNeighbours()
        {
            var heights = Enumerable.Repeat(0, 64).ToArray();
            heights[36] = 5; heights[37] = 5; heights[44] = 5; heights[45] = 5;
            var tcl = BuildLayer(8, 8, heights);
            Assert.IsTrue(tcl.BuildRegions(4));

            // Neighbours at the raised block exceed the climb, so they are skipped.
            int height = tcl.GetCornerHeight(new VertexWithNeigbour(4, 0, 4, 0), 4, out _);

            Assert.AreEqual(0, height);
        }

        [TestMethod]
        public void BuildContourSet_InteriorBlock_ProducesContour()
        {
            // Walkable 4x4 block kept away from the border so the contour walk stays in bounds.
            var areas = Enumerable.Repeat(AreaTypes.RC_NULL_AREA, 64).ToArray();
            for (int r = 2; r <= 5; r++)
            {
                for (int c = 2; c <= 5; c++)
                {
                    areas[c + r * 8] = AreaTypes.RC_WALKABLE_AREA;
                }
            }

            var tcl = BuildLayer(8, 8, areas: areas);
            Assert.IsTrue(tcl.BuildRegions(4));

            var cset = tcl.BuildContourSet(4, 1f);
            var contour = cset.FindContour(0);

            Assert.IsNotNull(contour, "The interior block yields one contour.");
            Assert.IsTrue(contour.Value.HasVertices());
            Assert.HasCount(1, cset.IterateContours().Where(e => e.c.HasVertices()).ToList(), "Exactly one non-empty contour.");
        }
    }
}