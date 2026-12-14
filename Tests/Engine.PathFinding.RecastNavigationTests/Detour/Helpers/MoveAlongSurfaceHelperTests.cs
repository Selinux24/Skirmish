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
    public sealed class MoveAlongSurfaceHelperTests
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
            Assert.ThrowsExactly<ArgumentNullException>(() => new MoveAlongSurfaceHelper(null));
        }

        [TestMethod]
        public void MoveAlongSurface_InvalidParameters_Fails()
        {
            using var helper = new MoveAlongSurfaceHelper(mesh);
            int startRef = ResolveRef(new Vector3(-5f, 0f, -5f));
            var pos = new Vector3(-5f, 0f, -5f);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.MoveAlongSurface(0, pos, pos, Filter(), 32, out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.MoveAlongSurface(startRef, new Vector3(float.PositiveInfinity, 0, 0), pos, Filter(), 32, out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.MoveAlongSurface(startRef, pos, new Vector3(float.PositiveInfinity, 0, 0), Filter(), 32, out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.MoveAlongSurface(startRef, pos, pos, null, 32, out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.MoveAlongSurface(startRef, pos, pos, Filter(), 0, out _, out var emptyVisited));
            Assert.IsNull(emptyVisited);
        }

        [TestMethod]
        public void MoveAlongSurface_EndInsideStartPoly_Succeeds()
        {
            using var helper = new MoveAlongSurfaceHelper(mesh);
            var pos = new Vector3(-5f, 0f, -5f);
            int startRef = ResolveRef(pos);

            // Moving to a point inside the starting polygon stops immediately.
            Assert.AreEqual(Status.DT_SUCCESS, helper.MoveAlongSurface(startRef, pos, pos, Filter(), 32, out Vector3 result, out SimplePath visited));
            Assert.AreEqual(pos, result);
            Assert.AreEqual(1, visited.Count);
            Assert.AreEqual(startRef, visited.GetPath()[0]);
        }

        [TestMethod]
        public void MoveAlongSurface_AcrossPolygons_Succeeds()
        {
            using var helper = new MoveAlongSurfaceHelper(mesh);
            var start = new Vector3(-5f, 0f, -5f);
            var end = new Vector3(5f, 0f, 5f);
            int startRef = ResolveRef(start);

            Assert.AreEqual(Status.DT_SUCCESS, helper.MoveAlongSurface(startRef, start, end, Filter(), 32, out Vector3 result, out SimplePath visited));
            Assert.IsFalse(result.IsInfinity);
            Assert.IsGreaterThanOrEqualTo(1, visited.Count);
        }

        [TestMethod]
        public void MoveAlongSurface_BufferTooSmall()
        {
            using var helper = new MoveAlongSurfaceHelper(mesh);
            var start = new Vector3(-5f, 0f, -5f);
            var end = new Vector3(5f, 0f, 5f);
            int startRef = ResolveRef(start);

            // A single visited slot cannot hold a multi polygon move.
            Status status = helper.MoveAlongSurface(startRef, start, end, Filter(), 1, out _, out SimplePath visited);
            Assert.IsTrue(status.HasFlag(Status.DT_BUFFER_TOO_SMALL));
        }

        [TestMethod]
        public void Dispose_CanBeCalledTwice()
        {
            var helper = new MoveAlongSurfaceHelper(mesh);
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