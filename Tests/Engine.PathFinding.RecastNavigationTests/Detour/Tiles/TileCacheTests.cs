using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class TileCacheTests
    {
        private static GraphAgentType Agent() => new() { Radius = 0.5f, Height = 2.5f };

        private static InputGeometry PlaneInput(float size)
        {
            var plane = GeometryUtil.CreateXZPlane(size, size, 0);
            return new InputGeometry(() => GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices));
        }

        private sealed record Fixture(NavMesh NavMesh, TileCache Cache, TileCacheParams Params, TilesConfig Config, InputGeometry Geometry);

        // Tiled cache over a flat plane; geometry can be withheld to mimic restored caches.
        private static Fixture BuildFixture(bool withGeometry = true)
        {
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 1f;
            settings.TileSize = 8f;

            var bounds = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 1, 10));
            var navmesh = new NavMesh(NavMeshParams.GetNavMeshParamsTiled(bounds, settings));
            var cacheParams = TileCacheParams.GetTileCacheParams(settings, Agent(), bounds);
            var cfg = TilesConfig.GetTilesConfig(settings, Agent(), bounds);

            InputGeometry geometry = null;
            if (withGeometry)
            {
                geometry = PlaneInput(20);
                geometry.Refresh(settings);
            }

            return new Fixture(navmesh, new TileCache(navmesh, geometry, cacheParams), cacheParams, cfg, geometry);
        }

        [TestMethod]
        public void Constructor_NullNavMesh_Throws()
        {
            var bounds = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 1, 10));
            var cacheParams = TileCacheParams.GetTileCacheParams(BuildSettings.CreateDefault(), Agent(), bounds);

            Assert.ThrowsExactly<ArgumentNullException>(() => new TileCache(null, null, cacheParams));
        }

        [TestMethod]
        public void BuildTileAt_AddsCacheAndMeshTile()
        {
            var f = BuildFixture();
            f.Cache.BuildTileAt(1, 1, f.Geometry, Agent(), f.Config);

            Assert.IsNotNull(f.Cache.GetTileAt(1, 1, 0), "The cache holds the rasterized layer.");
            Assert.IsNotNull(f.NavMesh.GetTileAt(1, 1, 0), "The navmesh also holds a mesh tile.");
        }

        [TestMethod]
        public void BuildTileAt_NoGeometry_Throws()
        {
            var f = BuildFixture(withGeometry: false);

            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 1f;
            settings.TileSize = 8f;
            var input = PlaneInput(20);
            input.Refresh(settings);

            Assert.ThrowsExactly<EngineException>(() => f.Cache.BuildTileAt(1, 1, input, Agent(), f.Config));
        }

        [TestMethod]
        public void BuildAllTiles_ReportsProgress()
        {
            var f = BuildFixture();
            var steps = new List<float>();
            f.Cache.BuildAllTiles(f.Geometry, Agent(), f.Config, steps.Add);

            Assert.HasCount(2 * f.Params.TileWidth * f.Params.TileHeight, steps);
            Assert.AreEqual(1f, steps[^1], 0.001f);
        }

        [TestMethod]
        public void Accessors_ReturnParamsTilesAndLookup()
        {
            var f = BuildFixture();

            Assert.AreEqual(f.Params.MaxTiles, f.Cache.GetParams().MaxTiles);
            Assert.AreEqual(f.Params.MaxTiles, f.Cache.GetMaxTileCount());
            Assert.HasCount(f.Params.MaxTiles, f.Cache.GetTiles());
            Assert.IsNotNull(f.Cache.GetTile(0));
            Assert.AreEqual(1, f.Cache.GetTile(0).Salt);
            Assert.IsEmpty(f.Cache.GetTilesAt(1, 1));
            Assert.IsNull(f.Cache.GetTileAt(1, 1, 0));
        }

        [TestMethod]
        public void AddTile_FailIfExists_ThrowsAndDuplicateIsDetached()
        {
            var f = BuildFixture();
            var data = new TileCacheData { Header = new TileCacheLayerHeader { TX = 5, TY = 6 } };

            var tile = f.Cache.AddTile(data, CompressedTileFlagTypes.Free);
            Assert.IsNotNull(tile);
            Assert.IsNotNull(f.Cache.GetTileAt(5, 6, 0));

            Assert.ThrowsExactly<EngineException>(() => f.Cache.AddTile(data, CompressedTileFlagTypes.Free));

            var duplicate = f.Cache.AddTile(data, CompressedTileFlagTypes.Free, false);
            Assert.IsNotNull(duplicate);
            Assert.AreNotSame(tile, duplicate, "The tolerant duplicate is not registered in the cache.");
            Assert.HasCount(1, f.Cache.GetTilesAt(5, 6));
        }

        [TestMethod]
        public void RemoveTileAtAndRemoveTilesAt_ClearLocations()
        {
            var f = BuildFixture();

            f.Cache.AddTile(new TileCacheData { Header = new TileCacheLayerHeader { TX = 2, TY = 3 } }, CompressedTileFlagTypes.Free);
            Assert.AreEqual(Status.DT_SUCCESS, f.Cache.RemoveTileAt(2, 3, 0));
            Assert.IsNull(f.Cache.GetTileAt(2, 3, 0));

            Assert.AreEqual(Status.DT_SUCCESS, f.Cache.RemoveTileAt(9, 9, 0), "Removing an empty location succeeds.");

            f.Cache.BuildTileAt(1, 1, f.Geometry, Agent(), f.Config);
            Assert.AreEqual(Status.DT_SUCCESS, f.Cache.RemoveTilesAt(1, 1));
            Assert.IsNull(f.Cache.GetTileAt(1, 1, 0));
            Assert.IsNull(f.NavMesh.GetTileAt(1, 1, 0));
        }

        [TestMethod]
        public void Obstacles_AddRemoveUpdate()
        {
            var f = BuildFixture();
            f.Cache.BuildTileAt(1, 1, f.Geometry, Agent(), f.Config);

            var obstacle = new ObstacleBox(new Vector3(0, 0, 0), new Vector3(2, 3, 2));
            Assert.AreEqual(Status.DT_SUCCESS, f.Cache.AddObstacle(obstacle, out int r));
            Assert.AreNotEqual(0, r);
            Assert.IsTrue(f.Cache.Updating());

            Assert.AreEqual(Status.DT_SUCCESS, f.Cache.Update(Agent(), out bool cacheUpdated));
            Assert.IsTrue(cacheUpdated, "The queued requests were processed.");
            Assert.IsFalse(f.Cache.Updating());

            Assert.AreEqual(Status.DT_SUCCESS, f.Cache.RemoveObstacle(r));
            Assert.AreEqual(Status.DT_SUCCESS, f.Cache.Update(Agent(), out _));

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_BUFFER_TOO_SMALL, f.Cache.RemoveObstacle(0));
        }

        [TestMethod]
        public void Update_SkipsInvalidObstacleRequests()
        {
            var f = BuildFixture();

            // The first add takes slot 127, whose salt is 1.
            Assert.AreEqual(Status.DT_SUCCESS, f.Cache.AddObstacle(new ObstacleBox(new Vector3(0, 0, 0), new Vector3(1, 1, 1)), out int r));
            Assert.AreNotEqual(0, r);

            // Out-of-range index and mismatched salt are skipped while processing.
            Assert.AreEqual(Status.DT_SUCCESS, f.Cache.RemoveObstacle((1 << 16) | 200));
            Assert.AreEqual(Status.DT_SUCCESS, f.Cache.RemoveObstacle((2 << 16) | 127));

            Assert.AreEqual(Status.DT_SUCCESS, f.Cache.Update(Agent(), out _));
        }

        [TestMethod]
        public void Update_WithoutRequests_Succeeds()
        {
            var f = BuildFixture();

            Assert.IsFalse(f.Cache.Updating());
            Assert.AreEqual(Status.DT_SUCCESS, f.Cache.Update(Agent(), out bool cacheUpdated));
            Assert.IsFalse(cacheUpdated);
        }
    }
}