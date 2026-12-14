using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class TileCacheDataTests
    {
        private static GraphAgentType Agent() => new() { Radius = 0.5f, Height = 2.5f };

        private static InputGeometry PlaneInput(float size)
        {
            var plane = GeometryUtil.CreateXZPlane(size, size, 0);
            return new InputGeometry(() => GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices));
        }

        [TestMethod]
        public void RasterizeTileLayers_OverlappingTile_ReturnsLayers()
        {
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 1f;
            settings.TileSize = 8f;

            var bounds = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 1, 10));
            var input = PlaneInput(20);
            input.Refresh(settings);

            var cfg = TilesConfig.GetTilesConfig(settings, Agent(), bounds);
            var tiles = TileCacheData.RasterizeTileLayers(0, 0, input, cfg);

            Assert.IsGreaterThan(0, tiles.Length, "The plane overlaps tile (0,0).");
            foreach (var tile in tiles)
            {
                Assert.IsTrue(tile.Header.IsValid());
                Assert.AreEqual(0, tile.Header.TX);
                Assert.AreEqual(0, tile.Header.TY);
            }
        }

        [TestMethod]
        public void RasterizeTileLayers_NoOverlap_ReturnsEmpty()
        {
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 1f;
            settings.TileSize = 8f;

            var bounds = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 1, 10));
            var input = PlaneInput(20);
            input.Refresh(settings);

            var cfg = TilesConfig.GetTilesConfig(settings, Agent(), bounds);
            var tiles = TileCacheData.RasterizeTileLayers(10, 10, input, cfg);

            Assert.IsEmpty(tiles, "Tile (10,10) is far from the plane.");
        }

        [TestMethod]
        public void ToString_ReportsHeaderAndData()
        {
            var data = new TileCacheData
            {
                Header = new TileCacheLayerHeader { TX = 1, TY = 2 },
                Data = new TileCacheLayerData
                {
                    Heights = [0, 1],
                    Areas = [AreaTypes.RC_WALKABLE_AREA, AreaTypes.RC_NULL_AREA],
                    Connections = [0, 0],
                },
            };

            var text = data.ToString();
            Assert.IsFalse(string.IsNullOrEmpty(text));
            Assert.Contains("Heights", text);
        }

        [TestMethod]
        public void ToString_EmptyData_ReportsEmpty()
        {
            var data = new TileCacheData { Header = default, Data = TileCacheLayerData.Empty };

            Assert.Contains("Empty", data.ToString());
        }
    }
}