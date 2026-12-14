using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class NavMeshFileTests
    {
        private static Triangle[] Plane()
        {
            var plane = GeometryUtil.CreateXZPlane(20, 20, 0);
            return GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);
        }

        private static InputGeometry PlaneInput()
        {
            return new InputGeometry(() => Plane());
        }

        private static NavMesh SoloMesh()
        {
            var settings = BuildSettings.CreateDefault();
            settings.BuildMode = BuildModes.Solo;

            var input = PlaneInput();
            input.Refresh(settings);

            return NavMesh.Build(settings, input, new GraphAgentType { Radius = 0.5f, Height = 2.5f });
        }

        private static MeshData QuadTile(int x, int y)
        {
            var poly = new IndexedPolygon(6, true);
            poly.SetVertex(0, 0);
            poly.SetVertex(1, 1);
            poly.SetVertex(2, 2);
            poly.SetVertex(3, 3);

            return MeshData.CreateNavMeshData(new NavMeshCreateParams
            {
                Verts =
                [
                    new Vector3I(x, 0, y),
                    new Vector3I(x + 1, 0, y),
                    new Vector3I(x + 1, 0, y + 1),
                    new Vector3I(x, 0, y + 1),
                ],
                VertCount = 4,
                Polys = [poly],
                PolyFlags = [0],
                PolyAreas = [0],
                PolyCount = 1,
                NVP = 6,
                Bounds = new BoundingBox(new Vector3(x, 0, y), new Vector3(x + 1, 1, y + 1)),
                CellSize = 1f,
                CellHeight = 1f,
                WalkableClimb = 0.5f,
                TileX = x,
                TileY = y,
            });
        }

        [TestMethod]
        public void FromNavmesh_StoresTilesOfTheBuiltMesh()
        {
            var navmesh = SoloMesh();

            var file = NavMeshFile.FromNavmesh(navmesh);

            Assert.HasCount(1, file.NavMeshData);
            Assert.AreEqual(navmesh.GetParams().MaxTiles, file.NavMeshParams.MaxTiles);
            Assert.IsFalse(file.HasTileCache, "A solo build has no tile cache.");
            Assert.IsEmpty(file.TileCacheData);
        }

        [TestMethod]
        public void FromNavmesh_StoresTileCacheTilesWhenCacheExists()
        {
            var settings = BuildSettings.CreateDefault();
            settings.UseTileCache = true;
            settings.BuildAllTiles = false;

            var input = PlaneInput();
            input.Refresh(settings);

            var navmesh = NavMesh.Build(settings, input, new GraphAgentType { Radius = 0.5f, Height = 2.5f });

            Assert.IsNotNull(navmesh.TileCache);
            navmesh.TileCache.AddTile(new TileCacheData
            {
                Header = new TileCacheLayerHeader { TX = 1, TY = 2, TLayer = 0 },
            }, CompressedTileFlagTypes.Free);

            var file = NavMeshFile.FromNavmesh(navmesh);

            Assert.IsTrue(file.HasTileCache);
            Assert.Contains(t => t.Header.TX == 1 && t.Header.TY == 2 && t.Header.TLayer == 0, file.TileCacheData);
            Assert.AreEqual(navmesh.TileCache.GetParams().MaxTiles, file.TileCacheParams.MaxTiles);
        }

        [TestMethod]
        public void FromNavmeshFile_RebuildsMeshFromStoredTiles()
        {
            var file = NavMeshFile.FromNavmesh(SoloMesh());

            var navmesh = NavMeshFile.FromNavmeshFile(file);

            Assert.IsTrue(navmesh.HasTilesAt(0, 0));
            Assert.IsNull(navmesh.TileCache);
            Assert.AreEqual(file.NavMeshParams.MaxTiles, navmesh.GetParams().MaxTiles);
        }

        [TestMethod]
        public void FromNavmeshFile_SkipsInvalidAndNullTiles()
        {
            var good = QuadTile(0, 0);

            var bad = QuadTile(1, 1);
            var badHeader = bad.Header;
            badHeader.Magic = 0;
            bad.Header = badHeader;

            var file = new NavMeshFile
            {
                NavMeshParams = NavMeshParams.GetNavMeshParamsSolo(new BoundingBox(new Vector3(0, 0, 0), new Vector3(4, 4, 4)), 64),
                NavMeshData = [good, bad, null],
            };

            var navmesh = NavMeshFile.FromNavmeshFile(file);

            Assert.IsTrue(navmesh.HasTilesAt(0, 0), "Valid tile is loaded.");
            Assert.IsFalse(navmesh.HasTilesAt(1, 1), "Tile with a bad magic number is skipped.");
            Assert.IsNull(navmesh.TileCache);
        }

        [TestMethod]
        public void FromNavmeshFile_RestoresTheTileCache()
        {
            var settings = BuildSettings.CreateDefault();
            settings.UseTileCache = true;
            settings.BuildAllTiles = false;

            var input = PlaneInput();
            input.Refresh(settings);

            var navmesh = NavMesh.Build(settings, input, new GraphAgentType { Radius = 0.5f, Height = 2.5f });
            navmesh.TileCache.AddTile(new TileCacheData
            {
                Header = new TileCacheLayerHeader { TX = 0, TY = 0, TLayer = 0 },
            }, CompressedTileFlagTypes.Free);

            var file = NavMeshFile.FromNavmesh(navmesh);

            var restored = NavMeshFile.FromNavmeshFile(file);

            Assert.IsNotNull(restored.TileCache);
            Assert.IsNotNull(restored.TileCache.GetTileAt(0, 0, 0));
            Assert.AreEqual(file.TileCacheParams.MaxTiles, restored.TileCache.GetParams().MaxTiles);
        }

        [TestMethod]
        public void FromNavmeshFile_RestoredCacheCannotBuildTilesWithoutGeometry()
        {
            var settings = BuildSettings.CreateDefault();
            settings.UseTileCache = true;
            settings.BuildAllTiles = false;

            var bounds = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 1, 10));
            var agent = new GraphAgentType { Radius = 0.5f, Height = 2.5f };

            var input = PlaneInput();
            input.Refresh(settings);

            var navmesh = NavMesh.Build(settings, input, agent);
            navmesh.TileCache.AddTile(new TileCacheData
            {
                Header = new TileCacheLayerHeader { TX = 0, TY = 0, TLayer = 0 },
            }, CompressedTileFlagTypes.Free);

            var restored = NavMeshFile.FromNavmeshFile(NavMeshFile.FromNavmesh(navmesh));

            // A restored cache holds compressed layers but no geometry to rasterize from.
            var cfg = TilesConfig.GetTilesConfig(settings, agent, bounds);
            Assert.ThrowsExactly<EngineException>(
                () => restored.TileCache.BuildTileAt(0, 0, input, agent, cfg));
        }


    }
}