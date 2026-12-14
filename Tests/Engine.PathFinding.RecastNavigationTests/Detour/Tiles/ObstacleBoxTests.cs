using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    /// <summary>
    /// Unit tests for ObstacleBox.
    /// </summary>
    [TestClass]
    public sealed class ObstacleBoxTests
    {
        /// <summary>
        /// Builds a tile cache layer with the given dimensions and height values.
        /// </summary>
        private static TileCacheLayer BuildLayer(int width, int height, int[] heights = null)
        {
            var tile = new CompressedTile
            {
                Header = new TileCacheLayerHeader { Width = width, Height = height },
                Data = new TileCacheLayerData
                {
                    Heights = heights ?? new int[width * height],
                    Areas = new AreaTypes[width * height],
                    Connections = new int[width * height],
                },
            };
            return new TileCacheLayer(tile);
        }

        /// <summary>
        /// The bounding box constructor keeps the given bounds.
        /// </summary>
        [TestMethod]
        public void GetBounds_FromBoundingBox_ReturnsBounds()
        {
            var bbox = new BoundingBox(new Vector3(-1, -2, -3), new Vector3(4, 5, 6));
            var obstacle = new ObstacleBox(bbox);

            var bounds = obstacle.GetBounds();
            Assert.AreEqual(-1f, bounds.Minimum.X);
            Assert.AreEqual(-2f, bounds.Minimum.Y);
            Assert.AreEqual(-3f, bounds.Minimum.Z);
            Assert.AreEqual(4f, bounds.Maximum.X);
            Assert.AreEqual(5f, bounds.Maximum.Y);
            Assert.AreEqual(6f, bounds.Maximum.Z);
        }

        /// <summary>
        /// The min/max constructor keeps the given bounds.
        /// </summary>
        [TestMethod]
        public void GetBounds_FromMinMax_ReturnsBounds()
        {
            var obstacle = new ObstacleBox(new Vector3(-1, -2, -3), new Vector3(4, 5, 6));

            var bounds = obstacle.GetBounds();
            Assert.AreEqual(-1f, bounds.Minimum.X);
            Assert.AreEqual(4f, bounds.Maximum.X);
            Assert.AreEqual(-3f, bounds.Minimum.Z);
            Assert.AreEqual(6f, bounds.Maximum.Z);
        }

        /// <summary>
        /// Marking a box that overlaps the layer sets the area on covered cells only.
        /// </summary>
        [TestMethod]
        public void MarkArea_OverlappingLayer_MarksCells()
        {
            var layer = BuildLayer(6, 6);
            var obstacle = new ObstacleBox(new Vector3(-1, -1, -1), new Vector3(3, 1, 3));

            Assert.IsTrue(obstacle.MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            // Covered cells (x and z within 0..3) are marked.
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(0));
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(3 + 3 * 6));

            // Uncovered cells keep the default null area.
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(5 + 5 * 6));
        }

        /// <summary>
        /// Boxes fully outside the layer are skipped without marking anything.
        /// </summary>
        [TestMethod]
        public void MarkArea_FullyOutsideLayer_ReturnsTrueWithoutMarking()
        {
            var layer = BuildLayer(6, 6);
            var orig = Vector3.Zero;

            // Right of the layer (min x >= width).
            Assert.IsTrue(new ObstacleBox(new Vector3(10, -1, 0), new Vector3(12, 1, 2))
                .MarkArea(ref layer, orig, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));
            // Left of the layer (max x < 0).
            Assert.IsTrue(new ObstacleBox(new Vector3(-5, -1, 0), new Vector3(-1, 1, 2))
                .MarkArea(ref layer, orig, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));
            // Beyond the z extent (min z >= height).
            Assert.IsTrue(new ObstacleBox(new Vector3(0, -1, 10), new Vector3(2, 1, 12))
                .MarkArea(ref layer, orig, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));
            // Before the z extent (max z < 0).
            Assert.IsTrue(new ObstacleBox(new Vector3(0, -1, -5), new Vector3(2, 1, -1))
                .MarkArea(ref layer, orig, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            for (int i = 0; i < layer.Header.Width * layer.Header.Height; i++)
            {
                Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(i));
            }
        }

        /// <summary>
        /// A box straddling all edges is clamped to the layer and marks every cell.
        /// </summary>
        [TestMethod]
        public void MarkArea_StraddlingEdges_ClampsToBounds()
        {
            var layer = BuildLayer(6, 6);
            var obstacle = new ObstacleBox(new Vector3(-3, -1, -3), new Vector3(10, 1, 10));

            Assert.IsTrue(obstacle.MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            for (int i = 0; i < layer.Header.Width * layer.Header.Height; i++)
            {
                Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(i));
            }
        }

        /// <summary>
        /// Cells whose height falls outside the box Y range are skipped.
        /// </summary>
        [TestMethod]
        public void MarkArea_AboveHeights_SkipsCells()
        {
            var layer = BuildLayer(6, 6);
            var obstacle = new ObstacleBox(new Vector3(-1, 10, -1), new Vector3(3, 12, 3));

            Assert.IsTrue(obstacle.MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(0));
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(3 + 3 * 6));
        }
    }
}