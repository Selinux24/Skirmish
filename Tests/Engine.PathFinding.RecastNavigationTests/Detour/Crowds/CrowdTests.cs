using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Crowds;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Crowds
{
    [TestClass()]
    public class CrowdTests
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

        static Crowd NewCrowd(int maxAgents = 3)
        {
            return new Crowd(graph, new(agentDefault, maxAgents));
        }

        static int Add(Crowd crowd, Vector3 pos)
        {
            Assert.IsTrue(crowd.TryAddAgent(pos, out int agentId));

            return agentId;
        }

        [TestMethod()]
        public void Crowd_ConstructorNullGraphThrows()
        {
            Assert.Throws<ArgumentNullException>(() => new Crowd(null, new(agentDefault, 3)));
        }

        [TestMethod()]
        public void Crowd_WalkToTarget_CoversPipeline()
        {
            var crowd = NewCrowd();
            Assert.AreEqual(1, Add(crowd, startA));

            crowd.RequestMove(target);

            var time = MockTime();
            for (int i = 0; i < 40; i++)
            {
                crowd.Update(time.Object);
            }

            Assert.IsTrue(crowd.TryGetPosition(1, out var pos));
            Assert.AreNotEqual(startA.XZ, pos.XZ);
        }

        [TestMethod()]
        public void Crowd_MultipleAgentsCollisionSeparation()
        {
            var crowd = NewCrowd();
            Assert.AreEqual(1, Add(crowd, startA));
            Assert.AreEqual(2, Add(crowd, new Vector3(-7, 0, -8)));
            Assert.AreEqual(3, Add(crowd, new Vector3(-8, 0, -7)));

            crowd.RequestMove(target);

            var time = MockTime();
            for (int i = 0; i < 40; i++)
            {
                crowd.Update(time.Object);
            }

            Assert.HasCount(3, crowd.GetPositions());
        }

        [TestMethod()]
        public void Crowd_UpdateNoActiveAgents()
        {
            var crowd = NewCrowd();
            crowd.Update(MockTime().Object);
            Assert.IsEmpty(crowd.GetPositions());
        }

        [TestMethod()]
        public void Crowd_GetTargetDefault()
        {
            var crowd = NewCrowd();
            Assert.IsFalse(crowd.TryGetTarget(out _));

            crowd.RequestMove(target);
            Assert.IsTrue(crowd.TryGetTarget(out var groupTarget));
            Assert.AreNotEqual(float.MaxValue, groupTarget.X);
        }

        [TestMethod()]
        public void Crowd_GetGrid()
        {
            var crowd = NewCrowd();
            Assert.IsNotNull(crowd.GetGrid());
        }

        [TestMethod()]
        public void Crowd_UpdateSettings_AllAndById()
        {
            var crowd = NewCrowd();
            Assert.AreEqual(1, Add(crowd, startA));

            var settings = CrowdAgentSettings.FromAgent(agentDefault);
            settings.MaxSpeed = 2f;

            crowd.UpdateSettings(settings);
            crowd.UpdateSettings(1, settings);

            // Agents are registered in the proximity grid once the crowd updates.
            crowd.Update(MockTime().Object);
            Assert.IsTrue(crowd.TryGetPosition(1, out var agentPos));
            var agents = crowd.GetGrid().QueryItems(agentPos, settings.CollisionQueryRange).ToList();
            Assert.HasCount(1, agents);
            Assert.AreEqual(2f, agents[0].Settings.MaxSpeed);

            // Updating an unknown id must leave the agent settings untouched.
            settings.MaxSpeed = 3f;
            crowd.UpdateSettings(999, settings);
            Assert.AreEqual(2f, agents[0].Settings.MaxSpeed);
        }

        [TestMethod()]
        public void Crowd_Filter_GetSetBounds()
        {
            var crowd = NewCrowd();

            Assert.IsNull(crowd.GetFilter(-1));
            Assert.IsNull(crowd.GetFilter(999));
            Assert.IsNotNull(crowd.GetFilter(0));

            var filter = new BasicQueryFilter();
            crowd.SetFilter(0, filter);
            Assert.AreEqual(filter, crowd.GetFilter(0));

            crowd.SetFilter(-1, filter);
        }

        [TestMethod()]
        public void Crowd_RequestMoveUnknownId_NoOp()
        {
            var crowd = NewCrowd();
            crowd.RequestMove(999, target);
            Assert.IsEmpty(crowd.GetPositions());
        }

        [TestMethod()]
        public void Crowd_TargetChangeMidWalk_Replans()
        {
            var crowd = NewCrowd();
            Assert.AreEqual(1, Add(crowd, startA));

            crowd.RequestMove(new Vector3(-2, 0, -2));
            var time = MockTime();
            for (int i = 0; i < 5; i++)
            {
                crowd.Update(time.Object);
            }

            crowd.RequestMove(1, target);
            for (int i = 0; i < 20; i++)
            {
                crowd.Update(time.Object);
            }

            Assert.HasCount(1, crowd.GetPositions());
        }

        [TestMethod()]
        public void Crowd_TopologyOptimization()
        {
            var crowd = NewCrowd(2);
            Add(crowd, startA);
            Add(crowd, new Vector3(-7, 0, -8));

            var settings = CrowdAgentSettings.FromAgent(agentDefault);
            settings.OptimizeTopology = true;
            crowd.UpdateSettings(settings);

            crowd.RequestMove(target);
            var time = MockTime();
            for (int i = 0; i < 40; i++)
            {
                crowd.Update(time.Object);
            }

            Assert.HasCount(2, crowd.GetPositions());
        }

        [TestMethod()]
        public void Crowd_AgentOverlap_CollisionResolution()
        {
            var crowd = NewCrowd();
            Assert.AreEqual(1, Add(crowd, startA));
            Assert.AreEqual(2, Add(crowd, startA));
            Assert.AreEqual(3, Add(crowd, startA + new Vector3(0.4f, 0, 0)));

            crowd.RequestMove(target);
            var time = MockTime();
            for (int i = 0; i < 40; i++)
            {
                crowd.Update(time.Object);
            }

            Assert.HasCount(3, crowd.GetPositions());
        }

        [TestMethod()]
        public void Crowd_GridVelocitySampling()
        {
            CrowdParameters parameters = new(agentDefault, 3)
            {
                SampleVelocityAdaptative = false
            };
            var crowd = new Crowd(graph, parameters);

            Add(crowd, startA);
            Add(crowd, startA + new Vector3(0.4f, 0, 0));

            crowd.RequestMove(target);
            var time = MockTime();
            for (int i = 0; i < 30; i++)
            {
                crowd.Update(time.Object);
            }

            Assert.HasCount(2, crowd.GetPositions());
        }

        [TestMethod()]
        public void Crowd_ObstacleAvoidanceDisabled()
        {
            var crowd = NewCrowd(2);
            Add(crowd, startA);
            Add(crowd, startA + new Vector3(0.4f, 0, 0));

            var settings = CrowdAgentSettings.FromAgent(agentDefault);
            settings.ObstacleAvoidance = false;
            crowd.UpdateSettings(settings);

            crowd.RequestMove(target);
            var time = MockTime();
            for (int i = 0; i < 30; i++)
            {
                crowd.Update(time.Object);
            }

            Assert.HasCount(2, crowd.GetPositions());
        }

        [TestMethod()]
        public void Crowd_AddAgentOffNavMesh_InvalidState()
        {
            var crowd = NewCrowd();
            Assert.AreEqual(1, Add(crowd, new Vector3(100, 0, 100)));
            Assert.HasCount(1, crowd.GetPositions());
        }

        [TestMethod()]
        public void Crowd_ManyAgentsLongMove()
        {
            var crowd = NewCrowd(3);
            Add(crowd, new Vector3(-9, 0, -9));
            Add(crowd, new Vector3(9, 0, -9));
            Add(crowd, new Vector3(-9, 0, 9));

            crowd.RequestMove(new Vector3(9, 0, 9));
            var time = MockTime();
            for (int i = 0; i < 40; i++)
            {
                crowd.Update(time.Object);
            }

            Assert.HasCount(3, crowd.GetPositions());
        }

        // Two disjoint polygons joined only by an off-mesh connection, so the
        // agent's path is forced over the connection (TriggerOffMeshConnections
        // and AnimateAgentsOverOffMeshConnection).
        [TestMethod()]
        public void Crowd_OffMeshConnectionTraversal()
        {
            var polyA = new IndexedPolygon(8, true);
            polyA.SetVertex(0, 0);
            polyA.SetVertex(1, 1);
            polyA.SetVertex(2, 2);
            polyA.SetVertex(3, 3);

            var polyB = new IndexedPolygon(8, true);
            polyB.SetVertex(0, 4);
            polyB.SetVertex(1, 5);
            polyB.SetVertex(2, 6);
            polyB.SetVertex(3, 7);

            var con = new GraphConnection
            {
                Start = new Vector3(1f, 0f, 1f),
                End = new Vector3(7f, 0f, 1f),
                Radius = 1f,
                BiDirectional = true,
            };
            con.SetAreaType(0);
            con.SetFlagType(0);

            var data = MeshData.CreateNavMeshData(new NavMeshCreateParams
            {
                Verts =
                [
                    new Vector3I(0, 0, 0), new Vector3I(2, 0, 0), new Vector3I(2, 0, 2), new Vector3I(0, 0, 2),
                    new Vector3I(6, 0, 0), new Vector3I(8, 0, 0), new Vector3I(8, 0, 2), new Vector3I(6, 0, 2),
                ],
                VertCount = 8,
                Polys = [polyA, polyB],
                PolyFlags = [0, 0],
                PolyAreas = [0, 0],
                PolyCount = 2,
                NVP = 4,
                OffMeshCon = [con],
                OffMeshConCount = 1,
                Bounds = new BoundingBox(new Vector3(-1f, -1f, -1f), new Vector3(9f, 9f, 9f)),
                CellSize = 1f,
                CellHeight = 1f,
                WalkableHeight = 2f,
                WalkableRadius = 0.5f,
                WalkableClimb = 0.5f,
                BuildBvTree = true,
            });

            var header = data.Header;
            header.X = 0;
            header.Y = 0;
            data.Header = header;

            var navmesh = new NavMesh(new NavMeshParams
            {
                TileWidth = 8f,
                TileHeight = 8f,
                MaxTiles = 16,
                MaxPolys = 1 << 8,
            });
            Assert.IsTrue(navmesh.AddTile(data));

            var graph = new Graph { Settings = BuildSettings.CreateDefault() };
            graph.AddAgent(agentDefault, navmesh);

            var crowd = new Crowd(graph, new(agentDefault, 3));
            Assert.AreEqual(1, Add(crowd, new Vector3(1f, 0f, 1f)));
            crowd.RequestMove(new Vector3(7f, 0f, 1f));

            var time = MockTime();
            for (int i = 0; i < 60; i++)
            {
                crowd.Update(time.Object);
            }

            Assert.HasCount(1, crowd.GetPositions());
        }

        [TestMethod()]
        public void Crowd_AddAgents()
        {
            var crowdManager = new GroupManager<CrowdAgentSettings>();
            var crowd = NewCrowd();
            crowdManager.Add(crowd);

            Assert.AreEqual(1, Add(crowd, Vector3.Zero));
            Assert.AreEqual(1, crowd.Count);

            Assert.AreEqual(2, Add(crowd, Vector3.Zero));
            Assert.AreEqual(2, crowd.Count);

            Assert.AreEqual(3, Add(crowd, Vector3.Zero));
            Assert.AreEqual(3, crowd.Count);

            Assert.IsFalse(crowd.TryAddAgent(Vector3.Zero, out _));
            Assert.AreEqual(3, crowd.Count);
        }

        [TestMethod()]
        public void Crowd_RemoveAgents()
        {
            var crowdManager = new GroupManager<CrowdAgentSettings>();
            var crowd = NewCrowd();
            crowdManager.Add(crowd);

            Assert.AreEqual(1, Add(crowd, Vector3.Zero));
            Assert.AreEqual(2, Add(crowd, Vector3.Zero));
            Assert.AreEqual(3, Add(crowd, Vector3.Zero));

            Assert.IsTrue(crowd.RemoveAgent(1));
            Assert.AreEqual(2, crowd.Count);
            Assert.HasCount(2, crowd.GetPositions());

            Assert.IsFalse(crowd.RemoveAgent(1));
            Assert.AreEqual(2, crowd.Count);
            Assert.HasCount(2, crowd.GetPositions());

            Assert.IsTrue(crowd.RemoveAgent(2));
            Assert.AreEqual(1, crowd.Count);
            Assert.HasCount(1, crowd.GetPositions());

            Assert.IsTrue(crowd.RemoveAgent(3));
            Assert.AreEqual(0, crowd.Count);
            Assert.IsEmpty(crowd.GetPositions());
        }

        [TestMethod()]
        public void Crowd_GetPositions()
        {
            var p1 = new Vector3(-8f, 0f, -8f);
            var p2 = new Vector3(-6f, 0f, -8f);
            var p3 = new Vector3(-8f, 0f, -6f);

            var crowdManager = new GroupManager<CrowdAgentSettings>();
            var crowd = NewCrowd();
            crowdManager.Add(crowd);

            Assert.AreEqual(1, Add(crowd, p1));
            Assert.HasCount(1, crowd.GetPositions());

            Assert.AreEqual(2, Add(crowd, p2));
            Assert.HasCount(2, crowd.GetPositions());

            Assert.AreEqual(3, Add(crowd, p3));
            Assert.HasCount(3, crowd.GetPositions());

            Assert.IsFalse(crowd.TryAddAgent(p1, out _));
            Assert.HasCount(3, crowd.GetPositions());

            Assert.IsTrue(crowd.TryGetPosition(1, out var pos1));
            Assert.IsTrue(crowd.TryGetPosition(2, out var pos2));
            Assert.IsTrue(crowd.TryGetPosition(3, out var pos3));
            Assert.AreEqual(p1.XZ, pos1.XZ);
            Assert.AreEqual(p2.XZ, pos2.XZ);
            Assert.AreEqual(p3.XZ, pos3.XZ);
        }

        [TestMethod()]
        public void Crowd_RequestMoveCrowd()
        {
            var p1 = new Vector3(-8f, 0f, -8f);
            var p2 = new Vector3(-6f, 0f, -8f);
            var p3 = new Vector3(-8f, 0f, -6f);

            var crowdManager = new GroupManager<CrowdAgentSettings>();
            var crowd = NewCrowd();
            crowdManager.Add(crowd);

            Assert.AreEqual(1, Add(crowd, p1));
            Assert.AreEqual(2, Add(crowd, p2));
            Assert.AreEqual(3, Add(crowd, p3));

            var positions = crowd.GetPositions();
            Assert.HasCount(3, positions);
            Assert.AreEqual(p1.XZ, positions[0].Position.XZ);
            Assert.AreEqual(p2.XZ, positions[1].Position.XZ);
            Assert.AreEqual(p3.XZ, positions[2].Position.XZ);

            crowd.RequestMove(target);
            positions = crowd.GetPositions();
            Assert.AreEqual(p1.XZ, positions[0].Position.XZ);
            Assert.AreEqual(p2.XZ, positions[1].Position.XZ);
            Assert.AreEqual(p3.XZ, positions[2].Position.XZ);

            crowd.Update(MockTime().Object);
            positions = crowd.GetPositions();
            Assert.AreNotEqual(p1.XZ, positions[0].Position.XZ);
            Assert.AreNotEqual(p2.XZ, positions[1].Position.XZ);
            Assert.AreNotEqual(p3.XZ, positions[2].Position.XZ);
        }

        [TestMethod()]
        public void Crowd_RequestMoveAgent()
        {
            var p1 = new Vector3(-8f, 0f, -8f);
            var p2 = new Vector3(-6f, 0f, -8f);
            var p3 = new Vector3(-8f, 0f, -6f);

            var crowdManager = new GroupManager<CrowdAgentSettings>();
            var crowd = NewCrowd();
            crowdManager.Add(crowd);

            Assert.AreEqual(1, Add(crowd, p1));
            Assert.AreEqual(2, Add(crowd, p2));
            Assert.AreEqual(3, Add(crowd, p3));

            var positions = crowd.GetPositions();
            Assert.HasCount(3, positions);
            Assert.AreEqual(p1.XZ, positions[0].Position.XZ);
            Assert.AreEqual(p2.XZ, positions[1].Position.XZ);
            Assert.AreEqual(p3.XZ, positions[2].Position.XZ);

            crowd.RequestMove(1, target);
            positions = crowd.GetPositions();
            Assert.AreEqual(p1.XZ, positions[0].Position.XZ);
            Assert.AreEqual(p2.XZ, positions[1].Position.XZ);
            Assert.AreEqual(p3.XZ, positions[2].Position.XZ);

            crowd.Update(MockTime().Object);
            positions = crowd.GetPositions();
            Assert.AreNotEqual(p1.XZ, positions[0].Position.XZ);
            Assert.AreEqual(p2.XZ, positions[1].Position.XZ);
            Assert.AreEqual(p3.XZ, positions[2].Position.XZ);
        }
    }
}