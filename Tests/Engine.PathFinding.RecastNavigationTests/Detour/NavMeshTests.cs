using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class NavMeshTests
    {
        private static GraphAgentType Agent() => new() { Radius = 0.5f, Height = 2.5f };

        private static InputGeometry PlaneInput(float size)
        {
            var plane = GeometryUtil.CreateXZPlane(size, size, 0);
            return new InputGeometry(() => GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices));
        }

        private static NavMesh SoloMesh()
        {
            var settings = BuildSettings.CreateDefault();
            settings.BuildMode = BuildModes.Solo;

            var input = PlaneInput(20);
            input.Refresh(settings);

            return NavMesh.Build(settings, input, Agent());
        }

        private static NavMesh TiledMesh()
        {
            var settings = BuildSettings.CreateDefault();

            var input = PlaneInput(20);
            input.Refresh(settings);

            return NavMesh.Build(settings, input, Agent());
        }

        // Small parameters so the tile, poly and salt bit widths are known.
        private static NavMesh MeshWithOneTile(int tileX = 0, int tileY = 0)
        {
            var navmesh = new NavMesh(new NavMeshParams
            {
                TileWidth = 4f,
                TileHeight = 4f,
                MaxTiles = 16,
                MaxPolys = 1 << 8,
            });

            Assert.IsTrue(navmesh.AddTile(QuadTile(tileX, tileY)));
            return navmesh;
        }

        private static List<(int x, int y)> ExistingTiles(NavMesh navmesh)
        {
            var tiles = new List<(int x, int y)>();
            for (int x = 0; x < navmesh.MaxTiles; ++x)
            {
                for (int y = 0; y < navmesh.MaxTiles; ++y)
                {
                    if (navmesh.HasTilesAt(x, y))
                    {
                        tiles.Add((x, y));
                    }
                }
            }
            return tiles;
        }

        #region Constructor

        [TestMethod]
        public void Constructor_ThrowsWhenSaltBitsAreTooSmall()
        {
            var p = new NavMeshParams { MaxTiles = 1 << 12, MaxPolys = 1 << 11, TileWidth = 1f, TileHeight = 1f };

            Assert.ThrowsExactly<EngineException>(() => new NavMesh(p));
        }

        [TestMethod]
        public void Constructor_AllocatesTileSlotsWithInitialSalt()
        {
            var p = NavMeshParams.GetNavMeshParamsSolo(new BoundingBox(Vector3.Zero, new Vector3(4, 4, 4)), 64);

            var navmesh = new NavMesh(p);

            Assert.AreEqual(1, navmesh.MaxTiles);
            Assert.HasCount(1, navmesh.Tiles);
            Assert.AreEqual(1, navmesh.Tiles[0].Salt);
            Assert.AreEqual(0, navmesh.Tiles[0].Index);
            Assert.IsNull(navmesh.TileCache);
        }

        [TestMethod]
        public void Constructor_SetsTileWidthAndHeightFromParams()
        {
            var p = new NavMeshParams
            {
                Origin = new Vector3(3, 4, 5),
                TileWidth = 7f,
                TileHeight = 8f,
                MaxTiles = 16,
                MaxPolys = 1 << 16,
            };

            var navmesh = new NavMesh(p);

            Assert.AreEqual(p.MaxTiles, navmesh.MaxTiles);
            Assert.AreEqual(p.Origin.X, navmesh.GetParams().Origin.X);
            Assert.AreEqual(p.Origin.Z, navmesh.GetParams().Origin.Z);

            navmesh.CalcTileLoc(new Vector3(3, 0, 5), out int x, out int y);
            Assert.AreEqual(0, x);
            Assert.AreEqual(0, y);

            navmesh.CalcTileLoc(new Vector3(11, 0, 14), out x, out y);
            Assert.AreEqual(1, x, "7 units of tile width.");
            Assert.AreEqual(1, y, "8 units of tile height.");
        }

        #endregion

        #region Build

        [TestMethod]
        public void Build_ThrowsForUnknownBuildMode()
        {
            var settings = BuildSettings.CreateDefault();
            settings.BuildMode = (BuildModes)99;

            var input = PlaneInput(4);
            input.Refresh(settings);

            Assert.ThrowsExactly<EngineException>(() => NavMesh.Build(settings, input, Agent()));
        }

        [TestMethod]
        public void Build_SoloCreatesASingleTile()
        {
            var navmesh = SoloMesh();

            Assert.AreEqual(1, navmesh.MaxTiles);
            Assert.IsTrue(navmesh.HasTilesAt(0, 0));
            Assert.IsNotNull(navmesh.GetTileAt(0, 0, 0));
        }

        [TestMethod]
        public void Build_TiledCreatesTilesAcrossThePlane()
        {
            var navmesh = TiledMesh();

            navmesh.CalcTileLoc(Vector3.Zero, out int cx, out int cy);
            Assert.IsTrue(navmesh.HasTilesAt(cx, cy), "The tile covering the origin exists.");
            Assert.IsNotEmpty(navmesh.GetTilesAt(cx, cy, 1));
        }

        [TestMethod]
        public void Build_ReportsProgress()
        {
            var settings = BuildSettings.CreateDefault();
            settings.BuildMode = BuildModes.Solo;

            var input = PlaneInput(4);
            input.Refresh(settings);

            var steps = new List<float>();
            NavMesh.Build(settings, input, Agent(), steps.Add);

            Assert.HasCount(13, steps, "The solo build reports 13 passes.");
            Assert.AreEqual(1f, steps[^1]);
        }

        [TestMethod]
        public void BuildTileAt_AddsTileWhenThereIsNoCache()
        {
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 1f;
            settings.TileSize = 8f;

            var bounds = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 1, 10));
            var navmesh = new NavMesh(NavMeshParams.GetNavMeshParamsTiled(bounds, settings));

            var input = PlaneInput(20);
            input.Refresh(settings);

            Assert.IsFalse(navmesh.HasTilesAt(1, 1));
            navmesh.BuildTileAt(1, 1, settings, input, Agent());
            Assert.IsTrue(navmesh.HasTilesAt(1, 1));
        }

        [TestMethod]
        public void BuildTileAt_DelegatesToTileCacheWhenCacheExists()
        {
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 1f;
            settings.TileSize = 8f;

            var bounds = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 1, 10));
            var navmesh = new NavMesh(NavMeshParams.GetNavMeshParamsTiled(bounds, settings));

            var input = PlaneInput(20);
            input.Refresh(settings);
            navmesh.CreateTileCache(input, TileCacheParams.GetTileCacheParams(settings, Agent(), bounds));

            navmesh.BuildTileAt(1, 1, settings, input, Agent());

            Assert.IsNotNull(navmesh.TileCache.GetTileAt(1, 1, 0), "The cache holds the rasterized layers.");
            Assert.IsNotNull(navmesh.GetTileAt(1, 1, 0), "The cache also publishes a mesh tile for the location.");
        }

        [TestMethod]
        public void CreateTileCache_StoresCacheParameters()
        {
            var settings = BuildSettings.CreateDefault();
            var bounds = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 1, 10));
            var navmesh = new NavMesh(NavMeshParams.GetNavMeshParamsTiled(bounds, settings));

            var input = PlaneInput(20);
            input.Refresh(settings);
            var cacheParams = TileCacheParams.GetTileCacheParams(settings, Agent(), bounds);

            navmesh.CreateTileCache(input, cacheParams);

            Assert.IsNotNull(navmesh.TileCache);
            Assert.AreEqual(cacheParams.MaxTiles, navmesh.TileCache.GetParams().MaxTiles);
        }

        [TestMethod]
        public void CreateTileCache_AcceptsNullGeometryAndValidatesParameters()
        {
            var settings = BuildSettings.CreateDefault();
            var bounds = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 1, 10));
            var navmesh = new NavMesh(NavMeshParams.GetNavMeshParamsTiled(bounds, settings));
            var cacheParams = TileCacheParams.GetTileCacheParams(settings, Agent(), bounds);

            // Caches restored from a file carry no geometry; only building tiles needs it.
            navmesh.CreateTileCache(null, cacheParams);
            Assert.IsNotNull(navmesh.TileCache);

            Assert.ThrowsExactly<EngineException>(() => navmesh.CreateTileCache(null, default));
        }

        #endregion

        #region Tile lookup

        [TestMethod]
        public void GetTileAtPosition_UsesBoundsAndTileCellSize()
        {
            var bounds = new BoundingBox(new Vector3(2, 0, 4), new Vector3(20, 1, 20));

            NavMesh.GetTileAtPosition(new Vector3(12, 0, 14), 5f, bounds, out int x, out int y);

            Assert.AreEqual(2, x);
            Assert.AreEqual(2, y);
        }

        [TestMethod]
        public void HasTilesAt_ReturnsFalseForEmptyLocation()
        {
            var navmesh = SoloMesh();

            Assert.IsFalse(navmesh.HasTilesAt(3, 3));
            Assert.IsNull(navmesh.GetTileAt(3, 3, 0));
            Assert.IsEmpty(navmesh.GetTilesAt(3, 3, 5));
        }

        [TestMethod]
        public void GetTileAt_ReturnsNullForUnknownLayer()
        {
            var navmesh = SoloMesh();

            Assert.IsNull(navmesh.GetTileAt(0, 0, 1));
        }

        [TestMethod]
        public void GetTilesAt_LimitsTheResultCount()
        {
            var navmesh = TiledMesh();

            navmesh.CalcTileLoc(Vector3.Zero, out int cx, out int cy);
            Assert.HasCount(1, navmesh.GetTilesAt(cx, cy, 1));
        }

        [TestMethod]
        public void GetTileRef_EncodesTileSaltAndIndex()
        {
            var navmesh = SoloMesh();
            var tile = navmesh.GetTileAt(0, 0, 0);

            int r = navmesh.GetTileRef(tile);

            Assert.AreEqual(0, navmesh.GetTileRef(null), "A missing tile has no reference.");
            Assert.AreEqual(tile.Salt, navmesh.DecodePolyIdSalt(r));
            Assert.AreEqual(tile.Index, navmesh.DecodePolyIdTile(r));
            Assert.AreEqual(tile, navmesh.GetTileByRef(r));
        }

        [TestMethod]
        public void GetTileByRef_HandlesInvalidReferences()
        {
            var navmesh = SoloMesh();

            Assert.IsNull(navmesh.GetTileByRef(0));
            Assert.IsNull(navmesh.GetTileByRef(-1), "Decoded tile index is out of range.");

            int stale = navmesh.EncodePolyId(9, 0, 0);
            Assert.IsNull(navmesh.GetTileByRef(stale), "The tile salt does not match.");
        }

        [TestMethod]
        public void EncodeAndDecodePolyId_RoundTrips()
        {
            var navmesh = MeshWithOneTile();

            int r = navmesh.EncodePolyId(5, 3, 7);

            Assert.AreEqual(5, navmesh.DecodePolyIdSalt(r));
            Assert.AreEqual(3, navmesh.DecodePolyIdTile(r));
            Assert.AreEqual(7, navmesh.DecodePolyIdPoly(r));

            navmesh.DecodePolyId(r, out int salt, out int it, out int ip);
            Assert.AreEqual(5, salt);
            Assert.AreEqual(3, it);
            Assert.AreEqual(7, ip);
        }

        [TestMethod]
        public void IsValidPolyRef_ChecksSaltTileAndPolygonCount()
        {
            var navmesh = MeshWithOneTile();
            var tile = navmesh.GetTileAt(0, 0, 0);
            int salt = tile.Salt;

            Assert.IsFalse(navmesh.IsValidPolyRef(0));
            Assert.IsTrue(navmesh.IsValidPolyRef(navmesh.EncodePolyId(salt, tile.Index, 0)));
            Assert.IsFalse(navmesh.IsValidPolyRef(navmesh.EncodePolyId(salt + 1, tile.Index, 0)), "Bad salt.");
            Assert.IsFalse(navmesh.IsValidPolyRef(navmesh.EncodePolyId(salt, tile.Index, tile.Header.PolyCount)), "Polygon index out of range.");

            Assert.IsTrue(navmesh.IsValidPolyRef(navmesh.EncodePolyId(salt, tile.Index, 0), out int it, out int ip));
            Assert.AreEqual(tile.Index, it);
            Assert.AreEqual(0, ip);
        }

        [TestMethod]
        public void GetTileAndPolyByRef_ReturnsNullForInvalidReference()
        {
            var navmesh = SoloMesh();

            var res = navmesh.GetTileAndPolyByRef(0);

            Assert.AreEqual(0, res.Ref);
            Assert.IsNull(res.Tile);
            Assert.IsNull(res.Poly);
            Assert.IsNull(res.Node);
        }

        [TestMethod]
        public void GetTileAndPolyByRefUnsafe_DecodesWithoutChecks()
        {
            var navmesh = SoloMesh();
            var tile = navmesh.GetTileAt(0, 0, 0);

            var res = navmesh.GetTileAndPolyByRefUnsafe(navmesh.EncodePolyId(tile.Salt, tile.Index, 0));

            Assert.AreEqual(tile, res.Tile);
            Assert.AreEqual(tile.Polys[0], res.Poly);
        }

        [TestMethod]
        public void GetTileAndPolyByNode_AttachesTheNode()
        {
            var navmesh = SoloMesh();
            var tile = navmesh.GetTileAt(0, 0, 0);
            var node = new Node { Ref = navmesh.EncodePolyId(tile.Salt, tile.Index, 0) };

            var res = navmesh.GetTileAndPolyByNode(node);

            Assert.AreEqual(node, res.Node);
            Assert.AreEqual(tile, res.Tile);

            var direct = navmesh.GetTileAndPolyByNodeUnsafe(node);
            Assert.AreEqual(node, direct.Node);
            Assert.AreEqual(tile.Polys[0], direct.Poly);
        }

        #endregion

        #region Polygon attributes

        [TestMethod]
        public void SetAndGetPolyFlags_RoundTrip()
        {
            var navmesh = SoloMesh();
            var tile = navmesh.GetTileAt(0, 0, 0);
            int r = navmesh.EncodePolyId(tile.Salt, tile.Index, 0);

            Assert.IsTrue(navmesh.SetPolyFlags(r, 7));
            Assert.IsTrue(navmesh.GetPolyFlags(r, out int flags));
            Assert.AreEqual(7, flags);

            Assert.IsFalse(navmesh.SetPolyFlags(0, 7));
            Assert.IsFalse(navmesh.GetPolyFlags(0, out int none));
            Assert.AreEqual(0, none);
        }

        [TestMethod]
        public void SetAndGetPolyArea_RoundTrip()
        {
            var navmesh = SoloMesh();
            var tile = navmesh.GetTileAt(0, 0, 0);
            int r = navmesh.EncodePolyId(tile.Salt, tile.Index, 0);

            Assert.IsTrue(navmesh.SetPolyArea(r, 12));
            Assert.IsTrue(navmesh.GetPolyArea(r, out int area));
            Assert.AreEqual(12, area);

            Assert.IsFalse(navmesh.SetPolyArea(-1, 12));
            Assert.IsFalse(navmesh.GetPolyArea(-1, out int none));
            Assert.AreEqual(0, none);
        }

        [TestMethod]
        public void OffMeshAccessors_ReturnNothingForPlainMesh()
        {
            var navmesh = SoloMesh();
            var tile = navmesh.GetTileAt(0, 0, 0);
            int r = navmesh.EncodePolyId(tile.Salt, tile.Index, 0);

            Assert.IsNull(navmesh.GetOffMeshConnectionByRef(r), "No off-mesh connections in a plain build.");
            Assert.IsNull(navmesh.GetOffMeshConnectionByRef(0));

            Assert.IsFalse(navmesh.GetOffMeshConnectionPolyEndPoints(0, r, out Vector3 start, out Vector3 end));
            Assert.IsTrue(start.IsZero);
            Assert.IsTrue(end.IsZero);
            Assert.IsFalse(navmesh.GetOffMeshConnectionPolyEndPoints(0, 0, out _, out _));
        }

        #endregion

        #region Queries

        [TestMethod]
        public void ClosestPointOnPoly_ReportsInvalidInput()
        {
            var navmesh = SoloMesh();
            Assert.IsTrue(navmesh.ClosestPointOnPoly(0, Vector3.Zero, out _, out _).HasFlag(Status.DT_FAILURE));
            Assert.IsTrue(navmesh.ClosestPointOnPoly(0, new Vector3(float.PositiveInfinity, 0, 0), out _, out _).HasFlag(Status.DT_INVALID_PARAM));
        }

        [TestMethod]
        public void ClosestPointOnPoly_InsidePolygonIsOverTheSurface()
        {
            var navmesh = SoloMesh();
            var tile = navmesh.GetTileAt(0, 0, 0);
            int r = navmesh.EncodePolyId(tile.Salt, tile.Index, 0);

            var centroid = Centroid(navmesh.GetTileAndPolyByRefUnsafe(r).GetPolyVertices());

            var status = navmesh.ClosestPointOnPoly(r, centroid, out Vector3 closest, out bool over);

            Assert.IsTrue(status.HasFlag(Status.DT_SUCCESS));
            Assert.IsTrue(over);
            Assert.AreEqual(centroid.Y, closest.Y, "The detail mesh height is used for the closest point.");
        }

        [TestMethod]
        public void ClosestPointOnPolyBoundary_ReportsInvalidInput()
        {
            var navmesh = SoloMesh();
            Assert.IsTrue(navmesh.ClosestPointOnPolyBoundary(0, Vector3.Zero, out _).HasFlag(Status.DT_FAILURE));
            Assert.IsTrue(navmesh.ClosestPointOnPolyBoundary(0, new Vector3(float.PositiveInfinity, 0, 0), out _).HasFlag(Status.DT_INVALID_PARAM));
        }

        [TestMethod]
        public void ClosestPointOnPolyBoundary_KeepsInsidePoints()
        {
            var navmesh = SoloMesh();
            var tile = navmesh.GetTileAt(0, 0, 0);
            int r = navmesh.EncodePolyId(tile.Salt, tile.Index, 0);

            var centroid = Centroid(navmesh.GetTileAndPolyByRefUnsafe(r).GetPolyVertices());

            var status = navmesh.ClosestPointOnPolyBoundary(r, centroid, out Vector3 closest);

            Assert.IsTrue(status.HasFlag(Status.DT_SUCCESS));
            Assert.IsTrue(centroid == closest, "An inside point is returned unchanged.");
        }

        [TestMethod]
        public void GetPolyHeight_ReportsInvalidInput()
        {
            var navmesh = SoloMesh();
            Assert.IsTrue(navmesh.GetPolyHeight(0, Vector3.Zero, out _).HasFlag(Status.DT_FAILURE));
            Assert.IsTrue(navmesh.GetPolyHeight(0, new Vector3(float.PositiveInfinity, float.PositiveInfinity, 0), out float h).HasFlag(Status.DT_INVALID_PARAM));
            Assert.AreEqual(0f, h);
        }

        [TestMethod]
        public void GetPolyHeight_InsidePolygonSucceeds()
        {
            var navmesh = SoloMesh();
            var tile = navmesh.GetTileAt(0, 0, 0);
            int r = navmesh.EncodePolyId(tile.Salt, tile.Index, 0);

            var centroid = Centroid(navmesh.GetTileAndPolyByRefUnsafe(r).GetPolyVertices());

            var status = navmesh.GetPolyHeight(r, centroid, out float height);

            Assert.IsTrue(status.HasFlag(Status.DT_SUCCESS));
            Assert.IsFalse(float.IsNaN(height));
        }

        [TestMethod]
        public void PickTile_ReturnsAValidTile()
        {
            var navmesh = SoloMesh();

            var tile = navmesh.PickTile();

            Assert.IsNotNull(tile);
            Assert.IsTrue(tile.Header.IsValid());
        }

        #endregion

        #region Raycast

        [TestMethod]
        public void IsValid_RaycastRequestChecksFilterAndReferences()
        {
            var navmesh = SoloMesh();
            var tile = navmesh.GetTileAt(0, 0, 0);
            int startRef = navmesh.EncodePolyId(tile.Salt, tile.Index, 0);

            var request = new RaycastRequest
            {
                StartPos = Vector3.Zero,
                EndPos = new Vector3(1, 0, 1),
                StartRef = startRef,
                Filter = new BasicQueryFilter(),
                MaxPath = 8,
            };

            Assert.IsTrue(navmesh.IsValid(request));

            request.Filter = null;
            Assert.IsFalse(navmesh.IsValid(request));

            request.Filter = new BasicQueryFilter();
            request.StartPos = new Vector3(float.PositiveInfinity, 0, 0);
            Assert.IsFalse(navmesh.IsValid(request));

            request.StartPos = Vector3.Zero;
            request.EndPos = new Vector3(0, float.PositiveInfinity, 0);
            Assert.IsFalse(navmesh.IsValid(request));

            request.EndPos = new Vector3(1, 0, 1);
            request.StartRef = 0;
            Assert.IsFalse(navmesh.IsValid(request));

            request.StartRef = startRef;
            request.PrevReference = 0;
            Assert.IsFalse(navmesh.IsValid(request), "A previous reference must be a valid polygon.");

            request.PrevReference = startRef;
            Assert.IsTrue(navmesh.IsValid(request));
        }

        [TestMethod]
        public void GetTiles_ReturnsCurrentAndPreviousTileRefs()
        {
            var navmesh = SoloMesh();
            var tile = navmesh.GetTileAt(0, 0, 0);
            int startRef = navmesh.EncodePolyId(tile.Salt, tile.Index, 0);

            var (cur, prev, next) = navmesh.GetTiles(new RaycastRequest { StartRef = startRef });

            Assert.AreEqual(startRef, cur.Ref);
            Assert.AreEqual(startRef, prev.Ref);
            Assert.AreEqual(startRef, next.Ref);
            Assert.AreEqual(tile, cur.Tile);
        }

        [TestMethod]
        public void Raycast_RejectsInvalidRequests()
        {
            var navmesh = SoloMesh();

            var request = new RaycastRequest { StartPos = Vector3.Zero, EndPos = new Vector3(1, 0, 1), Filter = null, MaxPath = 8 };

            var status = navmesh.Raycast(request, out RaycastHit hit);

            Assert.IsTrue(status.HasFlag(Status.DT_FAILURE));
            Assert.IsTrue(status.HasFlag(Status.DT_INVALID_PARAM));
            Assert.AreEqual(0f, hit.T);
        }

        [TestMethod]
        public void Raycast_FindsTheSurfaceOfThePlane()
        {
            var navmesh = TiledMesh();

            navmesh.CalcTileLoc(Vector3.Zero, out int cx, out int cy);
            var tile = navmesh.GetTileAt(cx, cy, 0);
            Assert.IsNotNull(tile);
            Assert.IsGreaterThan(0, tile.Header.PolyCount);

            var request = new RaycastRequest
            {
                StartPos = Vector3.Zero,
                EndPos = new Vector3(5, 0, 5),
                StartRef = navmesh.EncodePolyId(tile.Salt, tile.Index, 0),
                Filter = new BasicQueryFilter(),
                MaxPath = 8,
            };

            var status = navmesh.Raycast(request, out RaycastHit hit);

            Assert.IsTrue(status.HasFlag(Status.DT_SUCCESS));
            Assert.IsGreaterThanOrEqualTo(0f, hit.T);
        }

        [TestMethod]
        public void Raycast_FollowsNeighbourTiles()
        {
            var navmesh = TiledMesh();
            var (from, _, fromPos, toPos) = NeighbourRay(navmesh);

            var status = navmesh.Raycast(Ray(navmesh, from, fromPos, toPos), out RaycastHit hit);

            Assert.IsTrue(status.HasFlag(Status.DT_SUCCESS));
            Assert.IsFalse(status.HasFlag(Status.DT_BUFFER_TOO_SMALL));
            Assert.IsGreaterThanOrEqualTo(0f, hit.T);
        }

        [TestMethod]
        public void Raycast_StopsAtTheMeshBorder()
        {
            var navmesh = TiledMesh();
            var (from, _, fromPos, _) = NeighbourRay(navmesh);

            var status = navmesh.Raycast(Ray(navmesh, from, fromPos, fromPos + new Vector3(40, 0, 40), 32), out RaycastHit hit);

            Assert.IsTrue(status.HasFlag(Status.DT_SUCCESS));
            Assert.IsGreaterThan(0f, hit.HitNormal.LengthSquared(), "The ray stopped against a wall.");
        }

        [TestMethod]
        public void Raycast_WithCostsAccumulatesTheAreaCost()
        {
            var navmesh = TiledMesh();
            var (from, _, fromPos, toPos) = NeighbourRay(navmesh);

            var request = Ray(navmesh, from, fromPos, toPos);
            request.Options = RaycastOptions.DT_RAYCAST_USE_COSTS;

            var status = navmesh.Raycast(request, out RaycastHit hit);

            Assert.IsTrue(status.HasFlag(Status.DT_SUCCESS));
            Assert.IsGreaterThan(0f, hit.PathCost);
        }

        #endregion

        #region Tile management

        [TestMethod]
        public void AddTile_RejectsInvalidHeadersAndOccupiedLocations()
        {
            var navmesh = TiledMesh();
            navmesh.CalcTileLoc(Vector3.Zero, out int cx, out int cy);

            var good = QuadTile(cx + 3, cy + 3);
            Assert.IsTrue(navmesh.AddTile(good));
            Assert.IsTrue(navmesh.HasTilesAt(cx + 3, cy + 3));

            Assert.IsFalse(navmesh.AddTile(good), "The location is already taken.");

            var bad = QuadTile(cx + 4, cy + 4);
            var badHeader = bad.Header;
            badHeader.Magic = 0;
            bad.Header = badHeader;
            Assert.IsFalse(navmesh.AddTile(bad));
            Assert.IsFalse(navmesh.HasTilesAt(cx + 4, cy + 4));
        }

        [TestMethod]
        public void RemoveTilesAt_DeletesTilesAtTheCoordinates()
        {
            var navmesh = TiledMesh();
            navmesh.CalcTileLoc(Vector3.Zero, out int cx, out int cy);

            Assert.IsTrue(navmesh.HasTilesAt(cx, cy));
            navmesh.RemoveTilesAt(cx, cy);
            Assert.IsFalse(navmesh.HasTilesAt(cx, cy));
        }

        [TestMethod]
        public void RemoveTilesAt_DeletesTilesInTheList()
        {
            var navmesh = TiledMesh();
            var tiles = ExistingTiles(navmesh);
            Assert.IsGreaterThanOrEqualTo(2, tiles.Count, "The plane build creates several tiles.");

            navmesh.RemoveTilesAt(tiles);

            foreach (var (x, y) in tiles)
            {
                Assert.IsFalse(navmesh.HasTilesAt(x, y));
            }
        }

        [TestMethod]
        public void RemoveTilesAt_UsesTileCacheWhenItExists()
        {
            var settings = BuildSettings.CreateDefault();
            var bounds = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 1, 10));
            var navmesh = new NavMesh(NavMeshParams.GetNavMeshParamsTiled(bounds, settings));

            var input = PlaneInput(20);
            input.Refresh(settings);
            navmesh.CreateTileCache(input, TileCacheParams.GetTileCacheParams(settings, Agent(), bounds));
            navmesh.TileCache.AddTile(new TileCacheData { Header = new TileCacheLayerHeader { TX = 2, TY = 3 } }, CompressedTileFlagTypes.Free);

            Assert.IsNotNull(navmesh.TileCache.GetTileAt(2, 3, 0));
            navmesh.RemoveTilesAt(2, 3);
            Assert.IsNull(navmesh.TileCache.GetTileAt(2, 3, 0));
        }

        [TestMethod]
        public void RemoveTilesAt_WithTileCacheAlsoRemovesTheBuiltMeshTile()
        {
            var settings = BuildSettings.CreateDefault();
            settings.UseTileCache = true;

            var input = PlaneInput(20);
            input.Refresh(settings);

            var navmesh = NavMesh.Build(settings, input, Agent());

            (int x, int y) location = default;
            bool found = false;
            int max = Math.Min(navmesh.TileCache.GetMaxTileCount(), 32);
            for (int tx = 0; tx < max && !found; ++tx)
            {
                for (int ty = 0; ty < max && !found; ++ty)
                {
                    if (navmesh.TileCache.GetTileAt(tx, ty, 0) != null && navmesh.HasTilesAt(tx, ty))
                    {
                        location = (tx, ty);
                        found = true;
                    }
                }
            }

            Assert.IsTrue(found, "The tiled cache build created a cache tile with a matching mesh tile.");

            navmesh.RemoveTilesAt(location.x, location.y);

            Assert.IsNull(navmesh.TileCache.GetTileAt(location.x, location.y, 0));
            Assert.IsFalse(navmesh.HasTilesAt(location.x, location.y), "The mesh tile built from the layer is removed too.");
        }

        [TestMethod]
        public void RemoveTilesAtList_UsesTileCacheWhenItExists()
        {
            var settings = BuildSettings.CreateDefault();
            var bounds = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 1, 10));
            var navmesh = new NavMesh(NavMeshParams.GetNavMeshParamsTiled(bounds, settings));

            var input = PlaneInput(20);
            input.Refresh(settings);
            navmesh.CreateTileCache(input, TileCacheParams.GetTileCacheParams(settings, Agent(), bounds));
            navmesh.TileCache.AddTile(new TileCacheData { Header = new TileCacheLayerHeader { TX = 1, TY = 1 } }, CompressedTileFlagTypes.Free);

            navmesh.RemoveTilesAt([(1, 1)]);

            Assert.IsNull(navmesh.TileCache.GetTileAt(1, 1, 0));
        }

        [TestMethod]
        public void RemoveTileAt_HeaderRemovesTheMeshTile()
        {
            var navmesh = MeshWithOneTile();

            navmesh.RemoveTileAt(new TileCacheLayerHeader { TX = 0, TY = 0, TLayer = 0 });

            Assert.IsFalse(navmesh.HasTilesAt(0, 0));

            navmesh.RemoveTileAt(new TileCacheLayerHeader { TX = 6, TY = 6, TLayer = 0 });
            Assert.IsFalse(navmesh.HasTilesAt(6, 6), "Removing a missing tile is a no-op.");
        }

        #endregion

        #region Debug and tile cache builds

        [TestMethod]
        public void Build_SoloWithDebugInfoKeepsTheBuildData()
        {
            var settings = BuildSettings.CreateDefault();
            settings.BuildMode = BuildModes.Solo;
            settings.EnableDebugInfo = true;

            var input = PlaneInput(20);
            input.Refresh(settings);

            var navmesh = NavMesh.Build(settings, input, Agent());

            var data = navmesh.GetSoloBuildData();
            Assert.IsNotNull(data.Heightfield);
            Assert.IsNotNull(data.PolyMesh);
        }

        [TestMethod]
        public void Build_TiledWithTileCachePopulatesTheCache()
        {
            var settings = BuildSettings.CreateDefault();
            settings.UseTileCache = true;

            var input = PlaneInput(20);
            input.Refresh(settings);

            var navmesh = NavMesh.Build(settings, input, Agent());

            Assert.IsNotNull(navmesh.TileCache);

            var cacheTiles = 0;
            int max = Math.Min(navmesh.TileCache.GetMaxTileCount(), 32);
            for (int x = 0; x < max; ++x)
            {
                for (int y = 0; y < max; ++y)
                {
                    if (navmesh.TileCache.GetTileAt(x, y, 0) != null)
                    {
                        cacheTiles++;
                    }
                }
            }

            Assert.IsGreaterThan(0, cacheTiles, "The tiled cache build stored at least one tile.");
        }

        #endregion

        #region Off-mesh links

        [TestMethod]
        public void OffMeshConnection_IsStoredAndLinkedToTheNearestPoly()
        {
            var navmesh = SingleTile(OffMeshTile(false));

            var tile = navmesh.GetTileAt(0, 0, 0);
            var cons = tile.GetOffMeshConnections();

            Assert.HasCount(1, cons);
            Assert.AreEqual(0xff, cons[0].Side, "Both endpoints are inside the tile bounds.");
            Assert.IsTrue(cons[0].IsBidirectional());

            var poly = tile.Polys[cons[0].Poly];
            Assert.AreEqual(PolyTypes.OffmeshConnection, poly.Type);
            Assert.AreNotEqual(MeshTile.DT_NULL_LINK, poly.FirstLink, "The connection is linked to a polygon.");
        }

        [TestMethod]
        public void OffMeshConnection_UsesTheBvTreeQueryPath()
        {
            var navmesh = SingleTile(OffMeshTile(true));

            var tile = navmesh.GetTileAt(0, 0, 0);
            Assert.IsNotNull(tile.BvTree);
            Assert.HasCount(1, tile.GetOffMeshConnections());
            Assert.AreNotEqual(MeshTile.DT_NULL_LINK, tile.Polys[tile.GetOffMeshConnections()[0].Poly].FirstLink);
        }

        [TestMethod]
        public void GetPolyHeight_OffMeshConnectionUsesTheSegment()
        {
            var navmesh = SingleTile(OffMeshTile(false));
            var tile = navmesh.GetTileAt(0, 0, 0);
            int conRef = navmesh.EncodePolyId(tile.Salt, tile.Index, tile.GetOffMeshConnections()[0].Poly);

            var status = navmesh.GetPolyHeight(conRef, new Vector3(2, 0, 2), out float height);

            Assert.IsTrue(status.HasFlag(Status.DT_SUCCESS));
            Assert.IsLessThan(0.001f, MathF.Abs(height), "The connection segment is flat.");
        }

        [TestMethod]
        public void ClosestPointOnPoly_OffMeshConnectionProjectsOntoTheSegment()
        {
            var navmesh = SingleTile(OffMeshTile(false));
            var tile = navmesh.GetTileAt(0, 0, 0);
            int conRef = navmesh.EncodePolyId(tile.Salt, tile.Index, tile.GetOffMeshConnections()[0].Poly);

            var status = navmesh.ClosestPointOnPoly(conRef, new Vector3(2, 5, 2), out Vector3 closest, out bool posOverPoly);

            Assert.IsTrue(status.HasFlag(Status.DT_SUCCESS));
            Assert.IsFalse(posOverPoly, "Off-mesh connections have no detail polygon.");
            Assert.IsLessThan(0.01f, MathF.Abs(closest.X - 2f));
            Assert.IsLessThan(0.01f, MathF.Abs(closest.Y));
            Assert.IsLessThan(0.01f, MathF.Abs(closest.Z - 2f));
        }

        #endregion

        #region Helpers

        private static Vector3 Centroid(Vector3[] verts)
        {
            var sum = Vector3.Zero;
            foreach (var v in verts)
            {
                sum += v;
            }
            return sum / verts.Length;
        }

        private static MeshData QuadTile(int x, int y)
        {
            var poly = new IndexedPolygon(6, true);
            poly.SetVertex(0, 0);
            poly.SetVertex(1, 1);
            poly.SetVertex(2, 2);
            poly.SetVertex(3, 3);

            var data = MeshData.CreateNavMeshData(new NavMeshCreateParams
            {
                Verts = [new Vector3I(0, 0, 0), new Vector3I(1, 0, 0), new Vector3I(1, 0, 1), new Vector3I(0, 0, 1)],
                VertCount = 4,
                Polys = [poly],
                PolyFlags = [0],
                PolyAreas = [0],
                PolyCount = 1,
                NVP = 6,
                Bounds = new BoundingBox(new Vector3(0, 0, 0), new Vector3(1, 1, 1)),
                CellSize = 1f,
                CellHeight = 1f,
                WalkableClimb = 0.5f,
            });

            var header = data.Header;
            header.X = x;
            header.Y = y;
            data.Header = header;
            return data;
        }

        private static NavMesh SingleTile(MeshData data)
        {
            var navmesh = new NavMesh(new NavMeshParams
            {
                TileWidth = 8f,
                TileHeight = 8f,
                MaxTiles = 16,
                MaxPolys = 1 << 8,
            });

            Assert.IsTrue(navmesh.AddTile(data));
            return navmesh;
        }

        // Tile with one quad polygon and one off-mesh connection whose endpoints are
        // inside the tile bounds, so the connection is stored as an off-mesh polygon.
        private static MeshData OffMeshTile(bool buildBvTree)
        {
            var poly = new IndexedPolygon(6, true);
            poly.SetVertex(0, 0);
            poly.SetVertex(1, 1);
            poly.SetVertex(2, 2);
            poly.SetVertex(3, 3);
            poly.SetVertex(4, 4);
            poly.SetVertex(5, 5);

            var con = new GraphConnection
            {
                Start = new Vector3(1, 0, 1),
                End = new Vector3(3, 0, 3),
                Radius = 1f,
                BiDirectional = true,
            };
            con.SetAreaType(0);
            con.SetFlagType(0);

            var data = MeshData.CreateNavMeshData(new NavMeshCreateParams
            {
                Verts = [new Vector3I(0, 1, 0), new Vector3I(3, 1, 0), new Vector3I(5, 1, 0), new Vector3I(5, 1, 5), new Vector3I(3, 1, 5), new Vector3I(0, 1, 5)],
                VertCount = 6,
                Polys = [poly],
                PolyFlags = [0],
                PolyAreas = [0],
                PolyCount = 1,
                NVP = 6,
                OffMeshCon = [con],
                OffMeshConCount = 1,
                Bounds = new BoundingBox(new Vector3(-1, -1, -1), new Vector3(6, 6, 6)),
                CellSize = 1f,
                CellHeight = 1f,
                WalkableHeight = 2f,
                WalkableRadius = 0.5f,
                WalkableClimb = 0.5f,
                BuildBvTree = buildBvTree,
            });

            var header = data.Header;
            header.X = 0;
            header.Y = 0;
            data.Header = header;
            return data;
        }

        // Closest pair of polygon centroids across two neighbouring tiles, so the
        // ray between them crosses a tile boundary.
        private static (MeshTile from, MeshTile to, Vector3 fromPos, Vector3 toPos) NeighbourRay(NavMesh navmesh)
        {
            MeshTile bestA = null;
            MeshTile bestB = null;
            Vector3 pa = Vector3.Zero;
            Vector3 pb = Vector3.Zero;
            float best = float.MaxValue;

            foreach (var (x, y) in ExistingTiles(navmesh))
            {
                for (int dx = -1; dx <= 1; ++dx)
                {
                    for (int dy = -1; dy <= 1; ++dy)
                    {
                        if (dx == 0 && dy == 0)
                        {
                            continue;
                        }

                        var a = navmesh.GetTileAt(x, y, 0);
                        var b = navmesh.GetTileAt(x + dx, y + dy, 0);
                        if (a == null || b == null)
                        {
                            continue;
                        }

                        foreach (var polyA in a.GetPolys())
                        {
                            var ca = Centroid(a.GetPolyVerts(polyA));
                            foreach (var polyB in b.GetPolys())
                            {
                                var cb = Centroid(b.GetPolyVerts(polyB));
                                float d = Vector3.DistanceSquared(ca, cb);
                                if (d < best)
                                {
                                    best = d;
                                    bestA = a;
                                    bestB = b;
                                    pa = ca;
                                    pb = cb;
                                }
                            }
                        }
                    }
                }
            }

            Assert.IsNotNull(bestA, "The tiled build did not produce two neighbouring tiles.");
            return (bestA, bestB, pa, pb);
        }

        private static RaycastRequest Ray(NavMesh navmesh, MeshTile tile, Vector3 start, Vector3 end, int maxPath = 8)
        {
            var filter = new BasicQueryFilter();
            filter.SetAreaCost(0, 2f);

            return new RaycastRequest
            {
                StartPos = start,
                EndPos = end,
                StartRef = navmesh.EncodePolyId(tile.Salt, tile.Index, 0),
                Filter = filter,
                MaxPath = maxPath,
            };
        }

        #endregion
    }
}