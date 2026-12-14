using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class TileCacheParamsTests
    {
        [TestMethod]
        public void GetTileCacheParams_DerivesValues()
        {
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 1f;
            settings.TileSize = 8f;
            var bounds = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 1, 10));
            var agent = new GraphAgentType { Radius = 0.5f, Height = 2.5f };

            var p = TileCacheParams.GetTileCacheParams(settings, agent, bounds);

            Assert.AreEqual(8, p.Width);
            Assert.AreEqual(8, p.Height);
            Assert.AreEqual(128, p.MaxObstacles);
            Assert.AreEqual(-10f, p.Origin.X);
            Assert.AreEqual(-10f, p.Origin.Z);
            Assert.AreEqual(2.5f, p.WalkableHeight);
            Assert.AreEqual(0.5f, p.WalkableRadius);
            Assert.AreEqual(agent.MaxClimb, p.WalkableClimb);
            Assert.AreEqual(p.TileWidth * p.TileHeight * TileCacheParams.EXPECTED_LAYERS_PER_TILE, p.MaxTiles);
        }

        [TestMethod]
        public void IterateTilesInBounds_EnumeratesGrid()
        {
            var p = new TileCacheParams
            {
                Origin = new Vector3(0, 0, 0),
                Width = 4,
                Height = 4,
                CellSize = 1f,
            };

            var tiles = p.IterateTilesInBounds(new BoundingBox(new Vector3(0, 0, 0), new Vector3(8, 1, 8))).ToList();

            Assert.HasCount(9, tiles);
            Assert.AreEqual((0, 0), tiles[0]);
            Assert.AreEqual((2, 2), tiles[^1]);
        }

        [TestMethod]
        public void ToString_IncludesKeyFields()
        {
            var p = new TileCacheParams { Width = 8, MaxObstacles = 128 };
            string s = p.ToString();

            Assert.Contains("Origin:", s);
            Assert.Contains("MaxObstacles: 128", s);
        }

        [TestMethod]
        public void Properties_RoundTrip()
        {
            var p = new TileCacheParams
            {
                CellSize = 0.5f,
                CellHeight = 0.25f,
                Width = 8,
                Height = 8,
                WalkableHeight = 2f,
                WalkableRadius = 0.6f,
                WalkableClimb = 0.9f,
                MaxSimplificationError = 1.5f,
                MaxTiles = 32,
                TileWidth = 4,
                TileHeight = 4,
                MaxObstacles = 64,
                EnableDebugInfo = true,
            };

            Assert.AreEqual(0.5f, p.CellSize);
            Assert.AreEqual(0.25f, p.CellHeight);
            Assert.AreEqual(8, p.Width);
            Assert.AreEqual(32, p.MaxTiles);
            Assert.AreEqual(64, p.MaxObstacles);
            Assert.IsTrue(p.EnableDebugInfo);
        }
    }
}