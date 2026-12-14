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
    /// Unit tests for HeightfieldLayer.
    /// </summary>
    [TestClass]
    public sealed class HeightfieldLayerTests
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
        /// CopyFromLayerData copies dimensions and builds a tile cache entry.
        /// </summary>
        [TestMethod]
        public void CopyFromLayerData_PopulatesFieldsAndCreatesTile()
        {
            var (chf, cfg) = Build();
            var ldata = HeightfieldLayerData.Create(chf, cfg.BorderSize, cfg.WalkableHeight);

            Assert.IsNotNull(ldata);

            var layer = new HeightfieldLayer();
            layer.CopyFromLayerData(ldata, 0);

            Assert.AreEqual(ldata.LayerWidth, layer.Width);
            Assert.AreEqual(ldata.LayerHeight, layer.Height);
            Assert.AreEqual(ldata.CellSize, layer.CellSize);
            Assert.AreEqual(ldata.CellHeight, layer.CellHeight);

            var tile = layer.Create(3, 4, 0);

            Assert.AreEqual(3, tile.Header.TX);
            Assert.AreEqual(4, tile.Header.TY);
            Assert.AreEqual(0, tile.Header.TLayer);
            Assert.AreEqual(layer.Width, tile.Header.Width);
            Assert.AreEqual(layer.Height, tile.Header.Height);

            Assert.HasCount(ldata.LayerWidth * ldata.LayerHeight, tile.Data.Heights);
            Assert.HasCount(ldata.LayerWidth * ldata.LayerHeight, tile.Data.Areas);
            Assert.HasCount(ldata.LayerWidth * ldata.LayerHeight, tile.Data.Connections);

            chf.Release();
        }

        /// <summary>
        /// Create produces a valid header and non-empty data for a populated layer.
        /// </summary>
        [TestMethod]
        public void Create_BuildsHeaderAndData()
        {
            var (chf, cfg) = Build();
            var ldata = HeightfieldLayerData.Create(chf, cfg.BorderSize, cfg.WalkableHeight);

            Assert.IsNotNull(ldata);

            var layer = new HeightfieldLayer();
            layer.CopyFromLayerData(ldata, 0);

            var tile = layer.Create(1, 2, 0);

            Assert.AreEqual(1, tile.Header.TX);
            Assert.AreEqual(2, tile.Header.TY);
            Assert.IsNotNull(tile.Data.Heights);
        }
    }
}