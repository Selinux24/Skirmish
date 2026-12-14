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
    public sealed class RandomPointAroundCircleHelperTests
    {
        private static NavMesh mesh;

        [ClassInitialize]
        public static void BuildMesh(TestContext _)
        {
            var settings = BuildSettings.CreateDefault();
            settings.BuildMode = BuildModes.Solo;

            // Two touching boxes form an L shaped walkable area.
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

        private static BasicQueryFilter RejectAll()
        {
            var filter = new BasicQueryFilter();
            filter.SetIncludeFlags(0);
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
            Assert.ThrowsExactly<ArgumentNullException>(() => new RandomPointAroundCircleHelper(null, 64));
        }

        [TestMethod]
        public void FindRandomPointAroundCircle_InvalidParameters_Fails()
        {
            using var helper = new RandomPointAroundCircleHelper(mesh, 64);
            int startRef = ResolveRef(new Vector3(-5f, 0f, -5f));
            var pos = new Vector3(-5f, 0f, -5f);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindRandomPointAroundCircle(0, pos, 4f, Filter(), out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindRandomPointAroundCircle(startRef, new Vector3(float.PositiveInfinity, 0, 0), 4f, Filter(), out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindRandomPointAroundCircle(startRef, pos, -1f, Filter(), out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindRandomPointAroundCircle(startRef, pos, float.NaN, Filter(), out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindRandomPointAroundCircle(startRef, pos, 4f, null, out _, out _));
        }

        [TestMethod]
        public void FindRandomPointAroundCircle_FilterRejectsStart_Fails()
        {
            using var helper = new RandomPointAroundCircleHelper(mesh, 64);
            int startRef = ResolveRef(new Vector3(-5f, 0f, -5f));

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindRandomPointAroundCircle(startRef, new Vector3(-5f, 0f, -5f), 4f, RejectAll(), out _, out _));
        }

        [TestMethod]
        public void FindRandomPointAroundCircle_ReturnsPointOnMesh()
        {
            using var helper = new RandomPointAroundCircleHelper(mesh, 64);
            var pos = new Vector3(-5f, 0f, -5f);
            int startRef = ResolveRef(pos);

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindRandomPointAroundCircle(startRef, pos, 6f, Filter(), out int r, out Vector3 pt));
            Assert.IsTrue(mesh.IsValidPolyRef(r));
            Assert.IsFalse(pt.IsInfinity);
        }

        [TestMethod]
        public void Dispose_CanBeCalledTwice()
        {
            var helper = new RandomPointAroundCircleHelper(mesh, 64);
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