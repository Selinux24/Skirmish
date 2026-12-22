using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Crowds
{
    /// <summary>
    /// Regression: the navmesh heightfield quantizes heights to CellHeight units, so the
    /// navmesh surface returned by GetPolyHeight deviates from the true terrain. On relief
    /// terrain a coarse CellHeight terraces the surface; this asserts a finer CellHeight
    /// tracks the terrain more closely (which is why scenes place models on the picked
    /// ground position instead of the navmesh height).
    /// </summary>
    [TestClass()]
    public class NavMeshHeightQuantizationTests
    {
        sealed class PassAllFilter : IGraphQueryFilter
        {
            public bool PassFilter(int polyFlags) => true;
            public bool PassFilter<T>(T polyFlags) where T : Enum => true;
            public float GetAreaCost(int i) => 1f;
            public float GetAreaCost<T>(T i) where T : Enum => 1f;
            public void SetAreaCost(int i, float cost) { }
            public void SetAreaCost<T>(T i, float cost) where T : Enum { }
            public void ClearCosts() { }
            public int GetIncludeFlags() => int.MaxValue;
            public T GetIncludeFlags<T>() where T : Enum => default;
            public void SetIncludeFlags(int flags) { }
            public void SetIncludeFlags<T>(T flags) where T : Enum { }
            public int GetExcludeFlags() => 0;
            public T GetExcludeFlags<T>() where T : Enum => default;
            public void SetExcludeFlags(int flags) { }
            public void SetExcludeFlags<T>(T flags) where T : Enum { }
            public int GetDefaultWalkableAreaType() => 1;
            public T GetDefaultWalkableAreaType<T>() where T : Enum => default;
            public int EvaluateArea(int area) => 1;
            public TAction EvaluateArea<TArea, TAction>(TArea area) where TArea : Enum where TAction : Enum => default;
        }

        static float TerrainHeight(float x, float z) => 2f * MathF.Sin(x * 0.1f) * MathF.Cos(z * 0.1f);

        static Triangle[] BuildTerrainTriangles()
        {
            var grid = GeometryUtil.CreateXZGrid(40, 40, 80, 80);
            for (int i = 0; i < grid.Vertices.Length; i++)
            {
                var v = grid.Vertices[i];
                grid.Vertices[i] = new Vector3(v.X, TerrainHeight(v.X, v.Z), v.Z);
            }
            return GeometryUtil.ComputeTriangleList(grid.Vertices, grid.Indices);
        }

        static (float max, int samples) MeasureError(float cellHeight)
        {
            var tris = BuildTerrainTriangles();
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 0.5f;
            settings.CellHeight = cellHeight;
            settings.PartitionType = SamplePartitionTypes.Layers;
            settings.EdgeMaxError = 1.0f;
            settings.BuildMode = BuildModes.Tiled;
            settings.TileSize = 16;

            var input = new InputGeometry(() => tris);
            input.Refresh(settings);

            var mesh = NavMesh.Build(settings, input, new GraphAgentType { Radius = 1f, Height = 2.5f });
            using var query = new NavMeshQuery(mesh, 64);

            var filter = new PassAllFilter();

            float max = 0;
            int count = 0;

            for (float x = -18f; x <= 18f; x += 1f)
            {
                for (float z = -18f; z <= 18f; z += 1f)
                {
                    var pos = new Vector3(x, TerrainHeight(x, z), z);
                    if (query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), filter, out int r, out var nearestPt) != Status.DT_SUCCESS)
                        continue;

                    if (mesh.GetPolyHeight(r, nearestPt, out float h) != Status.DT_SUCCESS)
                        continue;

                    float err = MathF.Abs(h - TerrainHeight(nearestPt.X, nearestPt.Z));
                    if (err > max) max = err;
                    count++;
                }
            }

            return (max, count);
        }

        [TestMethod()]
        public void HeightQuantization_FinerCellHeightTracksTerrainMoreClosely()
        {
            // A coarse heightfield terraces the relief terrain, so the navmesh surface
            // (GetPolyHeight) deviates more from the true terrain than a finer CellHeight.
            var (maxCoarse, samplesCoarse) = MeasureError(1f);
            var (maxFine, samplesFine) = MeasureError(0.5f);

            Assert.IsGreaterThanOrEqualTo(100, samplesCoarse, "Coarse mesh produced too few walkable samples.");
            Assert.IsGreaterThanOrEqualTo(100, samplesFine, "Fine mesh produced too few walkable samples.");

            Assert.IsLessThan(maxCoarse, maxFine,
                $"Finer CellHeight should reduce max surface error: fine={maxFine:F4} coarse={maxCoarse:F4}");

            // Sanity bound: with CellHeight = CellSize the surface stays within a fraction
            // of a cell of the true terrain on this gentle relief.
            Assert.IsLessThan(0.75f, maxFine,
                $"Max surface error too large for CellHeight=0.5: {maxFine:F4}");
        }
    }
}