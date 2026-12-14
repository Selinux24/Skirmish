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
using Segment = Engine.PathFinding.RecastNavigation.Detour.Segment;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Helpers
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class WallHelperTests
    {
        private static NavMesh quadMesh;
        private static NavMesh lMesh;

        [ClassInitialize]
        public static void BuildMesh(TestContext _)
        {
            // One quad polygon with no neighbours, so every edge is a wall.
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

            quadMesh = new NavMesh(new NavMeshParams
            {
                TileWidth = 8f,
                TileHeight = 8f,
                MaxTiles = 16,
                MaxPolys = 1 << 8,
            });
            Assert.IsTrue(quadMesh.AddTile(data));

            var settings = BuildSettings.CreateDefault();
            settings.BuildMode = BuildModes.Solo;

            var triangles = new List<Triangle>();
            triangles.AddRange(GeometryUtil.ComputeTriangleList(new BoundingBox(new Vector3(-10, 0, -10), new Vector3(0, 1, 10))));
            triangles.AddRange(GeometryUtil.ComputeTriangleList(new BoundingBox(new Vector3(0, 0, 0), new Vector3(10, 1, 10))));

            var input = new InputGeometry(() => [.. triangles]);
            input.Refresh(settings);

            lMesh = NavMesh.Build(settings, input, new GraphAgentType { Radius = 0.5f, Height = 2.5f });
        }

        private static BasicQueryFilter Filter()
        {
            var filter = new BasicQueryFilter();
            filter.SetIncludeFlags(1);
            return filter;
        }

        private static int ResolveRef(Vector3 pos)
        {
            using var query = new NavMeshQuery(quadMesh, 64);
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int r, out _));
            return r;
        }

        private static int ResolveLRef(Vector3 pos)
        {
            using var query = new NavMeshQuery(lMesh, 64);
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int r, out _));
            return r;
        }

        private static Vector3[] GroundCenters()
        {
            var tile = lMesh.PickTile();
            var polys = tile.GetPolys().Where(p => p.Type == PolyTypes.Ground).ToArray();
            Assert.IsGreaterThanOrEqualTo(2, polys.Length);
            return [tile.GetPolyCenter(polys[0]), tile.GetPolyCenter(polys[^1])];
        }

        [TestMethod]
        public void Constructor_NullMesh_Throws()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new WallHelper(null, 64));
        }

        [TestMethod]
        public void FindDistanceToWall_InvalidParameters_Fails()
        {
            using var helper = new WallHelper(quadMesh, 64);
            int startRef = ResolveRef(new Vector3(0.5f, 0f, 0.5f));
            var pos = new Vector3(0.5f, 0f, 0.5f);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindDistanceToWall(0, pos, 2f, Filter(), out _, out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindDistanceToWall(startRef, new Vector3(float.PositiveInfinity, 0, 0), 2f, Filter(), out _, out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindDistanceToWall(startRef, pos, -1f, Filter(), out _, out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindDistanceToWall(startRef, pos, 2f, null, out _, out _, out _));
        }

        [TestMethod]
        public void FindDistanceToWall_ReturnsNearestWall()
        {
            using var helper = new WallHelper(quadMesh, 64);
            var center = new Vector3(0.5f, 0f, 0.5f);
            int startRef = ResolveRef(center);

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindDistanceToWall(startRef, center, 2f, Filter(), out float dist, out Vector3 hitPos, out Vector3 normal));

            // The center of a 1x1 quad is 0.5 away from its nearest wall.
            Assert.AreEqual(0.5f, dist, 0.01f);
            Assert.IsFalse(hitPos.IsInfinity);
            Assert.AreEqual(1f, normal.Length(), 0.01f);
        }

        [TestMethod]
        public void FindDistanceToWall_ExpandsAcrossPolygons()
        {
            using var helper = new WallHelper(lMesh, 64);
            var centers = GroundCenters();
            int startRef = ResolveLRef(centers[0]);

            // A wide radius forces the search to expand into neighbouring polygons
            // and to test internal and border edges against the filter.
            Assert.AreEqual(Status.DT_SUCCESS, helper.FindDistanceToWall(startRef, centers[0], 4f, Filter(), out float dist, out Vector3 hitPos, out Vector3 normal));
            Assert.IsFalse(hitPos.IsInfinity);
            Assert.AreEqual(1f, normal.Length(), 0.01f);
            Assert.IsGreaterThanOrEqualTo(0f, dist);
        }

        [TestMethod]
        public void GetPolyWallSegments_InvalidParameters_Fails()
        {
            using var helper = new WallHelper(quadMesh, 64);
            int startRef = ResolveRef(new Vector3(0.5f, 0f, 0.5f));

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.GetPolyWallSegments(0, Filter(), 8, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.GetPolyWallSegments(startRef, null, 8, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.GetPolyWallSegments(startRef, Filter(), -1, out _));
        }

        [TestMethod]
        public void GetPolyWallSegments_ReturnsEveryEdgeAsWall()
        {
            using var helper = new WallHelper(quadMesh, 64);
            int startRef = ResolveRef(new Vector3(0.5f, 0f, 0.5f));

            Assert.AreEqual(Status.DT_SUCCESS, helper.GetPolyWallSegments(startRef, Filter(), 8, out Segment[] segments));
            Assert.HasCount(4, segments);
            Assert.IsTrue(segments.All(s => s.R == 0));
        }

        [TestMethod]
        public void GetPolyWallSegments_BufferTooSmall()
        {
            using var helper = new WallHelper(quadMesh, 64);
            int startRef = ResolveRef(new Vector3(0.5f, 0f, 0.5f));

            // A single slot cannot hold all four wall segments.
            Status status = helper.GetPolyWallSegments(startRef, Filter(), 1, out Segment[] segments);
            Assert.IsTrue(status.HasFlag(Status.DT_BUFFER_TOO_SMALL));
            Assert.IsGreaterThanOrEqualTo(1, segments.Length);
        }

        [TestMethod]
        public void Dispose_CanBeCalledTwice()
        {
            var helper = new WallHelper(quadMesh, 64);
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