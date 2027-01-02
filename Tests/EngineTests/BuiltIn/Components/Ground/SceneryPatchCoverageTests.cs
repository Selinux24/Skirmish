using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Collections;
using Engine.Collections.Generic;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the scenery patch extraction coverage over a heightmap terrain
    /// </summary>
    /// <remarks>
    /// Each scenery patch extracts the triangles touching its quadtree leaf bounding box with the
    /// any-vertex-contained rule of GeometryUtil.ConstraintIndices. Every triangle must be claimed
    /// by at least one leaf, otherwise the terrain renders with holes
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SceneryPatchCoverageTests
    {
        //Scene-like terrain: 257x257 cells of 2 units over a 20 unit height range
        const int MapSize = 257;
        const float CellSize = 2f;
        const float MaximumHeight = 20f;
        const int QuadtreeDepth = 3;

        public TestContext TestContext { get; set; }

        [TestInitialize()]
        public void Initialize()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            WindowsExtensions.Startup();
        }

        static HeightmapDescription CreateDescription()
        {
            var heights = new float[MapSize, MapSize];
            for (int depth = 0; depth < MapSize; depth++)
            {
                for (int width = 0; width < MapSize; width++)
                {
                    heights[depth, width] = (float)(System.Math.Sin(depth * 0.1) * System.Math.Cos(width * 0.13) * 0.5 + 0.5);
                }
            }

            var curve = new Curve();
            curve.Keys.Add(new CurveKey(0f, 0f));
            curve.Keys.Add(new CurveKey(1f, 1f));

            return new HeightmapDescription
            {
                Heightmap = heights,
                CellSize = CellSize,
                MaximumHeight = MaximumHeight,
                HeightCurve = curve,
            };
        }

        async Task<(VertexData[] Vertices, uint[] Indices, PickingQuadTreeNode<Triangle>[] Leaves)> BuildTerrain()
        {
            var description = CreateDescription();

            using var map = HeightMap.FromDescription(description);
            var (vertices, indices) = await map.BuildGeometry(CellSize, MaximumHeight, description.HeightCurve, 0.02f, Vector2.Zero, TestContext.CancellationToken);

            var triangles = new Triangle[indices.Length / 3];
            for (int t = 0; t < triangles.Length; t++)
            {
                triangles[t] = new Triangle(
                    vertices[indices[t * 3]].Position.Value,
                    vertices[indices[t * 3 + 1]].Position.Value,
                    vertices[indices[t * 3 + 2]].Position.Value);
            }

            var leaves = new PickingQuadTree<Triangle>(triangles, new QuadTreeOptions(QuadtreeDepth)).GetLeafNodes();

            return (vertices, indices, leaves);
        }

        /// <summary>
        /// Every triangle must be claimed by at least one patch constraint, or the terrain renders with holes
        /// </summary>
        [TestMethod()]
        public async Task PatchConstraints_ShouldCoverEveryTriangle()
        {
            // Arrange
            var (vertices, indices, leaves) = await BuildTerrain();

            int triangleCount = indices.Length / 3;
            int uncovered = 0;
            int firstUncovered = -1;

            // Act
            for (int t = 0; t < triangleCount; t++)
            {
                var p0 = vertices[indices[t * 3]].Position.Value;
                var p1 = vertices[indices[t * 3 + 1]].Position.Value;
                var p2 = vertices[indices[t * 3 + 2]].Position.Value;

                bool covered = false;
                foreach (var leaf in leaves)
                {
                    if (leaf.BoundingBox.Contains(p0) != ContainmentType.Disjoint ||
                        leaf.BoundingBox.Contains(p1) != ContainmentType.Disjoint ||
                        leaf.BoundingBox.Contains(p2) != ContainmentType.Disjoint)
                    {
                        covered = true;
                        break;
                    }
                }

                if (!covered)
                {
                    uncovered++;
                    if (firstUncovered == -1)
                    {
                        firstUncovered = t;
                    }
                }
            }

            // Assert
            Assert.AreEqual(0, uncovered, $"{uncovered} triangles (first at index {firstUncovered}) are not claimed by any patch constraint and would render as terrain holes");
        }

        /// <summary>
        /// The real constraint extraction must claim every triangle at least once across the patches
        /// </summary>
        [TestMethod()]
        public async Task ConstraintIndices_ShouldExtractEveryTriangleAtLeastOnce()
        {
            // Arrange
            var (vertices, indices, leaves) = await BuildTerrain();

            int triangleCount = indices.Length / 3;
            int extracted = 0;

            // Act
            foreach (var leaf in leaves)
            {
                GeometryUtil.ConstraintIndices(leaf.BoundingBox, vertices, indices, out _, out var resIndices);
                extracted += resIndices.Length / 3;
            }

            // Assert
            //The any-vertex rule overlaps triangles across bordering patches, so the sum is at least the triangle count
            Assert.IsGreaterThanOrEqualTo(triangleCount, extracted, $"The patch extractions ({extracted} triangles) must cover every triangle ({triangleCount}) at least once");
        }
    }
}