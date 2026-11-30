using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;

namespace Engine.PathFindingTests
{
    using Engine.Common;
    using Engine.Mathematics;
    using Engine.PathFinding;
    using Engine.PathFinding.RecastNavigation;

    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class PathFinderDescriptionTests
    {
        public TestContext TestContext { get; set; }

        static GraphAgentType agentDefault;
        static GraphAgentType agentInclined;

        static Triangle[] zeroPlaneTris;
        static Triangle[] hOnePlaneTris;
        static Triangle[] hTwoPlaneTris;
        static Triangle[] sceneryTris;
        static Triangle[] inclinedPlaneTris;

        static Vector3 pointZero;
        static Vector3 pointOne;
        static Vector3 pointTwo;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            float hZero = 0;
            float hOne = 5;
            float hTwo = 10;

            float rDefault = 0.5f;

            agentDefault = new GraphAgentType() { Radius = rDefault, Height = hOne * 0.5f };
            agentInclined = new GraphAgentType() { Radius = rDefault, Height = hOne * 0.5f, MaxSlope = 50f };

            var pZero = GeometryUtil.CreateXZPlane(10, 10, hZero);
            zeroPlaneTris = GeometryUtil.ComputeTriangleList(pZero.Vertices, pZero.Indices);
            pointZero = Vector3.Up * hZero;

            var pOne = GeometryUtil.CreateXZPlane(10, 10, hOne);
            hOnePlaneTris = GeometryUtil.ComputeTriangleList(pOne.Vertices, pOne.Indices);
            pointOne = Vector3.Up * hOne;

            var pTwo = GeometryUtil.CreateXZPlane(10, 10, hTwo);
            hTwoPlaneTris = GeometryUtil.ComputeTriangleList(pTwo.Vertices, pTwo.Indices);
            pointTwo = Vector3.Up * hTwo;

            sceneryTris = [.. (new[] { zeroPlaneTris, hOnePlaneTris, hTwoPlaneTris }).SelectMany(t => t)];

            var pInclined = GeometryUtil.CreatePlane(10, 0, Vector3.Normalize(new Vector3(1, 1, 0)));
            inclinedPlaneTris = GeometryUtil.ComputeTriangleList(pInclined.Vertices, pInclined.Indices);
        }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod()]
        public void PathFinderDescriptionTest()
        {
            var mockSettings = new Mock<PathFinderSettings>();

            var mockInput = new Mock<PathFinderInput>([() => { return zeroPlaneTris; }]);

            var pfDesc = new PathFinderDescription(mockSettings.Object, mockInput.Object, [agentDefault]);

            Assert.IsNotNull(pfDesc);
        }

        [TestMethod()]
        public async Task BuildAsyncTest()
        {
            var mockSettings = new Mock<PathFinderSettings>();
            var mockInput = new Mock<PathFinderInput>([() => { return zeroPlaneTris; }]);
            var mockGraph = new Mock<IGraph>();
            mockInput.Setup(i => i.CreateGraphAsync(It.IsAny<PathFinderSettings>(), It.IsAny<AgentType[]>(), null)).ReturnsAsync(mockGraph.Object);

            var pfDesc = new PathFinderDescription(mockSettings.Object, mockInput.Object, [agentDefault]);
            var res = await pfDesc.BuildAsync();

            Assert.IsNotNull(res);
        }
        [TestMethod()]
        public void BuildTest()
        {
            var mockSettings = new Mock<PathFinderSettings>();

            var mockInput = new Mock<PathFinderInput>([() => { return zeroPlaneTris; }]);

            var mockGraph = new Mock<IGraph>();
            mockInput.Setup(i => i.CreateGraph(It.IsAny<PathFinderSettings>(), It.IsAny<AgentType[]>(), null)).Returns(mockGraph.Object);

            var pfDesc = new PathFinderDescription(mockSettings.Object, mockInput.Object, [agentDefault]);
            var res = pfDesc.Build();

            Assert.IsNotNull(res);
        }

        [TestMethod()]
        public void BuildNavmeshZeroTest()
        {
            var settings = BuildSettings.CreateDefault();
            var input = new InputGeometry(() => { return zeroPlaneTris; });

            var pfDesc = new PathFinderDescription(settings, input, [agentDefault]);
            var graph = pfDesc.BuildAsync().GetAwaiter().GetResult();

            var walkable1 = graph.IsWalkable(agentDefault, in pointZero, 0.5f, out var n1);
            var walkable2 = graph.IsWalkable(agentDefault, in pointOne, 0.5f, out var n2);
            var walkable3 = graph.IsWalkable(agentDefault, in pointTwo, 0.5f, out var n3);

            Assert.IsNotNull(graph);
            Assert.IsTrue(walkable1);
            Assert.AreEqual(pointZero.XZ, n1.Value.XZ);
            Assert.IsFalse(walkable2);
            Assert.IsNull(n2);
            Assert.IsFalse(walkable3);
            Assert.IsNull(n3);
        }

        [TestMethod()]
        public void BuildNavmeshOneTest()
        {
            var settings = BuildSettings.CreateDefault();
            var input = new InputGeometry(() => { return hOnePlaneTris; });

            var pfDesc = new PathFinderDescription(settings, input, [agentDefault]);
            var graph = pfDesc.BuildAsync().GetAwaiter().GetResult();

            var walkable1 = graph.IsWalkable(agentDefault, in pointZero, 0.5f, out var n1);
            var walkable2 = graph.IsWalkable(agentDefault, in pointOne, 0.5f, out var n2);
            var walkable3 = graph.IsWalkable(agentDefault, in pointTwo, 0.5f, out var n3);

            Assert.IsNotNull(graph);
            Assert.IsFalse(walkable1);
            Assert.AreEqual(pointOne.XZ, n1.Value.XZ);
            Assert.IsTrue(walkable2);
            Assert.AreEqual(pointOne.XZ, n2.Value.XZ);
            Assert.IsFalse(walkable3);
            Assert.IsNull(n3);
        }

        [TestMethod()]
        public void BuildNavmeshTwoTest()
        {
            var settings = BuildSettings.CreateDefault();
            var input = new InputGeometry(() => { return hTwoPlaneTris; });

            var pfDesc = new PathFinderDescription(settings, input, [agentDefault]);
            var graph = pfDesc.BuildAsync().GetAwaiter().GetResult();

            var walkable1 = graph.IsWalkable(agentDefault, in pointZero, 0.5f, out var n1);
            var walkable2 = graph.IsWalkable(agentDefault, in pointOne, 0.5f, out var n2);
            var walkable3 = graph.IsWalkable(agentDefault, in pointTwo, 0.5f, out var n3);

            Assert.IsNotNull(graph);
            Assert.IsFalse(walkable1);
            Assert.AreEqual(pointTwo.XZ, n1.Value.XZ);
            Assert.IsFalse(walkable2);
            Assert.AreEqual(pointTwo.XZ, n2.Value.XZ);
            Assert.IsTrue(walkable3);
            Assert.AreEqual(pointTwo.XZ, n3.Value.XZ);
        }

        [TestMethod()]
        public void BuildNavmeshSceneryTest()
        {
            var settings = BuildSettings.CreateDefault();
            var input = new InputGeometry(() => { return sceneryTris; });

            var pfDesc = new PathFinderDescription(settings, input, [agentDefault]);
            var graph = pfDesc.BuildAsync().GetAwaiter().GetResult();

            var walkable1 = graph.IsWalkable(agentDefault, in pointZero, 0.5f, out var n1);
            var walkable2 = graph.IsWalkable(agentDefault, in pointOne, 0.5f, out var n2);
            var walkable3 = graph.IsWalkable(agentDefault, in pointTwo, 0.5f, out var n3);

            Assert.IsNotNull(graph);
            Assert.IsTrue(walkable1);
            Assert.AreEqual(pointZero.XZ, n1.Value.XZ);
            Assert.IsTrue(walkable2);
            Assert.AreEqual(pointOne.XZ, n2.Value.XZ);
            Assert.IsTrue(walkable3);
            Assert.AreEqual(pointTwo.XZ, n3.Value.XZ);
        }

        [TestMethod()]
        public void BuildNavmeshInclinedTest()
        {
            var settings = BuildSettings.CreateDefault();
            var input = new InputGeometry(() => { return inclinedPlaneTris; });

            var pfDesc = new PathFinderDescription(settings, input, [agentInclined]);
            var graph = pfDesc.BuildAsync().GetAwaiter().GetResult();

            var walkable1 = graph.IsWalkable(agentInclined, in pointZero, 0.5f, out var n1);
            var walkable2 = graph.IsWalkable(agentInclined, in pointOne, 0.5f, out var n2);
            var walkable3 = graph.IsWalkable(agentInclined, in pointTwo, 0.5f, out var n3);

            Assert.IsNotNull(graph, "Graph is null");
            Assert.IsTrue(walkable1, "Point zero spected to be walkable.");
            Assert.AreEqual(pointZero.XZ, n1.Value.XZ, "Point zero spected to be the nearest point.");
            Assert.IsFalse(walkable2, "Point one spected to be not walkable.");
            Assert.AreEqual(pointZero.XZ, n2.Value.XZ, "Point zero spected to be the nearest point.");
            Assert.IsFalse(walkable3, "Point two spected to be not walkable.");
            Assert.IsNull(n3, "No nearest point spected for point two");
        }
    }
}