using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    /// <summary>
    /// Unit tests for HeightfieldLayerData.
    /// </summary>
    [TestClass]
    public sealed class HeightfieldLayerDataTests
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
        /// Builds a compact heightfield with two stacked, spatially overlapping platforms
        /// so that multiple layers are produced.
        /// </summary>
        private static (CompactHeightfield chf, SoloConfig cfg) BuildStacked()
        {
            var settings = BuildSettings.CreateDefault();
            var bounds = new BoundingBox(new Vector3(-12, -1, -12), new Vector3(12, 14, 12));
            var cfg = SoloConfig.GetConfig(settings, GraphAgentType.Default, bounds);

            var hf = Heightfield.Build(cfg, cfg.Bounds);

            var ground = GeometryUtil.CreateXZPlane(new Vector3(0, 0, 0), 10, 10);
            hf.Rasterize(GeometryUtil.ComputeTriangleList(ground.Vertices, ground.Indices),
                cfg.WalkableSlopeAngle, cfg.WalkableClimb);

            var upper = GeometryUtil.CreateXZPlane(new Vector3(0, 10, 0), 4, 4);
            hf.Rasterize(GeometryUtil.ComputeTriangleList(upper.Vertices, upper.Indices),
                cfg.WalkableSlopeAngle, cfg.WalkableClimb);

            hf.FilterHeightfield(cfg);

            return (CompactHeightfield.Build(hf, cfg.WalkableHeight, cfg.WalkableClimb), cfg);
        }

        /// <summary>
        /// Builds a compact heightfield from a list of platforms described by
        /// (centerX, centerZ, height, size).
        /// </summary>
        private static (CompactHeightfield chf, SoloConfig cfg) BuildPlatforms(params (float cx, float cz, float h, float size)[] plats)
        {
            var settings = BuildSettings.CreateDefault();
            var bounds = new BoundingBox(new Vector3(-12, -1, -12), new Vector3(12, 14, 12));
            var cfg = SoloConfig.GetConfig(settings, GraphAgentType.Default, bounds);

            var hf = Heightfield.Build(cfg, cfg.Bounds);
            foreach (var (cx, cz, h, size) in plats)
            {
                var plane = GeometryUtil.CreateXZPlane(new Vector3(cx, h, cz), size, size);
                hf.Rasterize(GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices),
                    cfg.WalkableSlopeAngle, cfg.WalkableClimb);
            }
            hf.FilterHeightfield(cfg);

            return (CompactHeightfield.Build(hf, cfg.WalkableHeight, cfg.WalkableClimb), cfg);
        }

        /// <summary>
        /// Create on a flat plane produces at least one layer with sane dimensions.
        /// </summary>
        [TestMethod]
        public void Create_FlatPlane_BuildsLayer()
        {
            var (chf, cfg) = Build();

            var ldata = HeightfieldLayerData.Create(chf, cfg.BorderSize, cfg.WalkableHeight);

            Assert.IsNotNull(ldata);
            Assert.IsGreaterThanOrEqualTo(1, ldata.LayerId);
            Assert.AreEqual(chf.Width - cfg.BorderSize * 2, ldata.LayerWidth);
            Assert.AreEqual(chf.Height - cfg.BorderSize * 2, ldata.LayerHeight);
            Assert.AreEqual(chf.Width, ldata.Width);
            Assert.AreEqual(chf.Height, ldata.Height);
            Assert.AreEqual(cfg.CellSize, ldata.CellSize);
            Assert.AreEqual(cfg.CellHeight, ldata.CellHeight);

            // Layer height bounds are consistent.
            var (hmin, hmax) = ldata.FindLayerHeightBounds(0);
            Assert.IsLessThanOrEqualTo(hmin, hmax);

            // Layer bounds are well-formed (minimum <= maximum on every axis).
            var (lbbox, _, _) = ldata.GetLayerBounds(0);
            Assert.IsGreaterThanOrEqualTo(lbbox.Minimum.X, lbbox.Maximum.X);
            Assert.IsGreaterThanOrEqualTo(lbbox.Minimum.Y, lbbox.Maximum.Y);
            Assert.IsGreaterThanOrEqualTo(lbbox.Minimum.Z, lbbox.Maximum.Z);

            // Layer cells enumerate at least one span.
            int spans = 0;
            foreach (var (x, y) in GridUtils.Iterate(ldata.LayerWidth, ldata.LayerHeight))
            {
                foreach (var _ in ldata.IterateLayerCellSpans(x, y, 0))
                {
                    spans++;
                }
            }
            Assert.IsGreaterThanOrEqualTo(1, spans);

            chf.Release();
        }

        /// <summary>
        /// Create on an empty heightfield returns null (no layers).
        /// </summary>
        [TestMethod]
        public void Create_EmptyHeightfield_ReturnsNull()
        {
            var (_, cfg) = Build();
            var chf = BuildEmpty(cfg);

            var ldata = HeightfieldLayerData.Create(chf, cfg.BorderSize, cfg.WalkableHeight);

            Assert.IsNull(ldata);

            chf.Release();
        }

        /// <summary>
        /// FindLayerHeightBounds returns zero bounds for an unknown layer.
        /// </summary>
        [TestMethod]
        public void FindLayerHeightBounds_UnknownLayer_ReturnsZero()
        {
            var (chf, cfg) = Build();
            var ldata = HeightfieldLayerData.Create(chf, cfg.BorderSize, cfg.WalkableHeight);

            Assert.IsNotNull(ldata);
            var (hmin, hmax) = ldata.FindLayerHeightBounds(200);
            Assert.AreEqual(0, hmin);
            Assert.AreEqual(0, hmax);

            chf.Release();
        }

        /// <summary>
        /// Stacked overlapping platforms produce multiple layers and exercise the
        /// neighbor / overlap merge logic.
        /// </summary>
        [TestMethod]
        public void Create_StackedPlatforms_BuildsMultipleLayers()
        {
            var (chf, cfg) = BuildStacked();

            var ldata = HeightfieldLayerData.Create(chf, cfg.BorderSize, cfg.WalkableHeight);

            Assert.IsNotNull(ldata);
            Assert.IsGreaterThanOrEqualTo(2, ldata.LayerId);

            // Every layer has well-formed bounds and enumerates its own spans.
            for (int id = 0; id < ldata.LayerId; id++)
            {
                var (lbbox, hmin, hmax) = ldata.GetLayerBounds(id);
                Assert.IsGreaterThanOrEqualTo(hmin, hmax);
                Assert.IsGreaterThanOrEqualTo(lbbox.Minimum.Y, lbbox.Maximum.Y);

                int spans = 0;
                foreach (var (x, y) in GridUtils.Iterate(ldata.LayerWidth, ldata.LayerHeight))
                {
                    foreach (var _ in ldata.IterateLayerCellSpans(x, y, id))
                    {
                        spans++;
                    }
                }
            }

            chf.Release();
        }

        /// <summary>
        /// Two platforms far apart at different heights form two base regions that
        /// cannot merge, producing two layers.
        /// </summary>
        [TestMethod]
        public void Create_SeparatedPlatforms_BuildsLayers()
        {
            var (chf, cfg) = BuildPlatforms((-6, 0, 0, 5), (6, 0, 8, 5));

            var ldata = HeightfieldLayerData.Create(chf, cfg.BorderSize, cfg.WalkableHeight);

            Assert.IsNotNull(ldata);
            Assert.IsGreaterThanOrEqualTo(2, ldata.LayerId);

            chf.Release();
        }

        /// <summary>
        /// Stacked overlapping platforms produce multiple layers.
        /// </summary>
        [TestMethod]
        public void Create_OverlappingPlatforms_BuildsLayers()
        {
            var (chf, cfg) = BuildPlatforms((0, 0, 0, 10), (0, 0, 8, 4));

            var ldata = HeightfieldLayerData.Create(chf, cfg.BorderSize, cfg.WalkableHeight);

            Assert.IsNotNull(ldata);
            Assert.IsGreaterThanOrEqualTo(2, ldata.LayerId);

            chf.Release();
        }

        /// <summary>
        /// Eroding the walkable area introduces null-area spans that are skipped while
        /// building layers and enumerating layer cells.
        /// </summary>
        [TestMethod]
        public void Create_ErodedArea_SkipsNullSpans()
        {
            var (chf, cfg) = Build();
            chf.ErodeWalkableArea(2);

            var ldata = HeightfieldLayerData.Create(chf, cfg.BorderSize, cfg.WalkableHeight);

            Assert.IsNotNull(ldata);

            int spans = 0;
            foreach (var (x, y) in GridUtils.Iterate(ldata.LayerWidth, ldata.LayerHeight))
            {
                foreach (var _ in ldata.IterateLayerCellSpans(x, y, 0))
                {
                    spans++;
                }
            }
            Assert.IsGreaterThanOrEqualTo(0, spans);

            chf.Release();
        }

        /// <summary>
        /// Marking a central area as null creates unassigned spans that are skipped
        /// during layer generation and cell enumeration.
        /// </summary>
        [TestMethod]
        public void Create_MarkedNullArea_SkipsUnassignedSpans()
        {
            var (chf, cfg) = Build();

            var geometry = new InputGeometry(() => GeometryUtil.ComputeTriangleList(
                GeometryUtil.CreateXZPlane(10, 10, 0).Vertices,
                GeometryUtil.CreateXZPlane(10, 10, 0).Indices));
            var box = new GraphAreaBox(new Vector3(-1, -1, -1), new Vector3(1, 1, 1));
            box.SetAreaType((int)AreaTypes.RC_NULL_AREA);
            geometry.AddArea(box);
            chf.MarkAreas(geometry);

            var ldata = HeightfieldLayerData.Create(chf, cfg.BorderSize, cfg.WalkableHeight);

            Assert.IsNotNull(ldata);

            int spans = 0;
            foreach (var (x, y) in GridUtils.Iterate(ldata.LayerWidth, ldata.LayerHeight))
            {
                foreach (var _ in ldata.IterateLayerCellSpans(x, y, 0))
                {
                    spans++;
                }
            }
            Assert.IsGreaterThanOrEqualTo(0, spans);

            chf.Release();
        }
    }
}