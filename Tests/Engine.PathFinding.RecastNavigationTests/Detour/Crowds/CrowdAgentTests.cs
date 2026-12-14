using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Crowds;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Crowds
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class CrowdAgentTests
    {
        public TestContext TestContext { get; set; }

        static readonly float rDefault = 0.5f;
        static readonly float hOne = 5;

        static Triangle[] zeroPlaneTris;
        static Graph graph;
        static GraphAgentType agentDefault;
        static NavMesh mesh;
        static IGraphQueryFilter filter;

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

        static CrowdAgent NewAgent() => new(CrowdAgentSettings.FromAgent(agentDefault));

        [TestMethod()]
        public void RequestMoveTarget_Valid()
        {
            var agent = NewAgent();
            var (poly, pos) = Resolve(NewQuery(), new Vector3(-8, 0, -8));

            Assert.IsTrue(agent.RequestMoveTarget(poly, pos));
            Assert.AreEqual(MoveRequestState.DT_CROWDAGENT_TARGET_REQUESTING, agent.TargetState);
            Assert.AreEqual(poly, agent.TargetRef);
        }

        [TestMethod()]
        public void RequestMoveTarget_InvalidPoly()
        {
            var agent = NewAgent();
            Assert.IsFalse(agent.RequestMoveTarget(0, Vector3.Zero));
        }

        [TestMethod()]
        public void RequestMoveVelocity()
        {
            var agent = NewAgent();
            Assert.IsTrue(agent.RequestMoveVelocity(new Vector3(1, 0, 1)));
            Assert.AreEqual(MoveRequestState.DT_CROWDAGENT_TARGET_VELOCITY, agent.TargetState);
            Assert.AreEqual(0, agent.TargetRef);
        }

        [TestMethod()]
        public void RequestMoveTargetReplan_Valid()
        {
            var agent = NewAgent();
            var (poly, pos) = Resolve(NewQuery(), new Vector3(-8, 0, -8));

            Assert.IsTrue(agent.RequestMoveTargetReplan(poly, pos));
            Assert.IsTrue(agent.TargetReplan);
            Assert.AreEqual(MoveRequestState.DT_CROWDAGENT_TARGET_REQUESTING, agent.TargetState);
        }

        [TestMethod()]
        public void RequestMoveTargetReplan_InvalidPoly()
        {
            var agent = NewAgent();
            Assert.IsTrue(agent.RequestMoveTargetReplan(0, Vector3.Zero));
            Assert.AreEqual(MoveRequestState.DT_CROWDAGENT_TARGET_FAILED, agent.TargetState);
        }

        [TestMethod()]
        public void ResetMoveTarget()
        {
            var agent = NewAgent();
            var (poly, pos) = Resolve(NewQuery(), new Vector3(-8, 0, -8));
            agent.RequestMoveTarget(poly, pos);

            Assert.IsTrue(agent.ResetMoveTarget());
            Assert.AreEqual(MoveRequestState.DT_CROWDAGENT_TARGET_NONE, agent.TargetState);
            Assert.AreEqual(0, agent.TargetRef);
            Assert.AreEqual(Vector3.Zero, agent.DVel);
        }

        [TestMethod()]
        public void UpdateSettings()
        {
            var agent = NewAgent();
            var settings = CrowdAgentSettings.FromAgent(agentDefault);
            settings.MaxSpeed = 3f;

            agent.UpdateSettings(settings);
            Assert.AreEqual(3f, agent.Settings.MaxSpeed);
        }

        [TestMethod()]
        public void Integrate_MovesAgent()
        {
            var agent = NewAgent();
            var (poly, pos) = Resolve(NewQuery(), new Vector3(-8, 0, -8));
            agent.Initialize(poly, pos, 16);

            agent.NVel = new Vector3(1, 0, 0);
            agent.Vel = Vector3.Zero;
            agent.Integrate(1f);

            Assert.AreNotEqual(pos.X, agent.NPos.X);
        }

        [TestMethod()]
        public void Integrate_ZeroVelocity()
        {
            var agent = NewAgent();
            var (poly, pos) = Resolve(NewQuery(), new Vector3(-8, 0, -8));
            agent.Initialize(poly, pos, 16);

            agent.NVel = Vector3.Zero;
            agent.Vel = Vector3.Zero;
            agent.Integrate(1f);

            Assert.AreEqual(Vector3.Zero, agent.Vel);
        }

        [TestMethod()]
        public void OverOffmeshConnection_EmptyCorners()
        {
            var agent = NewAgent();
            Assert.IsFalse(agent.OverOffmeshConnection(1f));
        }

        [TestMethod()]
        public void SetOverOffmeshConnection()
        {
            var agent = NewAgent();
            agent.SetOverOffmeshConnection();

            Assert.AreEqual(CrowdAgentState.DT_CROWDAGENT_STATE_OFFMESH, agent.State);
            Assert.AreEqual(0, agent.Corners.Count);
        }

        [TestMethod()]
        public void UpdateNeighbours_FindsNearbyAgent()
        {
            var settings = CrowdAgentSettings.FromAgent(agentDefault);
            var a1 = new CrowdAgent(settings);
            var a2 = new CrowdAgent(settings);

            var (poly, pos) = Resolve(NewQuery(), new Vector3(-8, 0, -8));
            a1.Initialize(poly, pos, 16);
            a1.NPos = pos;
            a2.Initialize(poly, pos, 16);
            a2.NPos = pos;

            var grid = new ProximityGrid<CrowdAgent>(1000, settings.Radius * 3);
            grid.AddItem(a1, a1.NPos, settings.Radius);
            grid.AddItem(a2, a2.NPos, settings.Radius);

            a1.UpdateNeighbours(grid);
            Assert.HasCount(1, a1.GetNeighbours().ToList());
        }

        [TestMethod()]
        public void FindNextCorner_EmptyCorridor()
        {
            var agent = NewAgent();
            var q = NewQuery();
            var (poly, pos) = Resolve(q, new Vector3(-8, 0, -8));
            agent.Initialize(poly, pos, 16);

            var debug = new CrowdAgentDebugInfo(8);
            agent.FindNextCorner(q, filter, debug);

            Assert.AreEqual(0, agent.Corners.Count);
        }
    }
}