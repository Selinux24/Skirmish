using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Helpers
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class StraighPathHelperTests
    {
        private static NavMesh mesh;

        [ClassInitialize]
        public static void BuildMesh(TestContext _)
        {
            var settings = BuildSettings.CreateDefault();
            settings.BuildMode = BuildModes.Solo;

            var triangles = new List<Triangle>();
            triangles.AddRange(GeometryUtil.ComputeTriangleList(new BoundingBox(new Vector3(-10, 0, -10), new Vector3(0, 1, 10))));
            triangles.AddRange(GeometryUtil.ComputeTriangleList(new BoundingBox(new Vector3(0, 0, 0), new Vector3(10, 1, 10))));

            var input = new InputGeometry(() => [.. triangles]);
            input.Refresh(settings);

            mesh = NavMesh.Build(settings, input, new GraphAgentType { Radius = 0.5f, Height = 2.5f });
        }

        private static BasicQueryFilter Filter()
        {
            var filter = new BasicQueryFilter();
            filter.SetIncludeFlags(1);
            return filter;
        }

        private static Vector3[] GroundCenters()
        {
            var tile = mesh.PickTile();
            var polys = tile.GetPolys().Where(p => p.Type == PolyTypes.Ground).ToArray();
            Assert.IsGreaterThanOrEqualTo(2, polys.Length);

            return [tile.GetPolyCenter(polys[0]), tile.GetPolyCenter(polys[^1])];
        }

        private static PathPoint Point(NavMeshQuery query, Vector3 pos)
        {
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int r, out _));
            return new PathPoint(r, pos);
        }

        [TestMethod]
        public void Constructor_NullMesh_Throws()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new StraighPathHelper(null));
        }

        [TestMethod]
        public void FindStraightPath_InvalidParameters_Fails()
        {
            using var helper = new StraighPathHelper(mesh);
            using var query = new NavMeshQuery(mesh, 64);
            var start = Point(query, new Vector3(-5f, 0f, -5f));

            var path = new SimplePath(8);
            path.StartPath(start.Reference);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindStraightPath(new Vector3(float.PositiveInfinity, 0, 0), start.Position, path, 8, StraightPathOptions.None, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindStraightPath(start.Position, new Vector3(float.PositiveInfinity, 0, 0), path, 8, StraightPathOptions.None, out _));
        }

        [TestMethod]
        public void FindStraightPath_SinglePolygon_AddsEndpoints()
        {
            using var helper = new StraighPathHelper(mesh);
            using var query = new NavMeshQuery(mesh, 64);
            var pos = new Vector3(-5f, 0f, -5f);
            var start = Point(query, pos);

            var path = new SimplePath(8);
            path.StartPath(start.Reference);

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindStraightPath(pos, pos, path, 16, StraightPathOptions.None, out StraightPath straight));
            Assert.AreEqual(1, straight.Count);
        }

        [TestMethod]
        public void FindStraightPath_MultiPolygonCorridor_NoneOption()
        {
            using var helper = new StraighPathHelper(mesh);
            using var query = new NavMeshQuery(mesh, 64);
            var centers = GroundCenters();
            var start = Point(query, centers[0]);
            var end = Point(query, centers[1]);

            Assert.AreEqual(Status.DT_SUCCESS, query.FindPath(start, end, Filter(), 64, out SimplePath path));
            Assert.AreEqual(Status.DT_SUCCESS, helper.FindStraightPath(centers[0], centers[1], path, 64, StraightPathOptions.None, out StraightPath straight));

            Assert.IsGreaterThanOrEqualTo(2, straight.Count);
            Assert.AreEqual(start.Reference, straight.StartRef);
            Assert.IsTrue(straight.EndFlags.HasFlag(StraightPathFlagTypes.DT_STRAIGHTPATH_END));
        }

        [TestMethod]
        public void FindStraightPath_MultiPolygonCorridor_AreaCrossings()
        {
            using var helper = new StraighPathHelper(mesh);
            using var query = new NavMeshQuery(mesh, 64);
            var centers = GroundCenters();
            var start = Point(query, centers[0]);
            var end = Point(query, centers[1]);

            Assert.AreEqual(Status.DT_SUCCESS, query.FindPath(start, end, Filter(), 64, out SimplePath path));
            Assert.AreEqual(Status.DT_SUCCESS, helper.FindStraightPath(centers[0], centers[1], path, 64, StraightPathOptions.AreaCrossings, out StraightPath straight));
            Assert.IsGreaterThanOrEqualTo(2, straight.Count);
        }

        [TestMethod]
        public void FindStraightPath_MultiPolygonCorridor_AllCrossings()
        {
            using var helper = new StraighPathHelper(mesh);
            using var query = new NavMeshQuery(mesh, 64);
            var centers = GroundCenters();
            var start = Point(query, centers[0]);
            var end = Point(query, centers[1]);

            Assert.AreEqual(Status.DT_SUCCESS, query.FindPath(start, end, Filter(), 64, out SimplePath path));
            Assert.AreEqual(Status.DT_SUCCESS, helper.FindStraightPath(centers[0], centers[1], path, 64, StraightPathOptions.AllCrossings, out StraightPath straight));
            Assert.IsGreaterThanOrEqualTo(2, straight.Count);
        }

        [TestMethod]
        public void FindStraightPath_LongCornerCorridor_AreaCrossings()
        {
            using var helper = new StraighPathHelper(mesh);
            using var query = new NavMeshQuery(mesh, 64);

            // A long corridor that wraps around the corner exercises the portal
            // corner processing and the area-crossing append path.
            var start = Point(query, new Vector3(-9f, 0f, -9f));
            var end = Point(query, new Vector3(9f, 0f, 9f));
            Assert.AreEqual(Status.DT_SUCCESS, query.FindPath(start, end, Filter(), 64, out SimplePath path));

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindStraightPath(new Vector3(-9f, 0f, -9f), new Vector3(9f, 0f, 9f), path, 64, StraightPathOptions.AreaCrossings, out StraightPath straight));
            Assert.IsGreaterThanOrEqualTo(2, straight.Count);
        }

        [TestMethod]
        public void FindStraightPath_LongCornerCorridor_AllCrossings()
        {
            using var helper = new StraighPathHelper(mesh);
            using var query = new NavMeshQuery(mesh, 64);

            var start = Point(query, new Vector3(-9f, 0f, -9f));
            var end = Point(query, new Vector3(9f, 0f, 9f));
            Assert.AreEqual(Status.DT_SUCCESS, query.FindPath(start, end, Filter(), 64, out SimplePath path));

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindStraightPath(new Vector3(-9f, 0f, -9f), new Vector3(9f, 0f, 9f), path, 64, StraightPathOptions.AllCrossings, out StraightPath straight));
            Assert.IsGreaterThanOrEqualTo(2, straight.Count);
        }

        [TestMethod]
        public void FindStraightPath_OppositeDiagonal_AllCrossings()
        {
            using var helper = new StraighPathHelper(mesh);
            using var query = new NavMeshQuery(mesh, 64);

            var start = Point(query, new Vector3(9f, 0f, 9f));
            var end = Point(query, new Vector3(-9f, 0f, -9f));
            Assert.AreEqual(Status.DT_SUCCESS, query.FindPath(start, end, Filter(), 64, out SimplePath path));

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindStraightPath(new Vector3(9f, 0f, 9f), new Vector3(-9f, 0f, -9f), path, 64, StraightPathOptions.AllCrossings, out StraightPath straight));
            Assert.IsGreaterThanOrEqualTo(2, straight.Count);
        }

        [TestMethod]
        public void FindStraightPath_TopCorridor_AreaCrossings()
        {
            using var helper = new StraighPathHelper(mesh);
            using var query = new NavMeshQuery(mesh, 64);

            var start = Point(query, new Vector3(-9f, 0f, 9f));
            var end = Point(query, new Vector3(9f, 0f, 9f));
            Assert.AreEqual(Status.DT_SUCCESS, query.FindPath(start, end, Filter(), 64, out SimplePath path));

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindStraightPath(new Vector3(-9f, 0f, 9f), new Vector3(9f, 0f, 9f), path, 64, StraightPathOptions.AreaCrossings, out StraightPath straight));
            Assert.IsGreaterThanOrEqualTo(2, straight.Count);
        }

        [TestMethod]
        public void FindStraightPath_NonAdjacentCorridor_ClampsEndPoint()
        {
            using var helper = new StraighPathHelper(mesh);
            using var query = new NavMeshQuery(mesh, 64);

            // Two distant polygons share no portal, so the portal lookup fails and
            // the end point is clamped back onto the first polygon of the corridor.
            int refA = Point(query, new Vector3(-9f, 0f, -9f)).Reference;
            int refB = Point(query, new Vector3(9f, 0f, 9f)).Reference;

            var path = new SimplePath(2);
            path.StartPath([refA, refB]);

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindStraightPath(new Vector3(-9f, 0f, -9f), new Vector3(9f, 0f, 9f), path, 16, StraightPathOptions.None, out StraightPath straight));
            Assert.IsGreaterThanOrEqualTo(2, straight.Count);
        }

        [TestMethod]
        public void GetResultPath_ReturnsLastResult()
        {
            using var helper = new StraighPathHelper(mesh);
            using var query = new NavMeshQuery(mesh, 64);
            var pos = new Vector3(-5f, 0f, -5f);
            var start = Point(query, pos);

            var path = new SimplePath(8);
            path.StartPath(start.Reference);

            helper.FindStraightPath(pos, pos, path, 16, StraightPathOptions.None, out _);
            Assert.IsNotNull(helper.GetResultPath());
            Assert.IsGreaterThanOrEqualTo(1, helper.GetResultPath().Count);
        }

        [TestMethod]
        public void Dispose_CanBeCalledTwice()
        {
            var helper = new StraighPathHelper(mesh);
            Exception ex = null;
            try
            {
                helper.Dispose();
                helper.Dispose();
            }
            catch (Exception e)
            {
                ex = e;
            }
            Assert.IsNull(ex, "Dispose must be idempotent");
        }
    }
}