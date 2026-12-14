using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Helpers
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class FindPolysHelperTests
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

        private static int ResolveRef(Vector3 pos)
        {
            using var query = new NavMeshQuery(mesh, 64);
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int r, out _));
            return r;
        }

        [TestMethod]
        public void Constructor_NullMesh_Throws()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new FindPolysHelper(null, 64));
        }

        [TestMethod]
        public void FindPolysAroundCircle_InvalidParameters_Fails()
        {
            using var helper = new FindPolysHelper(mesh, 64);
            int startRef = ResolveRef(new Vector3(-5f, 0f, -5f));
            var pos = new Vector3(-5f, 0f, -5f);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindPolysAroundCircle(0, pos, 2f, Filter(), 16, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindPolysAroundCircle(startRef, pos, -1f, Filter(), 16, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindPolysAroundCircle(startRef, pos, 2f, null, 16, out _));
        }

        [TestMethod]
        public void FindPolysAroundCircle_ReturnsTouchedPolygons()
        {
            using var helper = new FindPolysHelper(mesh, 64);
            var pos = new Vector3(0f, 0f, 0f);
            int startRef = ResolveRef(pos);

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindPolysAroundCircle(startRef, pos, 6f, Filter(), 32, out PolyRefs result));
            Assert.IsGreaterThanOrEqualTo(1, result.Count);
            Assert.IsTrue(mesh.IsValidPolyRef(result.GetReference(0)));
        }

        [TestMethod]
        public void FindPolysAroundCircle_BufferTooSmall()
        {
            using var helper = new FindPolysHelper(mesh, 64);
            var pos = new Vector3(0f, 0f, 0f);
            int startRef = ResolveRef(pos);

            Status status = helper.FindPolysAroundCircle(startRef, pos, 6f, Filter(), 1, out PolyRefs result);
            Assert.IsTrue(status.HasFlag(Status.DT_BUFFER_TOO_SMALL));
            Assert.IsGreaterThanOrEqualTo(1, result.Count);
        }

        [TestMethod]
        public void FindPolysAroundShape_InvalidParameters_Fails()
        {
            using var helper = new FindPolysHelper(mesh, 64);
            int startRef = ResolveRef(new Vector3(-5f, 0f, -5f));

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindPolysAroundShape(0, [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1)], Filter(), 16, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindPolysAroundShape(startRef, null, Filter(), 16, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindPolysAroundShape(startRef, [new Vector3(0, 0, 0)], Filter(), 16, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindPolysAroundShape(startRef, [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1)], null, 16, out _));
        }

        [TestMethod]
        public void FindPolysAroundShape_ReturnsTouchedPolygons()
        {
            using var helper = new FindPolysHelper(mesh, 64);
            var pos = new Vector3(0f, 0f, 0f);
            int startRef = ResolveRef(pos);

            var verts = new[]
            {
                new Vector3(-1f, 0f, -1f),
                new Vector3(1f, 0f, -1f),
                new Vector3(1f, 0f, 1f),
                new Vector3(-1f, 0f, 1f),
            };

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindPolysAroundShape(startRef, verts, Filter(), 32, out PolyRefs result));
            Assert.IsGreaterThanOrEqualTo(1, result.Count);
        }

        [TestMethod]
        public void FindNearestPoly_ReturnsNearestPolygon()
        {
            using var helper = new FindPolysHelper(mesh, 64);
            var pos = new Vector3(-5f, 0f, -5f);

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int r, out Vector3 pt));
            Assert.IsTrue(mesh.IsValidPolyRef(r));
            Assert.IsFalse(pt.IsInfinity);
        }

        [TestMethod]
        public void FindNearestPoly_OutsideMesh_Fails()
        {
            using var helper = new FindPolysHelper(mesh, 64);

            Assert.AreEqual(Status.DT_FAILURE, helper.FindNearestPoly(new Vector3(1000f, 1000f, 1000f), new Vector3(1f, 1f, 1f), Filter(), out int r, out _));
            Assert.AreEqual(0, r);
        }

        [TestMethod]
        public void FindNearestPoly_NullFilter_Fails()
        {
            using var helper = new FindPolysHelper(mesh, 64);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindNearestPoly(new Vector3(-5f, 0f, -5f), new Vector3(1f, 1f, 1f), null, out _, out _));
        }

        [TestMethod]
        public void FindNearestPoly_TileWithoutBvTree_UsesReferenceScan()
        {
            // A manually built tile has no BV tree, so the query falls back to the
            // per polygon reference scan.
            var nav = SingleQuadMesh();
            using var helper = new FindPolysHelper(nav, 64);

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindNearestPoly(new Vector3(0.5f, 0f, 0.5f), new Vector3(1f, 1f, 1f), Filter(), out int r, out _));
            Assert.IsTrue(nav.IsValidPolyRef(r));
        }

        [TestMethod]
        public void Dispose_CanBeCalledTwice()
        {
            var helper = new FindPolysHelper(mesh, 64);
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

        // One quad polygon with no neighbours and no BV tree.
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