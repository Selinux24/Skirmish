using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class NavMeshParamsTests
    {
        private static BoundingBox GridBounds() => new(new Vector3(0, 0, 0), new Vector3(10, 5, 10));

        [TestMethod]
        public void GetNavMeshParamsSolo_MapsBoundsAndPolyCount()
        {
            var bounds = new BoundingBox(new Vector3(1, 2, 3), new Vector3(11, 12, 13));

            var p = NavMeshParams.GetNavMeshParamsSolo(bounds, 42);

            Assert.AreEqual(1f, p.Origin.X);
            Assert.AreEqual(2f, p.Origin.Y);
            Assert.AreEqual(3f, p.Origin.Z);
            Assert.AreEqual(10f, p.TileWidth);
            Assert.AreEqual(10f, p.TileHeight);
            Assert.AreEqual(1, p.MaxTiles);
            Assert.AreEqual(42, p.MaxPolys);
        }

        [TestMethod]
        public void GetNavMeshParamsTiled_WithoutTileCache()
        {
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 0.5f;
            settings.TileSize = 4f;

            // 20x20 cells split into 4 cell tiles -> 5x5 = 25 tiles -> 32 tile slots.
            var p = NavMeshParams.GetNavMeshParamsTiled(GridBounds(), settings);

            Assert.AreEqual(0f, p.Origin.X);
            Assert.AreEqual(2f, p.TileWidth, "TileCellSize = TileSize * CellSize.");
            Assert.AreEqual(2f, p.TileHeight);
            Assert.AreEqual(32, p.MaxTiles);
            Assert.AreEqual(1 << 17, p.MaxPolys, "Poly bits are the remainder of 22.");
        }

        [TestMethod]
        public void GetNavMeshParamsTiled_WithTileCache()
        {
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 0.5f;
            settings.TileSize = 4f;
            settings.UseTileCache = true;

            // 25 tiles * EXPECTED_LAYERS_PER_TILE -> 100 slots -> 128 tile slots.
            var p = NavMeshParams.GetNavMeshParamsTiled(GridBounds(), settings);

            Assert.AreEqual(128, p.MaxTiles);
            Assert.AreEqual(1 << 15, p.MaxPolys);
        }

        [TestMethod]
        public void GetNavMeshParamsTiled_ClampsTileBitsToFourteen()
        {
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 0.5f;
            settings.TileSize = 1f;

            // 200x200 cells with 1 cell tiles -> 40000 tiles, clamped to 14 tile bits.
            var bounds = new BoundingBox(new Vector3(0, 0, 0), new Vector3(100, 5, 100));
            var p = NavMeshParams.GetNavMeshParamsTiled(bounds, settings);

            Assert.AreEqual(1 << 14, p.MaxTiles);
            Assert.AreEqual(1 << 8, p.MaxPolys);
        }

        [TestMethod]
        public void ToString_ReportsAllFields()
        {
            var p = new NavMeshParams
            {
                Origin = new Vector3(1, 2, 3),
                TileWidth = 4f,
                TileHeight = 5f,
                MaxTiles = 6,
                MaxPolys = 7,
            };

            string text = p.ToString();

            Assert.Contains("MaxTiles: 6", text);
            Assert.Contains("MaxPolys: 7", text);
            Assert.Contains("TileWidth: 4", text);
        }
    }
}