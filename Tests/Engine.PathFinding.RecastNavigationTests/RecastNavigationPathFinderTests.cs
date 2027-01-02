using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// Tests the Recast navigation pathfinder factory over a real navmesh graph.
    /// </summary>
    [TestClass()]
    public class RecastNavigationPathFinderTests
    {
        const float frame = 1f / 60f;

        static Graph graph;
        static readonly AgentType agent = new() { Name = "Tank", Height = 3f, Radius = 1.2f };

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        
            var plane = GeometryUtil.CreateXZPlane(20, 20, 0);
            var tris = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);

            var backend = new RecastNavigationPathFinder();
            var desc = new PathFinderDescription(backend.CreateSettings(), backend.CreateGeometryInput(() => tris), [agent]);
            graph = desc.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
        }

        static void Update(IGroup group, int times)
        {
            var time = new Mock<IGameTime>();
            time.SetupGet(t => t.ElapsedSeconds).Returns(frame);

            for (int i = 0; i < times; i++)
            {
                group.Update(time.Object);
            }
        }

        [TestMethod]
        public void Backend_NameAndCapabilities()
        {
            var backend = new RecastNavigationPathFinder();

            Assert.AreEqual("Recast", backend.Name);
            Assert.IsTrue(backend.SupportsGroups);
        }

        [TestMethod]
        public void CreateSettings_ReturnsBuildSettings()
        {
            Assert.IsInstanceOfType<BuildSettings>(new RecastNavigationPathFinder().CreateSettings());
        }

        [TestMethod]
        public void CreateGeometryInput_ReturnsInputGeometry()
        {
            Assert.IsInstanceOfType<InputGeometry>(new RecastNavigationPathFinder().CreateGeometryInput(() => []));
        }

        [TestMethod]
        public void CreateGroupCustom_NullGraphThrows()
        {
            Assert.Throws<ArgumentNullException>(() => new RecastNavigationPathFinder().CreateGroupCustom(null, agent, 1));
        }

        [TestMethod]
        public void CreateGroupManaged_NullGraphThrows()
        {
            Assert.Throws<ArgumentNullException>(() => new RecastNavigationPathFinder().CreateGroupManaged(null, agent, 1));
        }

        [TestMethod]
        public void CreateGroupCustom_FullFlow()
        {
            var group = new RecastNavigationPathFinder().CreateGroupCustom(graph, agent, 2);

            Assert.IsTrue(group.TryAddAgent(new Vector3(-8, 0, -8), out int id));

            group.SetAreas(id, 1f, 2f);
            Assert.IsTrue(group.TryGetAreas(id, out float arrive, out float slow));
            Assert.AreEqual(1f, arrive);
            Assert.AreEqual(2f, slow);

            group.RequestMove(new Vector3(8, 0, 8));
            Update(group, 10);

            Assert.IsTrue(group.IsMoving);
            Assert.IsTrue(group.TryGetRoutePath(id, out var route, out int version));
            Assert.IsNotNull(route);
            Assert.IsGreaterThanOrEqualTo(1, version);

            Assert.IsTrue(group.TryGetRoute(id, out Vector3 start, out var corners, out Vector3 target));
            Assert.IsTrue(MathF.Abs(start.X + 8) < 0.01f && MathF.Abs(start.Z + 8) < 0.01f);
            Assert.IsNotNull(corners);
            Assert.IsTrue(MathF.Abs(target.X - 8) < 0.5f && MathF.Abs(target.Z - 8) < 0.5f);
        }

        [TestMethod]
        public void CreateGroupManaged_FullFlow()
        {
            var crowd = new RecastNavigationPathFinder().CreateGroupManaged(graph, agent, 2);

            Assert.IsTrue(crowd.TryAddAgent(new Vector3(-8, 0, -8), out int idA));
            Assert.IsTrue(crowd.TryAddAgent(new Vector3(-7, 0, -8), out int idB));
            Assert.AreNotEqual(idA, idB);

            Assert.IsFalse(crowd.TryAddAgent(new Vector3(-6, 0, -8), out _));
            Assert.AreEqual(2, crowd.Count);

            crowd.RequestMove(new Vector3(8, 0, 8));
            Update(crowd, 10);
            Assert.IsTrue(crowd.TryGetTarget(out _));
            Assert.IsNotNull(crowd.GetFilter(0));
        }

        [TestMethod]
        public void FromAgentType_CopiesValues()
        {
            var source = new AgentType
            {
                Name = "Tank",
                Height = 3f,
                Radius = 1.2f,
                MaxClimb = 0.7f,
                MaxSlope = 30f,
                PathFilter = new BasicQueryFilter(),
            };

            var converted = GraphAgentType.FromAgentType(source);

            Assert.AreEqual("Tank", converted.Name);
            Assert.AreEqual(3f, converted.Height);
            Assert.AreEqual(1.2f, converted.Radius);
            Assert.AreEqual(0.7f, converted.MaxClimb);
            Assert.AreEqual(30f, converted.MaxSlope);
            Assert.AreSame(source.PathFilter, converted.PathFilter);
        }

        [TestMethod]
        public void FromAgentType_KeepsGraphAgentInstance()
        {
            var graphAgent = new GraphAgentType { Name = "X" };

            Assert.AreSame(graphAgent, GraphAgentType.FromAgentType(graphAgent));
        }

        [TestMethod]
        public void FromAgentType_NullThrows()
        {
            Assert.Throws<ArgumentNullException>(() => GraphAgentType.FromAgentType(null));
        }
    }
}