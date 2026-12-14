using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    /// <summary>
    /// Unit tests for ObstacleCylinder.
    /// </summary>
    [TestClass]
    public sealed class ObstacleCylinderTests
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
        /// The bounding box is centered on the cylinder center with radius and half height.
        /// </summary>
        [TestMethod]
        public void GetBounds_AroundCenter_ReturnsExpandedBox()
        {
            var obstacle = new ObstacleCylinder(new BoundingCylinder(new Vector3(1, 2, 3), 2f, 4f));

            var bounds = obstacle.GetBounds();
            Assert.AreEqual(-1f, bounds.Minimum.X);
            Assert.AreEqual(0f, bounds.Minimum.Y);
            Assert.AreEqual(1f, bounds.Minimum.Z);
            Assert.AreEqual(3f, bounds.Maximum.X);
            Assert.AreEqual(4f, bounds.Maximum.Y);
            Assert.AreEqual(5f, bounds.Maximum.Z);
        }

        /// <summary>
        /// Marking a cylinder inside the layer marks only cells within the radius.
        /// </summary>
        [TestMethod]
        public void MarkArea_InsideLayer_MarksCircleCells()
        {
            var layer = BuildLayer(8, 8);
            var obstacle = new ObstacleCylinder(new BoundingCylinder(new Vector3(2, 0, 2), 2f, 2f));

            Assert.IsTrue(obstacle.MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            // Inside the radius: marked.
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(2 + 2 * 8));
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(0));

            // Outside the radius: not marked.
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(4 + 4 * 8));
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(7 + 7 * 8));
        }

        /// <summary>
        /// Cylinders fully outside the layer are skipped without marking anything.
        /// </summary>
        [TestMethod]
        public void MarkArea_FullyOutsideLayer_ReturnsTrueWithoutMarking()
        {
            var layer = BuildLayer(8, 8);
            var orig = Vector3.Zero;

            // Right of the layer (min x >= width).
            Assert.IsTrue(new ObstacleCylinder(new BoundingCylinder(new Vector3(20, 0, 0), 1f, 2f))
                .MarkArea(ref layer, orig, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));
            // Beyond the z extent (min z >= height).
            Assert.IsTrue(new ObstacleCylinder(new BoundingCylinder(new Vector3(0, 0, 20), 1f, 2f))
                .MarkArea(ref layer, orig, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            for (int i = 0; i < layer.Header.Width * layer.Header.Height; i++)
            {
                Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(i));
            }
        }

        /// <summary>
        /// Cylinders straddling edges are clamped to the layer bounds.
        /// </summary>
        [TestMethod]
        public void MarkArea_StraddlingEdges_ClampsToBounds()
        {
            var layer = BuildLayer(8, 8);

            // Straddles the near corner: bounds clamp to 0.
            Assert.IsTrue(new ObstacleCylinder(new BoundingCylinder(Vector3.Zero, 2f, 2f))
                .MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(0));
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(2 + 2 * 8));

            // Straddles the far corner: bounds clamp to width/height - 1.
            Assert.IsTrue(new ObstacleCylinder(new BoundingCylinder(new Vector3(7, 0, 7), 2f, 2f))
                .MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(7 + 7 * 8));
        }

        /// <summary>
        /// Cells whose height falls outside the cylinder Y range are skipped.
        /// </summary>
        [TestMethod]
        public void MarkArea_AboveHeights_SkipsCells()
        {
            var layer = BuildLayer(8, 8);
            var obstacle = new ObstacleCylinder(new BoundingCylinder(new Vector3(2, 10, 2), 2f, 2f));

            Assert.IsTrue(obstacle.MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(2 + 2 * 8));
        }
    }
}