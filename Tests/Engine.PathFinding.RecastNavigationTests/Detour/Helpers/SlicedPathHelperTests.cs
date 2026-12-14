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
    public sealed class SlicedPathHelperTests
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

        private static PathPoint Point(Vector3 pos)
        {
            using var query = new NavMeshQuery(mesh, 64);
            Assert.AreEqual(Status.DT_SUCCESS, query.FindNearestPoly(pos, new Vector3(1f, 1f, 1f), Filter(), out int r, out _));
            return new PathPoint(r, pos);
        }

        [TestMethod]
        public void Constructor_NullMesh_Throws()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new SlicedPathHelper(null, 64));
        }

        [TestMethod]
        public void InitSlicedFindPath_InvalidParameters_Fails()
        {
            using var helper = new SlicedPathHelper(mesh, 64);
            var start = Point(new Vector3(-5f, 0f, -5f));

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.InitSlicedFindPath(null, start, start));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.InitSlicedFindPath(Filter(), new PathPoint(0, Vector3.Zero), start));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.InitSlicedFindPath(Filter(), start, new PathPoint(0, Vector3.Zero)));
        }

        [TestMethod]
        public void InitSlicedFindPath_SamePolygon_Succeeds()
        {
            using var helper = new SlicedPathHelper(mesh, 64);
            var start = Point(new Vector3(-5f, 0f, -5f));

            Assert.AreEqual(Status.DT_SUCCESS, helper.InitSlicedFindPath(Filter(), start, start));
            Assert.AreEqual(Status.DT_SUCCESS, helper.UpdateSlicedFindPath(20, out int done));
            Assert.AreEqual(0, done);
        }

        [TestMethod]
        public void UpdateSlicedFindPath_ReachesGoal()
        {
            using var helper = new SlicedPathHelper(mesh, 64);
            var centers = GroundCenters();
            var start = Point(centers[0]);
            var end = Point(centers[1]);

            Assert.AreEqual(Status.DT_IN_PROGRESS, helper.InitSlicedFindPath(Filter(), start, end));

            int iterations = 0;
            Status status;
            do
            {
                status = helper.UpdateSlicedFindPath(20, out int done);
                iterations += done;
            }
            while (status.HasFlag(Status.DT_IN_PROGRESS) && iterations < 1000);

            Assert.AreEqual(Status.DT_SUCCESS, status);
            Assert.IsGreaterThanOrEqualTo(1, iterations);

            Assert.AreEqual(Status.DT_SUCCESS, helper.FinalizeSlicedFindPath(64, out SimplePath path));
            Assert.IsGreaterThanOrEqualTo(1, path.Count);
            Assert.AreEqual(start.Reference, path.GetPath()[0]);
        }

        [TestMethod]
        public void FinalizeSlicedFindPath_InvalidCapacity_Fails()
        {
            using var helper = new SlicedPathHelper(mesh, 64);
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FinalizeSlicedFindPath(0, out _));
        }

        [TestMethod]
        public void FinalizeSlicedFindPathPartial_ReturnsPartialPath()
        {
            using var helper = new SlicedPathHelper(mesh, 64);
            var centers = GroundCenters();
            var start = Point(centers[0]);
            var end = Point(centers[1]);

            Assert.AreEqual(Status.DT_IN_PROGRESS, helper.InitSlicedFindPath(Filter(), start, end));
            helper.UpdateSlicedFindPath(5, out _);

            Assert.AreEqual(Status.DT_SUCCESS, helper.FinalizeSlicedFindPathPartial(64, [start.Reference], out SimplePath path));
            Assert.IsGreaterThanOrEqualTo(1, path.Count);
            Assert.AreEqual(start.Reference, path.GetPath()[0]);
        }

        [TestMethod]
        public void FinalizeSlicedFindPathPartial_InvalidParameters_Fails()
        {
            using var helper = new SlicedPathHelper(mesh, 64);
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FinalizeSlicedFindPathPartial(64, [], out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FinalizeSlicedFindPathPartial(0, [1], out _));
        }

        [TestMethod]
        public void Dispose_CanBeCalledTwice()
        {
            var helper = new SlicedPathHelper(mesh, 64);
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