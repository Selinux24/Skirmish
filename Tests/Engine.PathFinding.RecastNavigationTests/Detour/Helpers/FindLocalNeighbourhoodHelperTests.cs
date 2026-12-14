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
    public sealed class FindLocalNeighbourhoodHelperTests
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
            Assert.ThrowsExactly<ArgumentNullException>(() => new FindLocalNeighbourhoodHelper(null));
        }

        [TestMethod]
        public void FindLocalNeighbourhood_InvalidParameters_Fails()
        {
            using var helper = new FindLocalNeighbourhoodHelper(mesh);
            int startRef = ResolveRef(new Vector3(-5f, 0f, -5f));
            var pos = new Vector3(-5f, 0f, -5f);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindLocalNeighbourhood(0, pos, 3f, Filter(), 16, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindLocalNeighbourhood(startRef, new Vector3(float.PositiveInfinity, 0, 0), 3f, Filter(), 16, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindLocalNeighbourhood(startRef, pos, -1f, Filter(), 16, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, helper.FindLocalNeighbourhood(startRef, pos, 3f, null, 16, out _));
        }

        [TestMethod]
        public void FindLocalNeighbourhood_ReturnsPolygons()
        {
            using var helper = new FindLocalNeighbourhoodHelper(mesh);
            var pos = new Vector3(0f, 0f, 0f);
            int startRef = ResolveRef(pos);

            Assert.AreEqual(Status.DT_SUCCESS, helper.FindLocalNeighbourhood(startRef, pos, 8f, Filter(), 32, out PolyRefs result));
            Assert.IsGreaterThanOrEqualTo(1, result.Count);
            Assert.IsTrue(mesh.IsValidPolyRef(result.GetReference(0)));
        }

        [TestMethod]
        public void FindLocalNeighbourhood_BufferTooSmall()
        {
            using var helper = new FindLocalNeighbourhoodHelper(mesh);
            var pos = new Vector3(0f, 0f, 0f);
            int startRef = ResolveRef(pos);

            // A single slot cannot hold the start polygon plus its neighbours.
            Status status = helper.FindLocalNeighbourhood(startRef, pos, 8f, Filter(), 1, out PolyRefs result);
            Assert.IsTrue(status.HasFlag(Status.DT_BUFFER_TOO_SMALL));
            Assert.IsGreaterThanOrEqualTo(1, result.Count);
        }

        [TestMethod]
        public void Dispose_CanBeCalledTwice()
        {
            var helper = new FindLocalNeighbourhoodHelper(mesh);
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