using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Reflection;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    /// <summary>
    /// Unit tests for ObstacleOrientedBox.
    /// </summary>
    [TestClass]
    public sealed class ObstacleOrientedBoxTests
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
        /// Reads the private Y rotation stored by the obstacle.
        /// </summary>
        private static float GetYRadians(ObstacleOrientedBox obstacle)
        {
            var field = typeof(ObstacleOrientedBox).GetField("yRadians", BindingFlags.NonPublic | BindingFlags.Instance);
            return (float)field.GetValue(obstacle);
        }

        /// <summary>
        /// A translation-only transform keeps center and extents and has no Y rotation.
        /// </summary>
        [TestMethod]
        public void Constructor_TranslationOnly_StoresCenterAndExtents()
        {
            var obbox = new OrientedBoundingBox(new Vector3(-1, -1, -1), new Vector3(2, 1, 2));
            var obstacle = new ObstacleOrientedBox(obbox);

            Assert.AreEqual(0f, GetYRadians(obstacle), 1e-4f);

            // Center (0.5, 0, 0.5) with max radius 1.41 * 1.5.
            var bounds = obstacle.GetBounds();
            Assert.AreEqual(0.5f - 1.41f * 1.5f, bounds.Minimum.X, 1e-3f);
            Assert.AreEqual(0.5f + 1.41f * 1.5f, bounds.Maximum.X, 1e-3f);
            Assert.AreEqual(-1f, bounds.Minimum.Y);
            Assert.AreEqual(1f, bounds.Maximum.Y);
        }

        /// <summary>
        /// A Y axis rotation is extracted with its angle.
        /// </summary>
        [TestMethod]
        public void Constructor_YRotation_ExtractsAngle()
        {
            var obbox = new OrientedBoundingBox
            {
                Extents = new Vector3(2, 0.5f, 0.5f),
                Transformation = Matrix4x4.RotationY(MathF.PI / 2f) * Matrix4x4.Translation(new Vector3(2, 0, 2)),
            };
            var obstacle = new ObstacleOrientedBox(obbox);

            Assert.AreEqual(MathF.PI / 2f, GetYRadians(obstacle), 1e-4f);
        }

        /// <summary>
        /// A rotation around the down axis is extracted negated.
        /// </summary>
        [TestMethod]
        public void Constructor_DownRotation_NegatesAngle()
        {
            var obbox = new OrientedBoundingBox
            {
                Extents = new Vector3(2, 0.5f, 0.5f),
                Transformation = Matrix4x4.RotationAxis(Vector3.Down, MathF.PI / 2f) * Matrix4x4.Translation(new Vector3(2, 0, 2)),
            };
            var obstacle = new ObstacleOrientedBox(obbox);

            Assert.AreEqual(-MathF.PI / 2f, GetYRadians(obstacle), 1e-4f);
        }

        /// <summary>
        /// Rotations outside the Y axis are ignored.
        /// </summary>
        [TestMethod]
        public void Constructor_NonYRotation_IgnoresRotation()
        {
            var obbox = new OrientedBoundingBox
            {
                Extents = new Vector3(2, 0.5f, 0.5f),
                Transformation = Matrix4x4.RotationX(0.7f) * Matrix4x4.Translation(new Vector3(2, 0, 2)),
            };
            var obstacle = new ObstacleOrientedBox(obbox);

            Assert.AreEqual(0f, GetYRadians(obstacle), 1e-4f);
        }

        /// <summary>
        /// A transform that cannot be decompose throws.
        /// </summary>
        [TestMethod]
        public void Constructor_BadTransform_Throws()
        {
            var obbox = new OrientedBoundingBox
            {
                Extents = new Vector3(1, 1, 1),
                Transformation = Matrix4x4.Zero,
            };

            Assert.ThrowsExactly<ArgumentException>(() => new ObstacleOrientedBox(obbox));
        }

        /// <summary>
        /// An unrotated box marks its axis aligned footprint.
        /// </summary>
        [TestMethod]
        public void MarkArea_TranslationOnly_MarksAlignedFootprint()
        {
            var layer = BuildLayer(8, 8);
            var obbox = new OrientedBoundingBox(new Vector3(-1, -1, -1), new Vector3(2, 1, 2));
            var obstacle = new ObstacleOrientedBox(obbox);

            Assert.IsTrue(obstacle.MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(0));
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(2 + 2 * 8));
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(7 + 7 * 8));
        }

        /// <summary>
        /// Boxes fully outside the layer are skipped without marking anything.
        /// </summary>
        [TestMethod]
        public void MarkArea_FullyOutsideLayer_ReturnsTrueWithoutMarking()
        {
            var layer = BuildLayer(8, 8);
            var orig = Vector3.Zero;

            // Left of the layer (max x < 0).
            Assert.IsTrue(new ObstacleOrientedBox(new OrientedBoundingBox
            {
                Extents = new Vector3(1, 0.5f, 0.5f),
                Transformation = Matrix4x4.Translation(new Vector3(-30, 0, 0)),
            }).MarkArea(ref layer, orig, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            // Right of the layer (min x >= width).
            Assert.IsTrue(new ObstacleOrientedBox(new OrientedBoundingBox
            {
                Extents = new Vector3(1, 0.5f, 0.5f),
                Transformation = Matrix4x4.Translation(new Vector3(30, 0, 0)),
            }).MarkArea(ref layer, orig, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            for (int i = 0; i < layer.Header.Width * layer.Header.Height; i++)
            {
                Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(i));
            }
        }

        /// <summary>
        /// A thin box rotated 90 degrees around Y marks the rotated footprint.
        /// </summary>
        [TestMethod]
        public void MarkArea_YRotation_MarksRotatedFootprint()
        {
            var layer = BuildLayer(8, 8);
            var obbox = new OrientedBoundingBox
            {
                Extents = new Vector3(2, 0.5f, 0.5f),
                Transformation = Matrix4x4.RotationY(MathF.PI / 2f) * Matrix4x4.Translation(new Vector3(2, 0, 2)),
            };
            var obstacle = new ObstacleOrientedBox(obbox);

            Assert.IsTrue(obstacle.MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            // The thin axis now runs along Z: cells near the center column are marked.
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(2));
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(1 + 8));
            // Cells beyond the thin extent are rejected by the rotation filter.
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(0 + 2 * 8));
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(4 + 2 * 8));
        }

        /// <summary>
        /// A wide axis rejection uses the other rotation filter branch.
        /// </summary>
        [TestMethod]
        public void MarkArea_WideAxis_RejectsOutOfRangeCells()
        {
            var layer = BuildLayer(8, 8);
            var obbox = new OrientedBoundingBox
            {
                Extents = new Vector3(0.5f, 0.5f, 2f),
                Transformation = Matrix4x4.Translation(new Vector3(2, 0, 2)),
            };
            var obstacle = new ObstacleOrientedBox(obbox);

            Assert.IsTrue(obstacle.MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            // Thin along Z: the center cell is marked, wide-axis cells are rejected.
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(2 + 2 * 8));
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(0 + 2 * 8));
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(4 + 2 * 8));
        }

        /// <summary>
        /// Boxes straddling edges are clamped to the layer bounds.
        /// </summary>
        [TestMethod]
        public void MarkArea_StraddlingEdges_ClampsToBounds()
        {
            var layer = BuildLayer(8, 8);
            var obbox = new OrientedBoundingBox
            {
                Extents = new Vector3(1, 0.5f, 0.5f),
                Transformation = Matrix4x4.Translation(Vector3.Zero),
            };
            var obstacle = new ObstacleOrientedBox(obbox);

            Assert.IsTrue(obstacle.MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(0));
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(1 + 8));

            var far = new ObstacleOrientedBox(new OrientedBoundingBox
            {
                Extents = new Vector3(1, 0.5f, 0.5f),
                Transformation = Matrix4x4.Translation(new Vector3(7, 0, 7)),
            });
            Assert.IsTrue(far.MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, layer.GetArea(7 + 7 * 8));
        }

        /// <summary>
        /// Cells whose height falls outside the box Y range are skipped.
        /// </summary>
        [TestMethod]
        public void MarkArea_AboveHeights_SkipsCells()
        {
            var layer = BuildLayer(8, 8);
            var obbox = new OrientedBoundingBox
            {
                Extents = new Vector3(1, 0.5f, 0.5f),
                Transformation = Matrix4x4.Translation(new Vector3(2, 10, 2)),
            };
            var obstacle = new ObstacleOrientedBox(obbox);

            Assert.IsTrue(obstacle.MarkArea(ref layer, Vector3.Zero, 1f, 1f, AreaTypes.RC_WALKABLE_AREA));

            Assert.AreEqual(AreaTypes.RC_NULL_AREA, layer.GetArea(2 + 2 * 8));
        }
    }
}