using System.Linq;
using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    /// <summary>
    /// Unit tests for HeightfieldLayerSet.
    /// </summary>
    [TestClass]
    public sealed class HeightfieldLayerSetTests
    {
        private static readonly BoundingBox PlaneBounds =
            new(new Vector3(-5, 0, -5), new Vector3(5, 0, 5));

        /// <summary>
        /// Builds a compact heightfield from a flat plane.
        /// </summary>
        private static (CompactHeightfield chf, SoloConfig cfg) Build()
        {
            var plane = GeometryUtil.CreateXZPlane(10, 10, 0);
            var tris = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);
            var settings = BuildSettings.CreateDefault();
            var cfg = SoloConfig.GetConfig(settings, GraphAgentType.Default, PlaneBounds);

            var hf = Heightfield.Build(cfg, cfg.Bounds);
            hf.Rasterize(tris, cfg.WalkableSlopeAngle, cfg.WalkableClimb);
            hf.FilterHeightfield(cfg);

            return (CompactHeightfield.Build(hf, cfg.WalkableHeight, cfg.WalkableClimb), cfg);
        }

        /// <summary>
        /// Builds an empty (no spans) compact heightfield.
        /// </summary>
        private static CompactHeightfield BuildEmpty(SoloConfig cfg)
        {
            var hf = Heightfield.Build(cfg, cfg.Bounds);
            return CompactHeightfield.Build(hf, cfg.WalkableHeight, cfg.WalkableClimb);
        }

        /// <summary>
        /// Empty is an empty set and allocates no tiles.
        /// </summary>
        [TestMethod]
        public void Empty_AllocatesNoTiles()
        {
            var set = HeightfieldLayerSet.Empty;

            Assert.IsNotNull(set);
            Assert.IsEmpty(set.AllocateTiles(0, 0));
        }

        /// <summary>
        /// Build on a flat plane produces a set that allocates one tile per layer.
        /// </summary>
        [TestMethod]
        public void Build_FlatPlane_AllocatesTiles()
        {
            var (chf, cfg) = Build();

            var set = HeightfieldLayerSet.Build(chf, cfg.BorderSize, cfg.WalkableHeight);

            Assert.IsNotNull(set);

            var tiles = set.AllocateTiles(5, 6).ToArray();
            Assert.IsGreaterThanOrEqualTo(1, tiles.Length);
            Assert.IsTrue(tiles.All(t => t.Header.TX == 5 && t.Header.TY == 6));

            chf.Release();
        }

        /// <summary>
        /// Build on an empty heightfield returns the empty set.
        /// </summary>
        [TestMethod]
        public void Build_EmptyHeightfield_ReturnsEmpty()
        {
            var (_, cfg) = Build();
            var chf = BuildEmpty(cfg);

            var set = HeightfieldLayerSet.Build(chf, cfg.BorderSize, cfg.WalkableHeight);

            Assert.IsNotNull(set);
            Assert.IsEmpty(set.AllocateTiles(0, 0));

            chf.Release();
        }
    }
}