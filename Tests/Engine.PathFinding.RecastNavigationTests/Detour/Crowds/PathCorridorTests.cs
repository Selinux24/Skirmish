using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Crowds;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Crowds
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class PathCorridorTests
    {
        public TestContext TestContext { get; set; }

        static readonly float rDefault = 0.5f;
        static readonly float hOne = 5;

        static Triangle[] zeroPlaneTris;
        static Graph graph;
        static GraphAgentType agentDefault;
        static NavMesh mesh;
        static IGraphQueryFilter filter;

        static readonly Vector3 startA = new(-8f, 0f, -8f);
        static readonly Vector3 target = new(8f, 0f, 8f);

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            var pZero = GeometryUtil.CreateXZPlane(20, 20, 0);
            zeroPlaneTris = GeometryUtil.ComputeTriangleList(pZero.Vertices, pZero.Indices);

            agentDefault = new GraphAgentType() { Radius = rDefault, Height = hOne * 0.5f };

            var settings = BuildSettings.CreateDefault();
            var input = new InputGeometry(() => { return zeroPlaneTris; });

            var pfDesc = new PathFinderDescription(settings, input, [agentDefault]);
            graph = pfDesc.BuildAsync().GetAwaiter().GetResult() as Graph;

            mesh = graph.CreateAgentQuery(agentDefault).GetAttachedNavMesh();
            filter = new BasicQueryFilter();
        }

        static NavMeshQuery NewQuery() => new(mesh, 64);

        static (int poly, Vector3 pos) Resolve(NavMeshQuery q, Vector3 p)
        {
            Status s = q.FindNearestPoly(p, new Vector3(1, 1, 1), filter, out int poly, out var pos);
            Assert.AreEqual(Status.DT_SUCCESS, s);
            return (poly, pos);
        }

        static SimplePath BuildPath(Vector3 from, Vector3 to)
        {
            var q = NewQuery();
            var (sp, spos) = Resolve(q, from);
            var (ep, epos) = Resolve(q, to);

            q.InitSlicedFindPath(filter, new PathPoint(sp, spos), new PathPoint(ep, epos));
            q.UpdateSlicedFindPath(200, out _);
            Status s = q.FinalizeSlicedFindPath(256, out SimplePath res);

            Assert.AreEqual(Status.DT_SUCCESS, s);
            return res;
        }

        [TestMethod()]
        public void Init_ResetsAndGetters()
        {
            var c = new PathCorridor();
            Assert.IsTrue(c.Init(16));

            var (poly, pos) = Resolve(NewQuery(), startA);
            c.Reset(poly, pos);

            Assert.AreEqual(poly, c.GetFirstPoly());
            Assert.AreEqual(poly, c.GetLastPoly());
            Assert.AreEqual(1, c.GetPathCount());
            Assert.HasCount(1, c.GetPath());
            Assert.AreEqual(pos.XZ, c.GetPos().XZ);
            Assert.AreEqual(pos.XZ, c.GetTarget().XZ);
        }

        [TestMethod()]
        public void SetCorridor_StoredPathAndTarget()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            var path = BuildPath(startA, target);
            var (_, epos) = Resolve(NewQuery(), target);

            c.Reset(sp, spos);
            c.SetCorridor(epos, path);

            Assert.AreEqual(path.End, c.GetLastPoly());
            Assert.AreEqual(path.Start, c.GetFirstPoly());
            Assert.AreEqual(path.Count, c.GetPathCount());
            Assert.AreEqual(epos.XZ, c.GetTarget().XZ);
        }

        [TestMethod()]
        public void FindCorners_ReturnsCorners()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            var path = BuildPath(startA, target);
            var (_, epos) = Resolve(NewQuery(), target);

            c.Reset(sp, spos);
            c.SetCorridor(epos, path);

            var corners = c.FindCorners(NewQuery(), 8);
            Assert.IsGreaterThan(0, corners.Count);
        }

        [TestMethod()]
        public void OptimizePathVisibility_TooClose_NoOp()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            c.Reset(sp, spos);

            // Target equals current position -> early return branch.
            c.OptimizePathVisibility(mesh, filter, spos, 10f);
            Assert.AreEqual(spos.XZ, c.GetPos().XZ);
        }

        [TestMethod()]
        public void OptimizePathVisibility_Raycast()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            var path = BuildPath(startA, target);
            var (_, epos) = Resolve(NewQuery(), target);

            c.Reset(sp, spos);
            c.SetCorridor(epos, path);

            c.OptimizePathVisibility(mesh, filter, target, 30f);
            Assert.IsGreaterThan(0, c.GetPathCount());
        }

        [TestMethod()]
        public void OptimizePathTopology_ShortPath_ReturnsFalse()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            c.Reset(sp, spos);

            // Path count < 3 -> false branch.
            Assert.IsFalse(c.OptimizePathTopology(NewQuery(), filter));
        }

        [TestMethod()]
        public void OptimizePathTopology_LongPath()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            var path = BuildPath(startA, target);
            var (_, epos) = Resolve(NewQuery(), target);

            c.Reset(sp, spos);
            c.SetCorridor(epos, path);

            // Exercises the sliced partial replan path (result may be true or false).
            c.OptimizePathTopology(NewQuery(), filter);
            Assert.IsGreaterThan(0, c.GetPathCount());
        }

        [TestMethod()]
        public void IsValid_ValidPath_True()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            var path = BuildPath(startA, target);
            var (_, epos) = Resolve(NewQuery(), target);

            c.Reset(sp, spos);
            c.SetCorridor(epos, path);

            Assert.IsTrue(c.IsValid(NewQuery(), filter, 10));
        }

        [TestMethod()]
        public void IsValid_InvalidRef_False()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            c.Reset(sp, spos);
            // Force an invalid poly reference into the corridor.
            var badPath = new SimplePath(1);
            badPath.StartPath(999999);
            c.SetCorridor(spos, badPath);

            Assert.IsFalse(c.IsValid(NewQuery(), filter, 10));
        }

        [TestMethod()]
        public void TrimInvalidPath_AllValid_True()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            var path = BuildPath(startA, target);
            var (_, epos) = Resolve(NewQuery(), target);

            c.Reset(sp, spos);
            c.SetCorridor(epos, path);

            Assert.IsTrue(c.TrimInvalidPath(NewQuery(), filter, sp, spos));
        }

        [TestMethod()]
        public void FixPathStart_UpdatesPosition()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            var (ep, epos) = Resolve(NewQuery(), target);
            c.Reset(sp, spos);

            Assert.IsTrue(c.FixPathStart(ep, epos));
            Assert.AreEqual(epos.XZ, c.GetPos().XZ);
            Assert.AreEqual(ep, c.GetFirstPoly());
        }

        [TestMethod()]
        public void MovePosition_EmptyPath_False()
        {
            var c = new PathCorridor();
            c.Init(16);
            // Empty corridor (no path) -> Count <= 0 false branch.
            Assert.IsFalse(c.MovePosition(NewQuery(), filter, target));
            Assert.IsFalse(c.MoveTargetPosition(NewQuery(), filter, target));
        }

        [TestMethod()]
        public void MovePosition_MovesAlongSurface()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            var path = BuildPath(startA, target);
            var (_, epos) = Resolve(NewQuery(), target);

            c.Reset(sp, spos);
            c.SetCorridor(epos, path);

            var moved = c.MovePosition(NewQuery(), filter, new Vector3(-7f, 0f, -7f));
            Assert.IsTrue(moved);
        }

        [TestMethod()]
        public void MoveTargetPosition_MovesAlongSurface()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            var path = BuildPath(startA, target);
            var (_, epos) = Resolve(NewQuery(), target);

            c.Reset(sp, spos);
            c.SetCorridor(epos, path);

            var moved = c.MoveTargetPosition(NewQuery(), filter, new Vector3(7f, 0f, 7f));
            Assert.IsTrue(moved);
        }

        [TestMethod()]
        public void MoveOverOffmeshConnection_RefNotInPath_False()
        {
            var c = new PathCorridor();
            c.Init(16);

            var (sp, spos) = Resolve(NewQuery(), startA);
            var path = BuildPath(startA, target);
            var (_, epos) = Resolve(NewQuery(), target);

            c.Reset(sp, spos);
            c.SetCorridor(epos, path);

            // A ref not present in the path -> npos == Count -> false branch.
            Assert.IsFalse(c.MoveOverOffmeshConnection(NewQuery(), 999999, new int[2], out _, out _));
        }
    }
}