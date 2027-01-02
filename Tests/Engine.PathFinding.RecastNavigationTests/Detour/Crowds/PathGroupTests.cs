using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Crowds;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Crowds
{
    [TestClass()]
    public class PathGroupTests
    {
        public TestContext TestContext { get; set; }

        const float frame = 1f / 60f;
        static readonly float hZero = 0;
        static readonly float hOne = 5;
        static readonly float rDefault = 0.5f;

        static Triangle[] zeroPlaneTris;
        static Graph graph;
        static GraphAgentType agentDefault;

        static readonly Vector3 startA = new(-8, 0, -8);
        static readonly Vector3 target = new(8, 0, 8);

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            var pZero = GeometryUtil.CreateXZPlane(20, 20, hZero);
            zeroPlaneTris = GeometryUtil.ComputeTriangleList(pZero.Vertices, pZero.Indices);

            agentDefault = new GraphAgentType() { Radius = rDefault, Height = hOne * 0.5f };

            var settings = BuildSettings.CreateDefault();
            var input = new InputGeometry(() => { return zeroPlaneTris; });

            var pfDesc = new PathFinderDescription(settings, input, [agentDefault]);
            graph = pfDesc.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
        }

        static Mock<IGameTime> MockTime()
        {
            var m = new Mock<IGameTime>();
            m.SetupGet(g => g.ElapsedSeconds).Returns(frame);
            return m;
        }

        static PathGroup NewGroup(int maxAgents = 3)
        {
            return new PathGroup(graph, new(agentDefault, maxAgents));
        }

        static int Add(PathGroup group, Vector3 pos)
        {
            Assert.IsTrue(group.TryAddAgent(pos, out int agentId));

            return agentId;
        }

        static void Update(PathGroup group, int times = 10)
        {
            var time = MockTime();
            for (int i = 0; i < times; i++)
            {
                group.Update(time.Object);
            }
        }

        [TestMethod()]
        public void PathGroup_ConstructorNullGraphThrows()
        {
            Assert.Throws<ArgumentNullException>(() => new PathGroup(null, new(agentDefault, 3)));
        }

        [TestMethod()]
        public void PathGroup_RequestMove_AssignsRoute()
        {
            var group = NewGroup();
            Assert.AreEqual(1, Add(group, startA));

            group.RequestMove(target);

            Update(group);

            Assert.IsTrue(group.TryGetRoutePath(1, out var route, out int version));
            Assert.IsNotNull(route);
            Assert.IsGreaterThanOrEqualTo(1, version);
            Assert.IsTrue(group.IsMoving);
        }

        [TestMethod()]
        public void PathGroup_SingleAgentRequestMove_AssignsRoute()
        {
            var group = NewGroup();
            int id = Add(group, startA);
            Add(group, new Vector3(-7, 0, -8));

            group.RequestMove(id, target);

            Update(group);

            Assert.IsTrue(group.TryGetRoutePath(id, out _, out _));
            Assert.IsFalse(group.TryGetRoutePath(id + 1, out _, out _));
        }

        [TestMethod()]
        public void PathGroup_GroupRequestMove_KeepsFormationOffsets()
        {
            var group = NewGroup();
            int idA = Add(group, startA);
            var startBSeed = new Vector3(-7, 0, -8);
            int idB = Add(group, startBSeed);

            group.RequestMove(target);

            Update(group);

            // Each agent keeps its offset from the centroid, so their targets differ.
            Assert.IsTrue(group.TryGetRoute(idA, out Vector3 routeStartA, out StraightPath _, out Vector3 targetA));
            Assert.IsTrue(group.TryGetRoute(idB, out Vector3 routeStartB, out StraightPath _, out Vector3 targetB));
            Assert.AreNotEqual(targetA.XZ, targetB.XZ);

            // The route starts where the agent stood when the request was made.
            Assert.AreEqual(startA.XZ, routeStartA.XZ);
            Assert.AreEqual(startBSeed.XZ, routeStartB.XZ);
        }

        [TestMethod()]
        public void PathGroup_NotifyArrived_StopsGroup()
        {
            var group = NewGroup();
            int id = Add(group, startA);

            group.RequestMove(target);
            Update(group);

            Assert.IsTrue(group.IsMoving);

            group.NotifyArrived(id, target);

            Assert.IsFalse(group.IsMoving);
            Assert.IsTrue(group.TryGetPosition(id, out var pos));
            Assert.AreEqual(target.XZ, pos.XZ);
        }

        [TestMethod()]
        public void PathGroup_TryGetRoutePath_AfterArrivalReturnsFalse()
        {
            var group = NewGroup();
            int id = Add(group, startA);

            group.RequestMove(target);
            Update(group);

            Assert.IsTrue(group.TryGetRoutePath(id, out _, out _));

            group.NotifyArrived(id, target);

            Assert.IsFalse(group.TryGetRoutePath(id, out _, out _));
        }

        [TestMethod()]
        public void PathGroup_UpdateNoAgents()
        {
            var group = NewGroup();
            group.Update(MockTime().Object);
            Assert.IsEmpty(group.GetPositions());
            Assert.IsFalse(group.IsMoving);
        }

        [TestMethod()]
        public void PathGroup_RequestMoveWithoutUpdateDoesNotAssignRouteYet()
        {
            var group = NewGroup();
            int id = Add(group, startA);

            group.RequestMove(target);

            Assert.IsFalse(group.TryGetRoutePath(id, out _, out _));
        }

        [TestMethod()]
        public void PathGroup_AreasDisabledByDefault()
        {
            var group = NewGroup();
            // Seeded close to the target: with areas enabled this would be "inside".
            int id = Add(group, new Vector3(7, 0, 7));

            group.RequestMove(target);
            Update(group);

            Assert.IsTrue(group.IsMoving);
            Assert.IsFalse(group.IsInArriveArea(id));
            Assert.IsFalse(group.IsInSlowDownArea(id));
        }

        [TestMethod()]
        public void PathGroup_SetAreas_AgentInsideBothAreas()
        {
            var group = NewGroup();
            int id = Add(group, new Vector3(7, 0, 7));

            group.SetAreas(id, 2f, 5f);
            group.RequestMove(target);
            Update(group);

            // The agent stands ~1.4 units from its target: inside both areas.
            Assert.IsTrue(group.IsInArriveArea(id));
            Assert.IsTrue(group.IsInSlowDownArea(id));
        }

        [TestMethod()]
        public void PathGroup_SetAreas_SlowDownWiderThanArrive()
        {
            var group = NewGroup();
            int id = Add(group, new Vector3(7, 0, 7));

            group.SetAreas(id, 1f, 5f);
            group.RequestMove(target);
            Update(group);

            // ~1.4 units from the target: slow-down area only.
            Assert.IsFalse(group.IsInArriveArea(id));
            Assert.IsTrue(group.IsInSlowDownArea(id));
        }

        [TestMethod()]
        public void PathGroup_NotifyPosition_UpdatesAreaQueries()
        {
            var group = NewGroup();
            int id = Add(group, startA);

            group.SetAreas(id, 2f, 5f);
            group.RequestMove(target);
            Update(group);

            // Far from the target: outside both areas.
            Assert.IsFalse(group.IsInArriveArea(id));
            Assert.IsFalse(group.IsInSlowDownArea(id));

            group.NotifyPosition(id, new Vector3(7, 0, 7));

            Assert.IsTrue(group.IsInArriveArea(id));
            Assert.IsTrue(group.IsInSlowDownArea(id));
        }

        [TestMethod()]
        public void PathGroup_AreasInactiveAfterArrival()
        {
            var group = NewGroup();
            int id = Add(group, new Vector3(7, 0, 7));

            group.SetAreas(id, 2f, 5f);
            group.RequestMove(target);
            Update(group);

            Assert.IsTrue(group.IsInArriveArea(id));

            group.NotifyArrived(id, target);

            Assert.IsFalse(group.IsInArriveArea(id));
            Assert.IsFalse(group.IsInSlowDownArea(id));
        }

        [TestMethod()]
        public void PathGroup_SetAreas_UnknownAgentIgnored()
        {
            var group = NewGroup();
            int id = Add(group, startA);

            group.SetAreas(id + 100, 2f, 5f);

            Assert.IsFalse(group.TryGetAreas(id + 100, out _, out _));
            Assert.IsTrue(group.TryGetAreas(id, out float arriveRadius, out float slowDownRadius));
            Assert.AreEqual(0f, arriveRadius);
            Assert.AreEqual(0f, slowDownRadius);
        }

        [TestMethod()]
        public void PathGroup_ArrivedEvent_FiresWhenAllAgentsInsideAreas()
        {
            var group = NewGroup();
            int idA = Add(group, startA);
            int idB = Add(group, new Vector3(-7, 0, -8));
            group.SetAreas(idA, 2f, 5f);
            group.SetAreas(idB, 2f, 5f);

            int arrivedCount = 0;
            group.Arrived += (s, e) => arrivedCount++;

            group.RequestMove(target);
            Update(group);

            // Far from the targets: no arrival yet.
            Assert.AreEqual(0, arrivedCount);

            group.NotifyPosition(idA, new Vector3(7, 0, 7));
            group.NotifyPosition(idB, new Vector3(7.5f, 0, 7.5f));
            group.Update(MockTime().Object);

            Assert.AreEqual(1, arrivedCount);
        }

        [TestMethod()]
        public void PathGroup_ArrivedEvent_RequiresEveryAgentInside()
        {
            var group = NewGroup();
            int idA = Add(group, startA);
            int idB = Add(group, new Vector3(-7, 0, -8));
            group.SetAreas(idA, 2f, 5f);
            group.SetAreas(idB, 2f, 5f);

            int arrivedCount = 0;
            group.Arrived += (s, e) => arrivedCount++;

            group.RequestMove(target);
            Update(group);

            group.NotifyPosition(idA, new Vector3(7, 0, 7));    // inside
            group.NotifyPosition(idB, new Vector3(-7, 0, -8));  // far
            group.Update(MockTime().Object);

            Assert.AreEqual(0, arrivedCount);
        }

        [TestMethod()]
        public void PathGroup_ArrivedEvent_DoesNotFireWithoutAreas()
        {
            var group = NewGroup();
            int id = Add(group, startA);

            int arrivedCount = 0;
            group.Arrived += (s, e) => arrivedCount++;

            group.RequestMove(target);
            Update(group);

            group.NotifyPosition(id, new Vector3(7, 0, 7));
            group.Update(MockTime().Object);

            Assert.AreEqual(0, arrivedCount);
        }

        [TestMethod()]
        public void PathGroup_ArrivedEvent_FiresOncePerMoveCycle()
        {
            var group = NewGroup();
            int id = Add(group, startA);
            group.SetAreas(id, 2f, 5f);

            int arrivedCount = 0;
            group.Arrived += (s, e) => arrivedCount++;

            group.RequestMove(target);
            Update(group);
            group.NotifyPosition(id, new Vector3(7, 0, 7));
            group.Update(MockTime().Object);
            Assert.AreEqual(1, arrivedCount);

            // Leaving and re-entering the area does not re-fire within the cycle.
            group.NotifyPosition(id, startA);
            group.Update(MockTime().Object);
            group.NotifyPosition(id, new Vector3(7, 0, 7));
            group.Update(MockTime().Object);
            Assert.AreEqual(1, arrivedCount);

            // A new move request re-arms the event.
            group.RequestMove(target);
            Update(group);
            group.NotifyPosition(id, new Vector3(7, 0, 7));
            group.Update(MockTime().Object);
            Assert.AreEqual(2, arrivedCount);
        }

        [TestMethod()]
        public void PathGroup_StoppedEvent_FiresWhenAllAgentsComeToRest()
        {
            var group = NewGroup();
            int idA = Add(group, startA);
            int idB = Add(group, new Vector3(-7, 0, -8));

            int stoppedCount = 0;
            group.Stopped += (s, e) => stoppedCount++;

            // Nothing moved yet: the event waits for actual movement.
            group.Update(MockTime().Object);
            Assert.AreEqual(0, stoppedCount);

            group.RequestMove(target);
            Update(group);

            // Moving agents: no rest.
            group.NotifyPosition(idA, new Vector3(-6, 0, -7));
            group.Update(MockTime().Object);
            Assert.AreEqual(0, stoppedCount);

            group.NotifyPosition(idB, new Vector3(-6.5f, 0, -7.5f));
            group.Update(MockTime().Object);
            Assert.AreEqual(0, stoppedCount);

            // Both hold still but have not arrived: rest alone does not complete the cycle.
            group.Update(MockTime().Object);
            Assert.AreEqual(0, stoppedCount);

            // Arrivals complete the cycle: both at rest now fires Stopped. Report the
            // current positions: NotifyArrived updates the agent position, so reporting
            // a distant point would look like fresh movement.
            group.NotifyArrived(idA, new Vector3(-6, 0, -7));
            group.NotifyArrived(idB, new Vector3(-6.5f, 0, -7.5f));
            group.Update(MockTime().Object);
            Assert.AreEqual(1, stoppedCount);

            // A new move request re-arms the event; coming to rest again fires it again.
            group.RequestMove(target);
            group.NotifyPosition(idA, new Vector3(-4, 0, -5));
            group.Update(MockTime().Object);
            Assert.AreEqual(1, stoppedCount);
            group.NotifyArrived(idA, new Vector3(-4, 0, -5));
            group.NotifyArrived(idB, new Vector3(-6.5f, 0, -7.5f));
            group.Update(MockTime().Object);
            Assert.AreEqual(2, stoppedCount);
        }

        [TestMethod()]
        public void PathGroup_StoppedEvent_WaitsForLastAgentArrival()
        {
            var group = NewGroup();
            int idA = Add(group, startA);
            int idB = Add(group, new Vector3(-7, 0, -8));
            group.SetAreas(idA, 2f, 5f);
            group.SetAreas(idB, 2f, 5f);

            int stoppedCount = 0;
            group.Stopped += (s, e) => stoppedCount++;

            group.RequestMove(target);
            Update(group);

            // idA moves into its area and arrives; idB stays put (e.g. waiting for its
            // route or braking to turn in place): stillness alone must not fire Stopped.
            group.NotifyPosition(idA, new Vector3(7, 0, 7));
            group.Update(MockTime().Object);
            group.NotifyArrived(idA, new Vector3(7, 0, 7));
            group.Update(MockTime().Object);
            Assert.AreEqual(0, stoppedCount);

            // idB moves and arrives too: now the cycle completes and both are at rest.
            group.NotifyPosition(idB, new Vector3(-6.5f, 0, -7.5f));
            group.Update(MockTime().Object);
            group.NotifyArrived(idB, new Vector3(-6.5f, 0, -7.5f));
            group.Update(MockTime().Object);
            Assert.AreEqual(1, stoppedCount);
        }

        [TestMethod()]
        public void PathGroup_RerouteAfterPartialMove_StartsFromLivePosition()
        {
            var group = NewGroup();
            int id = Add(group, startA);

            // First move: request and compute the route.
            group.RequestMove(target);
            Update(group);

            // Move the agent partway without reporting an arrival. The corridor origin
            // is only synced on arrival, so it is stale at this point.
            var mid = new Vector3(0, 0, 0);
            group.NotifyPosition(id, mid);

            // A new move request must start the route from the live position.
            group.RequestMove(target);
            Update(group);

            Assert.IsTrue(group.TryGetRoute(id, out var start, out StraightPath _, out _));
            Assert.IsLessThan(1f, Vector3.Distance(start, mid), "route must start from the live position");
            Assert.IsGreaterThan(5f, Vector3.Distance(start, startA), "route must not start from the stale origin");
        }
    }
}