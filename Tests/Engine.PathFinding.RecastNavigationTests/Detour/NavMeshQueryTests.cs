using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Crowds;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class NavMeshQueryTests
    {
        private static NavMesh mesh;

        [ClassInitialize]
        public static void BuildMesh(TestContext _)
        {
            var settings = BuildSettings.CreateDefault();
            settings.BuildMode = BuildModes.Solo;

            // Two touching boxes form an L shaped walkable area, which the builder
            // splits into several adjacent polygons.
            var triangles = new List<Triangle>();
            triangles.AddRange(GeometryUtil.ComputeTriangleList(new BoundingBox(new Vector3(-10, 0, -10), new Vector3(0, 1, 10))));
            triangles.AddRange(GeometryUtil.ComputeTriangleList(new BoundingBox(new Vector3(0, 0, 0), new Vector3(10, 1, 10))));

            var input = new InputGeometry(() => [.. triangles]);
            input.Refresh(settings);

            mesh = NavMesh.Build(settings, input, new GraphAgentType { Radius = 0.5f, Height = 2.5f });
        }

        // Walkable polygons are flagged with the default walkable area, which must be
        // included for a filter to accept them.
        private static BasicQueryFilter Filter()
        {
            var filter = new BasicQueryFilter();
            filter.SetIncludeFlags(1);
            return filter;
        }

        // Rejects every polygon: no flag can be included.
        private static BasicQueryFilter RejectAll()
        {
            var filter = new BasicQueryFilter();
            filter.SetIncludeFlags(0);
            return filter;
        }

        private static MeshTile Tile()
        {
            var tile = mesh.PickTile();
            Assert.IsNotNull(tile);
            return tile;
        }

        private static Vector3[] GroundCenters(MeshTile tile)
        {
            var polys = tile.GetPolys().Where(p => p.Type == PolyTypes.Ground).ToArray();
            Assert.IsGreaterThanOrEqualTo(2, polys.Length);

            var centers = new Vector3[2];
            centers[0] = tile.GetPolyCenter(polys[0]);
            centers[1] = tile.GetPolyCenter(polys[^1]);
            return centers;
        }

        private static PathPoint Point(NavMeshQuery query, Vector3 pos)
        {
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int r, out _));
            Assert.AreNotEqual(0, r);
            return new PathPoint(r, pos);
        }

        [TestMethod]
        public void Constructor_NullMesh_Throws()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new NavMeshQuery(null, 64));
        }

        [TestMethod]
        public void Constructor_InvalidMaxNodes_Throws()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new NavMeshQuery(mesh, 0));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new NavMeshQuery(mesh, -1));
        }

        [TestMethod]
        public void GetAttachedNavMesh_ReturnsTheMesh()
        {
            using var query = new NavMeshQuery(mesh, 64);

            Assert.AreSame(mesh, query.GetAttachedNavMesh());
        }

        [TestMethod]
        public void FindNearestPoly_FindsPolygonContainingThePoint()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var pos = GroundCenters(Tile())[0];

            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int r, out Vector3 pt));
            Assert.IsTrue(mesh.IsValidPolyRef(r));
            Assert.IsLessThan(2f, Vector3.Distance(pos, pt));
        }

        [TestMethod]
        public void FindNearestPoly_OutsideMesh_Fails()
        {
            using var query = new NavMeshQuery(mesh, 64);

            Assert.AreEqual(Status.DT_FAILURE, query.FindNearestPoly(new Vector3(1000, 1000, 1000), new Vector3(1f, 1f, 1f), Filter(), out int r, out _));
            Assert.AreEqual(0, r);
        }

        [TestMethod]
        public void FindNearestPoly_NullFilter_Fails()
        {
            using var query = new NavMeshQuery(mesh, 64);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FindNearestPoly(Vector3.Zero, new Vector3(1f, 1f, 1f), null, out _, out _));
        }

        [TestMethod]
        public void FindPath_SamePolygon_ReturnsSingleRef()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var start = Point(query, GroundCenters(Tile())[0]);

            Assert.AreEqual(Status.DT_SUCCESS, query.FindPath(start, start, Filter(), 16, out SimplePath path));
            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(start.Reference, path.Start);
            Assert.AreEqual(start.Reference, path.End);
        }

        [TestMethod]
        public void FindPath_AcrossPolygons_ReturnsCorridor()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var centers = GroundCenters(Tile());
            var start = Point(query, centers[0]);
            var end = Point(query, centers[1]);

            Assert.AreEqual(Status.DT_SUCCESS, query.FindPath(start, end, Filter(), 64, out SimplePath path));
            Assert.IsGreaterThanOrEqualTo(1, path.Count);
            Assert.AreEqual(start.Reference, path.GetPath()[0]);
            Assert.AreEqual(end.Reference, path.End);
            Assert.IsTrue(mesh.IsValidPolyRef(path.End));
        }

        [TestMethod]
        public void FindPath_InvalidParameters_Fails()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var start = Point(query, GroundCenters(Tile())[0]);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FindPath(start, start, null, 16, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FindPath(new PathPoint(0, Vector3.Zero), start, Filter(), 16, out _));

            // A non positive capacity is validated before allocating the path buffer.
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FindPath(start, start, Filter(), 0, out var emptyPath));
            Assert.IsNull(emptyPath);
        }

        [TestMethod]
        public void FindStraightPath_ReturnsPointsAlongTheCorridor()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var centers = GroundCenters(Tile());
            var start = Point(query, centers[0]);
            var end = Point(query, centers[1]);

            Assert.AreEqual(Status.DT_SUCCESS, query.FindPath(start, end, Filter(), 64, out SimplePath path));
            Assert.AreEqual(Status.DT_SUCCESS, query.FindStraightPath(centers[0], centers[1], path, 64, StraightPathOptions.None, out StraightPath straight));

            Assert.IsGreaterThanOrEqualTo(2, straight.Count);
            Assert.AreEqual(start.Reference, straight.StartRef);
            Assert.IsTrue(straight.GetPath().All(p => !p.IsInfinity));
            Assert.IsTrue(straight.EndFlags.HasFlag(StraightPathFlagTypes.DT_STRAIGHTPATH_END));
        }

        [TestMethod]
        public void FindStraightPath_InvalidCorridor_Fails()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var start = Point(query, GroundCenters(Tile())[0]);
            var path = new SimplePath(8);
            path.StartPath(start.Reference);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FindStraightPath(new Vector3(float.PositiveInfinity, 0, 0), start.Position, path, 8, StraightPathOptions.None, out _));
        }

        [TestMethod]
        public void SlicedFindPath_CompletesAndFinalizes()
        {
            using var query = new NavMeshQuery(mesh, 128);
            var centers = GroundCenters(Tile());
            var start = Point(query, centers[0]);
            var end = Point(query, centers[1]);

            Assert.AreEqual(Status.DT_IN_PROGRESS, query.InitSlicedFindPath(Filter(), start, end));

            int iterations = 0;
            Status status;
            do
            {
                status = query.UpdateSlicedFindPath(20, out int done);
                iterations += done;
            }
            while (status == Status.DT_IN_PROGRESS && iterations < 500);

            Assert.AreEqual(Status.DT_SUCCESS, status);
            Assert.AreEqual(Status.DT_SUCCESS, query.FinalizeSlicedFindPath(64, out SimplePath path));
            Assert.IsGreaterThanOrEqualTo(1, path.Count);
            Assert.AreEqual(start.Reference, path.GetPath()[0]);
        }

        [TestMethod]
        public void SlicedFindPath_SamePolygon_CompletesImmediately()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var start = Point(query, GroundCenters(Tile())[0]);

            Assert.AreEqual(Status.DT_SUCCESS, query.InitSlicedFindPath(Filter(), start, start));
            Assert.AreEqual(Status.DT_SUCCESS, query.UpdateSlicedFindPath(20, out int done));
            Assert.AreEqual(0, done);
            Assert.AreEqual(Status.DT_SUCCESS, query.FinalizeSlicedFindPath(16, out SimplePath path));
            Assert.AreEqual(1, path.Count);
        }

        [TestMethod]
        public void SlicedFindPath_InvalidParameters_Fails()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var start = Point(query, GroundCenters(Tile())[0]);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.InitSlicedFindPath(null, start, start));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FinalizeSlicedFindPath(0, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FinalizeSlicedFindPathPartial(16, [], out _));
        }

        [TestMethod]
        public void FinalizeSlicedFindPathPartial_ReturnsPartialCorridor()
        {
            using var query = new NavMeshQuery(mesh, 128);
            var centers = GroundCenters(Tile());
            var start = Point(query, centers[0]);
            var end = Point(query, centers[1]);

            Assert.AreEqual(Status.DT_IN_PROGRESS, query.InitSlicedFindPath(Filter(), start, end));
            query.UpdateSlicedFindPath(5, out _);

            Assert.AreEqual(Status.DT_SUCCESS, query.FinalizeSlicedFindPathPartial(64, [start.Reference], out SimplePath path));
            Assert.IsGreaterThanOrEqualTo(1, path.Count);
            Assert.AreEqual(start.Reference, path.GetPath()[0]);
        }

        [TestMethod]
        public void FindPolysAroundCircle_ReturnsTouchedPolygons()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var pos = GroundCenters(Tile())[0];
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int startRef, out _));

            Assert.AreEqual(Status.DT_SUCCESS, query.FindPolysAroundCircle(startRef, pos, 2f, Filter(), 16, out PolyRefs result));
            Assert.IsGreaterThanOrEqualTo(1, result.Count);
            Assert.IsTrue(mesh.IsValidPolyRef(result.GetReference(0)));
        }

        [TestMethod]
        public void FindPolysAroundCircle_InvalidParameters_Fails()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var pos = GroundCenters(Tile())[0];
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int startRef, out _));

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FindPolysAroundCircle(0, pos, 2f, Filter(), 16, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FindPolysAroundCircle(startRef, pos, -1f, Filter(), 16, out _));
        }

        [TestMethod]
        public void FindPolysAroundShape_ReturnsTouchedPolygons()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var tile = Tile();
            var poly = tile.GetPolys().First(p => p.Type == PolyTypes.Ground);
            var pos = tile.GetPolyCenter(poly);
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int startRef, out _));

            var verts = tile.GetPolyVerts(poly).ToArray();
            Assert.AreEqual(Status.DT_SUCCESS, query.FindPolysAroundShape(startRef, verts, Filter(), 16, out PolyRefs result));
            Assert.IsGreaterThanOrEqualTo(1, result.Count);
        }

        [TestMethod]
        public void FindLocalNeighbourhood_ReturnsPolygons()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var pos = GroundCenters(Tile())[0];
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int startRef, out _));

            Assert.AreEqual(Status.DT_SUCCESS, query.FindLocalNeighbourhood(startRef, pos, 3f, Filter(), 16, out PolyRefs result));
            Assert.IsGreaterThanOrEqualTo(1, result.Count);
            Assert.IsTrue(mesh.IsValidPolyRef(result.GetReference(0)));
        }

        [TestMethod]
        public void FindRandomPoint_ReturnsPointOnTheMesh()
        {
            using var query = new NavMeshQuery(mesh, 64);

            Assert.AreEqual(Status.DT_SUCCESS, query.FindRandomPoint(Filter(), out int r, out Vector3 pt));
            Assert.IsTrue(mesh.IsValidPolyRef(r));
            Assert.IsFalse(pt.IsInfinity);
        }

        [TestMethod]
        public void FindRandomPoint_NullFilter_Fails()
        {
            using var query = new NavMeshQuery(mesh, 64);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FindRandomPoint(null, out int r, out Vector3 pt));
            Assert.AreEqual(-1, r);
            Assert.AreEqual(0f, pt.X);
            Assert.AreEqual(0f, pt.Y);
            Assert.AreEqual(0f, pt.Z);
        }

        [TestMethod]
        public void FindRandomPoint_NoPassingPolygons_Fails()
        {
            using var query = new NavMeshQuery(mesh, 64);

            Assert.AreEqual(Status.DT_FAILURE, query.FindRandomPoint(RejectAll(), out int r, out _));
            Assert.AreEqual(-1, r);
        }

        [TestMethod]
        public void IsValidPolyRef_ChecksExistenceAndFilter()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var pos = GroundCenters(Tile())[0];
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int r, out _));

            Assert.IsTrue(query.IsValidPolyRef(r, Filter()));
            Assert.IsFalse(query.IsValidPolyRef(0, Filter()));
            Assert.IsFalse(query.IsValidPolyRef(r, RejectAll()));
        }

        [TestMethod]
        public void IsValid_ChecksEveryPolygonInBoundary()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var pos = GroundCenters(Tile())[0];
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int r, out _));

            Assert.IsFalse(query.IsValid(new LocalBoundary(), Filter()));

            var boundary = new LocalBoundary();
            boundary.Update(r, pos, 3f, query, Filter());
            Assert.IsGreaterThanOrEqualTo(1, boundary.PolyCount);
            Assert.IsTrue(query.IsValid(boundary, Filter()));

            Assert.IsFalse(query.IsValid(boundary, RejectAll()));
        }

        [TestMethod]
        public void MoveAlongSurface_MovesWithinTheMesh()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var centers = GroundCenters(Tile());
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(centers[0], new Vector3(1f, 1f, 1f), Filter(), out int startRef, out _));

            Assert.AreEqual(Status.DT_SUCCESS, query.MoveAlongSurface(startRef, centers[0], centers[1], Filter(), 32, out Vector3 result, out SimplePath visited));
            Assert.IsFalse(result.IsInfinity);
            Assert.IsGreaterThanOrEqualTo(1, visited.Count);
        }

        [TestMethod]
        public void MoveAlongSurface_InvalidParameters_Fails()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var pos = GroundCenters(Tile())[0];
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int startRef, out _));

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.MoveAlongSurface(0, pos, pos, Filter(), 32, out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.MoveAlongSurface(startRef, pos, pos, null, 32, out _, out _));

            // A non positive visited capacity is validated before allocating the buffer.
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.MoveAlongSurface(startRef, pos, pos, Filter(), 0, out _, out var emptyVisited));
            Assert.IsNull(emptyVisited);
        }

        [TestMethod]
        public void FindRandomPointAroundCircle_ReturnsPointNearTheCenter()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var pos = GroundCenters(Tile())[0];
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int startRef, out _));

            Assert.AreEqual(Status.DT_SUCCESS, query.FindRandomPointAroundCircle(startRef, pos, 4f, Filter(), out int r, out Vector3 pt));
            Assert.IsTrue(mesh.IsValidPolyRef(r));
            Assert.IsFalse(pt.IsInfinity);
        }

        [TestMethod]
        public void FindDistanceToWall_ReturnsTheNearestWall()
        {
            using var query = new NavMeshQuery(SingleQuadMesh(), 64);
            var tile = query.GetAttachedNavMesh().PickTile();
            var poly = tile.GetPolys()[0];
            var center = tile.GetPolyCenter(poly);
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(center, new Vector3(1f, 1f, 1f), Filter(), out int startRef, out _));

            Assert.AreEqual(Status.DT_SUCCESS, query.FindDistanceToWall(startRef, center, 2f, Filter(), out float dist, out Vector3 hitPos, out Vector3 normal));

            // The center of a 1x1 quad is 0.5 away from its nearest wall, not maxRadius.
            Assert.AreEqual(0.5f, dist, 0.01f);
            Assert.IsFalse(hitPos.IsInfinity);
            Assert.AreEqual(1f, normal.Length(), 0.01f);
        }

        [TestMethod]
        public void FindDistanceToWall_InvalidParameters_Fails()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var pos = GroundCenters(Tile())[0];
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int startRef, out _));

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FindDistanceToWall(0, pos, 2f, Filter(), out _, out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FindDistanceToWall(startRef, pos, -1f, Filter(), out _, out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, query.FindDistanceToWall(startRef, pos, 2f, null, out _, out _, out _));
        }

        [TestMethod]
        public void GetPolyWallSegments_ReturnsEveryEdgeAsWall()
        {
            using var query = new NavMeshQuery(SingleQuadMesh(), 64);
            var tile = query.GetAttachedNavMesh().PickTile();
            var poly = tile.GetPolys()[0];
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(tile.GetPolyCenter(poly), new Vector3(1f, 1f, 1f), Filter(), out int startRef, out _));

            Assert.AreEqual(Status.DT_SUCCESS, query.GetPolyWallSegments(startRef, Filter(), 8, out var segments));
            Assert.HasCount(4, segments);
            Assert.IsTrue(segments.All(s => s.R == 0));
        }

        [TestMethod]
        public void CalcPath_Follow_ReturnsSmoothPath()
        {
            using var query = new NavMeshQuery(mesh, 128);
            var centers = GroundCenters(Tile());

            Assert.AreEqual(Status.DT_SUCCESS, query.CalcPath(Filter(), new Vector3(1f, 1f, 1f), PathFindingMode.Follow, centers[0], centers[1], out IEnumerable<Vector3> path));
            Assert.IsNotNull(path);
            Assert.IsGreaterThanOrEqualTo(1, path.Count());
        }

        [TestMethod]
        public void CalcPath_Straight_ReturnsPathPoints()
        {
            using var query = new NavMeshQuery(mesh, 128);
            var centers = GroundCenters(Tile());

            Assert.AreEqual(Status.DT_SUCCESS, query.CalcPath(Filter(), new Vector3(1f, 1f, 1f), PathFindingMode.Straight, centers[0], centers[1], out IEnumerable<Vector3> path));
            Assert.IsNotNull(path);
            Assert.IsGreaterThanOrEqualTo(1, path.Count());
        }

        [TestMethod]
        public void CalcPath_Sliced_StaysInProgress()
        {
            using var query = new NavMeshQuery(mesh, 128);
            var centers = GroundCenters(Tile());

            Assert.AreEqual(Status.DT_IN_PROGRESS, query.CalcPath(Filter(), new Vector3(1f, 1f, 1f), PathFindingMode.Sliced, centers[0], centers[1], out IEnumerable<Vector3> path));
            Assert.IsNull(path);
        }

        [TestMethod]
        public void CalcPath_EndPointsOutsideMesh_Fails()
        {
            using var query = new NavMeshQuery(mesh, 64);

            Assert.AreEqual(Status.DT_FAILURE, query.CalcPath(Filter(), new Vector3(1f, 1f, 1f), PathFindingMode.Follow, new Vector3(1000, 1000, 1000), Vector3.Zero, out IEnumerable<Vector3> path));
            Assert.IsNull(path);
        }

        [TestMethod]
        public void CalcPath_UnknownMode_Fails()
        {
            using var query = new NavMeshQuery(mesh, 64);
            var centers = GroundCenters(Tile());

            Assert.AreEqual(Status.DT_FAILURE, query.CalcPath(Filter(), new Vector3(1f, 1f, 1f), (PathFindingMode)99, centers[0], centers[1], out IEnumerable<Vector3> path));
            Assert.IsNull(path);
        }

        [TestMethod]
        public void Dispose_FreesTheQueryHelpers()
        {
            var query = new NavMeshQuery(mesh, 64);
            var pos = GroundCenters(Tile())[0];
            query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out _, out _);
            query.FindRandomPoint(Filter(), out _, out _);

            Exception ex = null;
            try
            {
                query.Dispose();
                query.Dispose();
            }
            catch (Exception e)
            {
                ex = e;
            }
            Assert.IsNull(ex, "Dispose must be idempotent and free the query helpers");
        }

        // One quad polygon with no neighbours, so every edge is a wall.
        private static NavMesh SingleQuadMesh()
        {
            var polygon = new IndexedPolygon(6, true);
            polygon.SetVertex(0, 0);
            polygon.SetVertex(1, 1);
            polygon.SetVertex(2, 2);
            polygon.SetVertex(3, 3);

            var data = MeshData.CreateNavMeshData(new NavMeshCreateParams
            {
                Verts = [new Vector3I(0, 0, 0), new Vector3I(1, 0, 0), new Vector3I(1, 0, 1), new Vector3I(0, 0, 1)],
                VertCount = 4,
                Polys = [polygon],
                PolyFlags = [1],
                PolyAreas = [1],
                PolyCount = 1,
                NVP = 6,
                Bounds = new BoundingBox(new Vector3(0, 0, 0), new Vector3(1, 1, 1)),
                CellSize = 1f,
                CellHeight = 1f,
                WalkableClimb = 0.5f,
            });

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
    }
}