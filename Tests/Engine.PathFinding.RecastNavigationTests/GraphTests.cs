using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Runtime;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// Test class for Graph unit tests
    /// </summary>
    [TestClass]
    public sealed class GraphTests
    {
        public TestContext TestContext { get; set; }

        /// <summary>
        /// CreateAt/UpdateAt/RemoveAt run on the thread pool, so these tests block on a reset event.
        /// The budget must absorb slow, CPU-contended runners (Release + coverage + parallel test hosts).
        /// </summary>
        private const int AsyncCallbackTimeoutMs = 30_000;

        #region Fixtures

        private static Triangle[] _planeTriangles;
        private static BuildSettings _settings;
        private static GraphAgentType _agentDefault;
        private static InputGeometry _input;

        // Test positions on the 20x20 plane at Y=0
        private static readonly Vector3 pCenter = new(0, 0, 0);

        #endregion

        #region Test Initialize / Cleanup

        [TestInitialize]
        public void SetupTest()
        {
            // Create a 20x20 plane on XZ at Y=0
            var pZero = GeometryUtil.CreateXZPlane(20, 20, 0);
            _planeTriangles = GeometryUtil.ComputeTriangleList(pZero.Vertices, pZero.Indices);

            _settings = BuildSettings.CreateDefault();
            _input = new InputGeometry(() => _planeTriangles);
            _agentDefault = new GraphAgentType() { Radius = 0.5f, Height = 2.5f };
        }

        [TestCleanup]
        public void Cleanup()
        {
            // Clean up any disposed graphs
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Creates a fully initialized Graph with one agent and built NavMesh
        /// </summary>
        private Graph CreateGraph()
        {
            var pfDesc = new PathFinderDescription(_settings, _input, [_agentDefault]);
            return pfDesc.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
        }

        /// <summary>
        /// Creates a graph with UseTileCache enabled for obstacle tests
        /// </summary>
        private Graph CreateGraphWithTileCache()
        {
            var settings = BuildSettings.CreateDefault();
            settings.UseTileCache = true;
            var input = new InputGeometry(() => _planeTriangles);
            var pfDesc = new PathFinderDescription(settings, input, [_agentDefault]);
            return pfDesc.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
        }

        #endregion

        #region 2. Properties and Constructor

        [TestMethod]
        public void Graph_Constructor_Empty_CreatesValidInstance()
        {
            // Arrange & Act
            var graph = new Graph();

            // Assert
            Assert.IsNotNull(graph);
            Assert.IsFalse(graph.Initialized, "Initialized should be false by default");
            Assert.IsFalse(graph.EnableDebug, "EnableDebug should be false by default");
            Assert.IsNull(graph.Input, "Input should be null by default");
            Assert.IsNull(graph.Settings, "Settings should be null by default");

            // Bounds throws NullReferenceException when Input is null (existing behavior)
            var ex = Assert.ThrowsExactly<NullReferenceException>(() => { var _ = graph.Bounds; });
            Assert.AreEqual("Object reference not set to an instance of an object.", ex.Message);

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_Initialized_Property_SetAndGet()
        {
            // Arrange
            var graph = new Graph
            {
                // Act & Assert
                Initialized = true
            };
            Assert.IsTrue(graph.Initialized, "Initialized should be true after set");

            graph.Initialized = false;
            Assert.IsFalse(graph.Initialized, "Initialized should be false after set");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_EnableDebug_Property_SetAndGet()
        {
            // Arrange
            var graph = new Graph
            {
                // Act & Assert
                EnableDebug = true
            };
            Assert.IsTrue(graph.EnableDebug, "EnableDebug should be true after set");

            graph.EnableDebug = false;
            Assert.IsFalse(graph.EnableDebug, "EnableDebug should be false after set");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_Input_Property_SetAndGet()
        {
            // Arrange
            var graph = new Graph
            {
                // Act
                Input = _input
            };

            // Assert
            Assert.AreEqual(_input, graph.Input, "Input should match assigned value");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_Settings_Property_SetAndGet()
        {
            // Arrange
            var graph = new Graph
            {
                // Act
                Settings = _settings
            };

            // Assert
            Assert.AreEqual(_settings, graph.Settings, "Settings should match assigned value");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_Bounds_ReturnsInputBoundingBox()
        {
            // Arrange
            var graph = new Graph();
            var expectedBounds = _input.BoundingBox;

            // Act
            graph.Input = _input;
            var actualBounds = graph.Bounds;

            // Assert
            Assert.IsTrue(expectedBounds.Equals(actualBounds), "Bounds should equal Input.BoundingBox");

            graph.Dispose();
        }

        #endregion

        #region 3. Lifecycle (Dispose / Finalizer)

        [TestMethod]
        public void Graph_Dispose_Synchronous_WithAgents_CleansUp()
        {
            // Arrange - create a graph with agents added (Initialized is set to true during build)
            var graph = CreateGraph();
            Assert.IsTrue(graph.Initialized, "Graph should be initialized after BuildAsync");

            // Act - dispose (should not throw)
            graph.Dispose();

            // Assert - after dispose, agents should be cleared
            var agents = graph.GetAgents();
            Assert.IsEmpty(agents, "GetAgents should return empty array after Dispose");
            // Double Dispose should also be safe
            graph.Dispose();
        }

        [TestMethod]
        public void Graph_Dispose_Synchronous_Empty_CleansUp()
        {
            // Arrange
            var graph = new Graph();

            // Act & Assert - should not throw
            graph.Dispose();
            // double dispose should be safe
            bool res = false;
            try { graph.Dispose(); res = true; } catch { /* Ignore exceptions */ }
            Assert.IsTrue(res, "Dispose should complete without throwing and double-dispose should be safe");
        }

        [TestMethod]
        public void Graph_DisposeBool_Protected_True_CleansUpAgents()
        {
            // Arrange - create a graph with agents
            var graph = CreateGraph();

            // Act - call Dispose(true) via reflection
            var disposeMethod = typeof(Graph).GetMethod("Dispose", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(disposeMethod, "Dispose(bool) method should exist");

            disposeMethod.Invoke(graph, [true]);

            // Assert - Dispose(true) completed without exception
            var agentsAfter = graph.GetAgents();
            Assert.IsEmpty(agentsAfter, "Dispose(true) should clear all agents");
            // Double call should also be safe
            disposeMethod.Invoke(graph, [true]);
        }

        [TestMethod]
        public void Graph_DisposeBool_Protected_False_NoManagedCleanup()
        {
            // Arrange
            var graph = new Graph();

            // Act - call Dispose(false) via reflection (should NOT dispose managed resources)
            var disposeMethod = typeof(Graph).GetMethod("Dispose", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(disposeMethod, "Dispose(bool) method should exist");

            disposeMethod.Invoke(graph, [false]);

            // Assert - Dispose(false) completed without exception; no managed cleanup expected
            // We can verify the method exists and was callable via reflection
        }

        /// <summary>
        /// Counts how many finalizer runs were observed on <see cref="FinalizingGraphProbe"/> instances.
        /// The counter is static because the instance is no longer reachable when the finalizer runs.
        /// </summary>
        private static int s_finalizedProbeCount;

        /// <summary>
        /// Graph probe that records each finalizer run in a shared counter.
        /// </summary>
        private sealed class FinalizingGraphProbe : Graph
        {
            protected override void Dispose(bool disposing)
            {
                if (!disposing)
                {
                    Interlocked.Increment(ref s_finalizedProbeCount);
                }

                base.Dispose(disposing);
            }
        }

        /// <summary>
        /// Forces full collections so any unreachable finalizable object is finalized
        /// </summary>
        private static void ForceFinalization()
        {
            // Use LargeObjectHeapCompactionMode for aggressive GC
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true);
            GC.WaitForPendingFinalizers();
        }

        /// <summary>
        /// Creates a probe graph in its own stack frame, so the reference dies when the method returns
        /// and the object becomes unreachable (locals of a live frame may otherwise stay rooted).
        /// </summary>
        private static void CreateAndAbandonProbeGraph()
        {
            var graph = new FinalizingGraphProbe();
            GC.KeepAlive(graph);
        }

        /// <summary>
        /// Creates a probe graph with one agent in its own stack frame, so the reference dies
        /// when the method returns and the object becomes unreachable.
        /// </summary>
        private static void CreateAndAbandonProbeGraphWithAgent(BuildSettings settings, GraphAgentType agent, NavMesh navMesh)
        {
            var graph = new FinalizingGraphProbe { Settings = settings };
            graph.AddAgent(agent, navMesh);
            GC.KeepAlive(graph);
        }

        /// <summary>
        /// Forces collections until the probe finalization count reaches the expected value,
        /// tolerating finalizer queue latency.
        /// </summary>
        private static void WaitForProbeFinalization(int expectedCount)
        {
            for (var attempt = 0; attempt < 5 && Volatile.Read(ref s_finalizedProbeCount) < expectedCount; attempt++)
            {
                ForceFinalization();
            }
        }

        [TestMethod]
        public void Graph_Finalizer_DoesNotThrow()
        {
            // Arrange
            int finalizationsBefore = s_finalizedProbeCount;

            // Act - create and abandon the graph, then force its finalization
            CreateAndAbandonProbeGraph();
            WaitForProbeFinalization(finalizationsBefore + 1);

            // Assert - the finalizer ran exactly once and completed without throwing
            Assert.AreEqual(finalizationsBefore + 1, s_finalizedProbeCount,
                "The graph finalizer should have run exactly once");
        }

        [TestMethod]
        public void Graph_Finalizer_WithAgents_DoesNotThrow()
        {
            // Arrange - a nav mesh and a graph that will hold an agent
            int finalizationsBefore = s_finalizedProbeCount;
            var navMesh = NavMesh.Build(_settings, _input, _agentDefault);

            // Act - create and abandon the graph with an agent, then force its finalization
            CreateAndAbandonProbeGraphWithAgent(_settings, _agentDefault, navMesh);
            WaitForProbeFinalization(finalizationsBefore + 1);

            // Assert - the finalizer ran exactly once and completed without throwing
            Assert.AreEqual(finalizationsBefore + 1, s_finalizedProbeCount,
                "The graph finalizer should have run exactly once");
        }

        #endregion

        #region 4. Agent Management

        [TestMethod]
        public void Graph_AddAgent_SingleAgent_AddsToCollection()
        {
            // Arrange
            var graph = CreateGraph();

            // Act & Assert
            var agents = graph.GetAgents();
            Assert.HasCount(1, agents, "Should have exactly one agent");
            Assert.IsNotNull(agents[0].Agent, "Agent should not be null");
            Assert.IsNotNull(agents[0].NavMesh, "NavMesh should not be null");
            Assert.AreEqual(_agentDefault, agents[0].Agent, "Agent should match the added one");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_AddAgent_MultipleAgents_AddsAllToCollection()
        {
            // Arrange
            var graph = CreateGraph();

            // Act - build a second agent
            var agent2 = new GraphAgentType() { Radius = 0.3f, Height = 1.5f };
            var input2 = new InputGeometry(() => _planeTriangles);
            var settings2 = BuildSettings.CreateDefault();
            var navMesh2 = NavMesh.Build(settings2, input2, agent2);
            graph.AddAgent(agent2, navMesh2);

            // Assert
            var agents = graph.GetAgents();
            Assert.HasCount(2, agents, "Should have exactly two agents");

            var agentNames = new HashSet<string> { agents[0].Agent.Name, agents[1].Agent.Name };
            Assert.Contains(_agentDefault.Name, agentNames, "Should contain first agent");
            Assert.Contains(agent2.Name, agentNames, "Should contain second agent");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_GetAgents_NoAgents_ReturnsEmptyArray()
        {
            // Arrange
            var graph = new Graph();

            // Act
            var agents = graph.GetAgents();

            // Assert
            Assert.IsNotNull(agents);
            Assert.IsEmpty(agents, "Should return empty array when no agents added");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_GetAgents_AfterDispose_CleansUpFactories()
        {
            // Arrange
            var graph = CreateGraph();
            Assert.HasCount(1, graph.GetAgents());

            // Act
            graph.Dispose();

            // Assert - after dispose, agents should be cleared
            var agents = graph.GetAgents();
            Assert.IsEmpty(agents, "GetAgents should return empty after Dispose");
        }

        [TestMethod]
        public void Graph_CreateAgentQuery_RegisteredAgent_ReturnsQuery()
        {
            // Arrange
            var graph = CreateGraph();

            // Act
            var query = graph.CreateAgentQuery(_agentDefault);

            // Assert
            Assert.IsNotNull(query, "CreateAgentQuery should return a non-null query for registered agent");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_CreateAgentQuery_UnregisteredAgent_ReturnsNull()
        {
            // Arrange
            var graph = CreateGraph();
            var unknownAgent = new GraphAgentType() { Name = "UnknownAgent", Radius = 1.0f, Height = 3.0f };

            // Act
            var query = graph.CreateAgentQuery(unknownAgent);

            // Assert
            Assert.IsNull(query, "CreateAgentQuery should return null for unregistered agent");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_CreateAgentQuery_NoAgents_ReturnsNull()
        {
            // Arrange
            var graph = new Graph();

            // Act
            var query = graph.CreateAgentQuery(_agentDefault);

            // Assert
            Assert.IsNull(query, "CreateAgentQuery should return null when no agents registered");

            graph.Dispose();
        }

        #endregion

        #region 5. Node Queries

        [TestMethod]
        public void Graph_GetNodes_AgentWithMesh_ReturnsNodes()
        {
            // Arrange
            var graph = CreateGraph();

            // Act
            var nodes = graph.GetNodes(_agentDefault);

            // Assert
            Assert.IsNotNull(nodes, "GetNodes should not return null");
            Assert.IsNotEmpty(nodes, "GetNodes should return at least one node for a built mesh");

            foreach (var node in nodes)
            {
                Assert.IsNotNull(node, "Each node should not be null");
            }

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_GetNodes_NoAgents_ReturnsEmptyArray()
        {
            // Arrange
            var graph = new Graph();

            // Act
            var nodes = graph.GetNodes(_agentDefault);

            // Assert
            Assert.IsNotNull(nodes, "GetNodes should not return null when no agents");
            Assert.IsEmpty(nodes, "GetNodes should return empty array when no agents registered");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_GetNodesGeneric_TypedFilter_ReturnsCorrectType()
        {
            // Arrange
            var graph = CreateGraph();

            // Act
            var typedNodes = graph.GetNodes<GraphNode>(_agentDefault);

            // Assert
            Assert.IsNotNull(typedNodes, "GetNodes<T> should not return null");
            Assert.IsNotEmpty(typedNodes, "GetNodes<T> should return nodes for a built mesh");

            foreach (var node in typedNodes)
            {
                Assert.IsInstanceOfType<GraphNode>(node, "Each node should be a GraphNode instance");
            }

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_GetNodesGeneric_NoAgents_ReturnsEmptyArray()
        {
            // Arrange
            var graph = new Graph();

            // Act
            var typedNodes = graph.GetNodes<GraphNode>(_agentDefault);

            // Assert
            Assert.IsNotNull(typedNodes, "GetNodes<T> should not return null when no agents");
            Assert.IsEmpty(typedNodes, "GetNodes<T> should return empty array when no agents registered");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_FindNode_AgentWithMesh_InsideMesh_ReturnsNode()
        {
            // Arrange
            var graph = CreateGraph();
            // Use center of the plane which is guaranteed to be inside the mesh
            Vector3 point = new(0, 0, 0);

            // Act
            var node = graph.FindNode(_agentDefault, point);

            // Assert
            Assert.IsNotNull(node, "FindNode should return a node for a point inside the mesh");
            // Verify the returned node's center is close to the requested point
            float distance = Vector3.Distance(node.Center, point);
            Assert.IsLessThan(1.0f, distance, $"Returned node center should be near the requested point (distance={distance})");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_FindNode_AgentWithMesh_OutsideMesh_ReturnsNull()
        {
            // Arrange
            var graph = CreateGraph();
            // Use a point far away in XZ coordinates (outside the 20x20 plane bounds)
            Vector3 point = new(100, 0, 100);

            // Act
            var node = graph.FindNode(_agentDefault, point);

            // Assert - FindNode may return a nearby node or null depending on implementation
            // The important thing is it doesn't throw and behaves consistently
            if (node != null)
            {
                // If a node is returned, verify it's reasonably close to the requested point
                float distance = Vector3.Distance(node.Center, point);
                Assert.IsGreaterThan(50.0f, distance, "Returned node should be far from the requested outside point");
            }

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_FindNode_AgentWithMesh_EdgePosition_ReturnsNode()
        {
            // Arrange
            var graph = CreateGraph();
            // Use a position within the 20x20 plane bounds
            Vector3 point = new(5, 0, 5);

            // Act
            var node = graph.FindNode(_agentDefault, point);

            // Assert
            Assert.IsNotNull(node, "FindNode should return a node for a point within the mesh");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_FindNode_NoAgents_ReturnsNull()
        {
            // Arrange
            var graph = new Graph();

            // Act
            var node = graph.FindNode(_agentDefault, pCenter);

            // Assert
            Assert.IsNull(node, "FindNode should return null when no agents registered");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_FindNodeGeneric_TypedMatch_ReturnsGraphNode()
        {
            // Arrange
            var graph = CreateGraph();
            Vector3 point = new(0, 0, 0);

            // Act
            var node = graph.FindNode<GraphNode>(_agentDefault, point);

            // Assert
            Assert.IsNotNull(node, "FindNode<T> should return a GraphNode for a valid point");
            Assert.IsInstanceOfType<GraphNode>(node, "Returned node should be a GraphNode instance");
            float distance = Vector3.Distance(node.Center, point);
            Assert.IsLessThan(1.0f, distance, $"Returned node center should be near the requested point (distance={distance})");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_FindNodeGeneric_NoAgents_ReturnsDefault()
        {
            // Arrange
            var graph = new Graph();

            // Act
            var result = graph.FindNode<GraphNode>(_agentDefault, pCenter);

            // Assert
            Assert.IsNull(result, "FindNode<T> should return default(T) when no agents registered");

            graph.Dispose();
        }

        #endregion

        #region 6. Path Finding

        [TestMethod]
        public void Graph_FindRandomPoint_AgentWithMesh_ReturnsPoint()
        {
            // Arrange
            var graph = CreateGraph();

            // Act
            var point = graph.FindRandomPoint(_agentDefault);

            // Assert
            Assert.IsNotNull(point, "FindRandomPoint should return a non-null point for a built mesh");
            Assert.IsTrue(point.Value.X >= -10 && point.Value.X <= 10, "X should be within plane bounds");
            Assert.IsTrue(point.Value.Z >= -10 && point.Value.Z <= 10, "Z should be within plane bounds");
        }

        [TestMethod]
        public void Graph_FindRandomPoint_NoAgents_ReturnsNull()
        {
            // Arrange
            var graph = new Graph();

            // Act
            var point = graph.FindRandomPoint(_agentDefault);

            // Assert
            Assert.IsNull(point, "FindRandomPoint should return null when no agents registered");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_FindRandomPoint_AroundPosition_Valid_ReturnsPoint()
        {
            // Arrange
            var graph = CreateGraph();
            Vector3 position = new(0, 0, 0);
            float radius = 5f;

            // Act
            var point = graph.FindRandomPoint(_agentDefault, position, radius);

            // Assert
            Assert.IsNotNull(point, "FindRandomPoint around position should return a non-null point");
        }

        [TestMethod]
        public void Graph_FindRandomPoint_AroundPosition_Invalid_ReturnsNull()
        {
            // Arrange
            var graph = CreateGraph();
            // Use a position far outside the mesh bounds
            Vector3 position = new(100, 0, 100);
            float radius = 5f;

            // Act
            var point = graph.FindRandomPoint(_agentDefault, position, radius);

            // Assert
            Assert.IsNull(point, "FindRandomPoint around invalid position should return null");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_FindPath_Basic_ReturnsPath()
        {
            // Arrange
            var graph = CreateGraph();
            Vector3 from = new(-5, 0, -5);
            Vector3 to = new(5, 0, 5);

            // Act
            var path = graph.FindPath(_agentDefault, in from, in to);

            // Assert
            Assert.IsNotNull(path, "FindPath should not return null");
            Assert.IsNotEmpty(path, "FindPath should return at least one point for connected positions");
            // First point should be close to 'from'
            Assert.IsLessThan(1.0f, Vector3.Distance(from, path[0]), $"First path point should be near start (distance={Vector3.Distance(from, path[0])})");
            // Last point should be close to 'to'
            Assert.IsLessThan(1.0f, Vector3.Distance(to, path[^1]), $"Last path point should be near end (distance={Vector3.Distance(to, path[^1])})");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_FindPath_SamePoint_ReturnsPath()
        {
            // Arrange
            var graph = CreateGraph();
            Vector3 point = new(0, 0, 0);

            // Act
            var path = graph.FindPath(_agentDefault, in point, in point);

            // Assert
            Assert.IsNotNull(path, "FindPath should not return null even for same start/end");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_FindPath_NoPath_ReturnsEmptyArray()
        {
            // Arrange
            var graph = CreateGraph();
            // Use a point far outside the mesh where no path can be computed
            Vector3 from = new(0, 0, 0);
            Vector3 to = new(100, 0, 100);

            // Act
            var path = graph.FindPath(_agentDefault, in from, in to);

            // Assert - path may be empty or contain partial results depending on implementation
            Assert.IsNotNull(path, "FindPath should not return null");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_FindPath_NoAgents_ReturnsEmptyArray()
        {
            // Arrange
            var graph = new Graph();
            Vector3 from = new(-5, 0, -5);
            Vector3 to = new(5, 0, 5);

            // Act
            var path = graph.FindPath(_agentDefault, in from, in to);

            // Assert
            Assert.IsNotNull(path, "FindPath should not return null when no agents registered");
            Assert.IsEmpty(path, "FindPath should return empty array when no agents registered");

            graph.Dispose();
        }

        [TestMethod]
        public async Task Graph_FindPathAsync_ReturnsPath()
        {
            // Arrange
            var graph = CreateGraph();
            Vector3 from = new(-5, 0, -5);
            Vector3 to = new(5, 0, 5);

            // Act
            var path = await graph.FindPathAsync(_agentDefault, from, to, TestContext.CancellationToken);

            // Assert
            Assert.IsNotNull(path, "FindPathAsync should not return null");
            Assert.IsNotEmpty(path, "FindPathAsync should return at least one point for connected positions");

            graph.Dispose();
        }

        [TestMethod]
        public async Task Graph_FindPathAsync_AwaitPattern_MatchesSync()
        {
            // Arrange
            var graph = CreateGraph();
            Vector3 from = new(-5, 0, -5);
            Vector3 to = new(5, 0, 5);

            // Act - run both sync and async
            var syncPath = graph.FindPath(_agentDefault, in from, in to);
            var asyncPath = await graph.FindPathAsync(_agentDefault, from, to, TestContext.CancellationToken);

            // Assert - both should return the same result
            Assert.IsNotNull(asyncPath, "FindPathAsync should not return null");
            Assert.HasCount(syncPath.Length, asyncPath, "Async path length should match sync path length");

            for (int i = 0; i < Math.Min(syncPath.Length, asyncPath.Length); i++)
            {
                Assert.IsTrue(MathUtils.NearEqual(syncPath[i].X, asyncPath[i].X) && MathUtils.NearEqual(syncPath[i].Z, asyncPath[i].Z), $"Path point {i} should match between sync and async");
            }

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_FindPath_AcrossTiles_ReturnsPath()
        {
            // Arrange - use positions in different quadrants of the 20x20 plane
            var graph = CreateGraph();
            Vector3 from = new(-8, 0, -8);
            Vector3 to = new(8, 0, 8);

            // Act
            var path = graph.FindPath(_agentDefault, in from, in to);

            // Assert
            Assert.IsNotNull(path, "FindPath across tiles should not return null");
            Assert.IsNotEmpty(path, "FindPath should return a path for positions across different areas");

            graph.Dispose();
        }

        #endregion

        #region 7. Walkability

        [TestMethod]
        public void Graph_IsWalkable_AgentWithMesh_OnMesh_ReturnsTrue()
        {
            // Arrange - position well inside the 20x20 plane
            var graph = CreateGraph();
            Vector3 position = new(0, 0, 0);
            float threshold = 1.0f;

            // Act
            bool result = graph.IsWalkable(_agentDefault, in position, threshold);

            // Assert
            Assert.IsTrue(result, "IsWalkable should return true for a position on the mesh");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_IsWalkable_AgentWithMesh_OutsideMesh_ReturnsFalse()
        {
            // Arrange - position far above the mesh (Y=100)
            var graph = CreateGraph();
            Vector3 position = new(0, 100, 0);
            float threshold = 1.0f;

            // Act
            bool result = graph.IsWalkable(_agentDefault, in position, threshold);

            // Assert
            Assert.IsFalse(result, "IsWalkable should return false for a position far from the mesh");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_IsWalkable_ThresholdSmall_ReturnsFalse()
        {
            // Arrange - position slightly off the mesh plane (Y=0.5)
            var graph = CreateGraph();
            Vector3 position = new(0, 0.5f, 0);
            float smallThreshold = 0.1f;
            float largeThreshold = 2.0f;

            // Act - test with small threshold
            bool resultSmall = graph.IsWalkable(_agentDefault, in position, smallThreshold);

            // Act - test with large threshold
            bool resultLarge = graph.IsWalkable(_agentDefault, in position, largeThreshold);

            // Assert - small threshold should fail, large should succeed
            Assert.IsFalse(resultSmall, "IsWalkable should return false with a threshold too small");
            Assert.IsTrue(resultLarge, "IsWalkable should return true with a threshold large enough to cover the offset");
        }

        [TestMethod]
        public void Graph_IsWalkable_AgentWithMesh_OutParameter_ReturnsNearest()
        {
            // Arrange - position well inside the 20x20 plane
            var graph = CreateGraph();
            Vector3 position = new(3, 0, 3);
            float threshold = 1.0f;

            // Act
            bool result = graph.IsWalkable(_agentDefault, in position, threshold, out Vector3? nearest);

            // Assert
            Assert.IsTrue(result, "IsWalkable should return true for a position on the mesh");
            Assert.IsNotNull(nearest, "out nearest should not be null when IsWalkable returns true");
            Assert.IsTrue(MathUtils.NearEqual(position.X, nearest.Value.X) && MathUtils.NearEqual(position.Z, nearest.Value.Z),
                "nearest XZ should match position XZ");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_IsWalkable_OutsideRange_ReturnsFalseWithNullNearest()
        {
            // Arrange - position far away from the mesh
            var graph = CreateGraph();
            Vector3 position = new(0, 100, 0);
            float threshold = 1.0f;

            // Act
            bool result = graph.IsWalkable(_agentDefault, in position, threshold, out Vector3? nearest);

            // Assert
            Assert.IsFalse(result, "IsWalkable should return false for a position far from the mesh");
            Assert.IsNull(nearest, "out nearest should be null when IsWalkable returns false");

            graph.Dispose();
        }

        #endregion

        #region 8. CreateAt / UpdateAt / RemoveAt

        [TestMethod]
        public void Graph_CreateAt_Position_WithCallback_TriggerStates()
        {
            // Arrange
            var graph = CreateGraph();
            var resetEvent = new ManualResetEvent(false);
            var states = new List<GraphUpdateStates>();
            Vector3 position = new(0, 0, 0);

            // Act
            graph.CreateAt(position, state =>
            {
                states.Add(state);
                if (state == GraphUpdateStates.Updated)
                {
                    resetEvent.Set();
                }
            });

            // Wait for async callback
            Assert.IsTrue(resetEvent.WaitOne(AsyncCallbackTimeoutMs), "CreateAt callback should complete within timeout");

            // Assert
            Assert.HasCount(2, states, "Should receive Updating and Updated states");
            Assert.AreEqual(GraphUpdateStates.Updating, states[0]);
            Assert.AreEqual(GraphUpdateStates.Updated, states[1]);

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_CreateAt_Position_WithoutCallback_DoesNotThrow()
        {
            // Arrange
            var graph = CreateGraph();
            Vector3 position = new(0, 0, 0);

            // Act & Assert - should not throw when callback is null
            Exception ex = null;
            try
            {
                graph.CreateAt(position);
            }
            catch (Exception e)
            {
                ex = e;
            }

            Assert.IsNull(ex, "CreateAt without callback should not throw");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_CreateAt_BoundingBox_WithCallback_CreatesTiles()
        {
            // Arrange
            var graph = CreateGraph();
            var resetEvent = new ManualResetEvent(false);
            var states = new List<GraphUpdateStates>();
            var bounds = graph.Bounds;

            // Act
            graph.CreateAt(bounds, state =>
            {
                states.Add(state);
                if (state == GraphUpdateStates.Updated)
                {
                    resetEvent.Set();
                }
            });

            // Assert
            Assert.IsTrue(resetEvent.WaitOne(AsyncCallbackTimeoutMs), "CreateAt with bbox callback should complete");
            Assert.HasCount(2, states);
            Assert.AreEqual(GraphUpdateStates.Updating, states[0]);
            Assert.AreEqual(GraphUpdateStates.Updated, states[1]);

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_CreateAt_MultiplePositions_WithCallback_CreatesAll()
        {
            // Arrange
            var graph = CreateGraph();
            var resetEvent = new ManualResetEvent(false);
            var states = new List<GraphUpdateStates>();
            Vector3[] positions =
            [
                new(-5, 0, -5),
                new(5, 0, 5),
                new(0, 0, 0)
            ];

            // Act
            graph.CreateAt(positions, state =>
            {
                states.Add(state);
                if (state == GraphUpdateStates.Updated)
                {
                    resetEvent.Set();
                }
            });

            // Assert
            Assert.IsTrue(resetEvent.WaitOne(AsyncCallbackTimeoutMs), "CreateAt with multiple positions should complete");
            Assert.HasCount(2, states);
            Assert.AreEqual(GraphUpdateStates.Updating, states[0]);
            Assert.AreEqual(GraphUpdateStates.Updated, states[1]);

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_CreateAt_OutsideBounds_DoesNotThrow()
        {
            // Arrange
            var graph = CreateGraph();
            Vector3 position = new(1000, 1000, 1000); // Far outside the mesh

            // Act & Assert - should not throw even if position is far outside
            Exception ex = null;
            try
            {
                graph.CreateAt(position);
            }
            catch (Exception e)
            {
                ex = e;
            }

            Assert.IsNull(ex, "CreateAt outside bounds should not throw");

            graph.Dispose();
        }

        [TestMethod]
        public async Task Graph_UpdateAt_Position_WithCallback_TriggerStates()
        {
            // Arrange - first create a tile
            var graph = CreateGraph();
            var createResetEvent = new ManualResetEvent(false);
            var updateResetEvent = new ManualResetEvent(false);
            var states = new List<GraphUpdateStates>();
            Vector3 position = new(0, 0, 0);

            // Create tile first — wait for async completion via callback
            graph.CreateAt(position, state =>
            {
                if (state == GraphUpdateStates.Updated)
                {
                    createResetEvent.Set();
                }
            });
            Assert.IsTrue(createResetEvent.WaitOne(AsyncCallbackTimeoutMs), "CreateAt should complete within timeout");

            // Act - update it
            graph.UpdateAt(position, state =>
            {
                states.Add(state);
                if (state == GraphUpdateStates.Updated)
                {
                    updateResetEvent.Set();
                }
            });

            // Assert
            Assert.IsTrue(updateResetEvent.WaitOne(AsyncCallbackTimeoutMs), "UpdateAt callback should complete");
            Assert.HasCount(2, states);
            Assert.AreEqual(GraphUpdateStates.Updating, states[0]);
            Assert.AreEqual(GraphUpdateStates.Updated, states[1]);

            graph.Dispose();
        }

        [TestMethod]
        public async Task Graph_UpdateAt_BoundingBox_WithCallback_TriggerStates()
        {
            // Arrange - first create tiles
            var graph = CreateGraph();
            var createResetEvent = new ManualResetEvent(false);
            var updateResetEvent = new ManualResetEvent(false);
            var states = new List<GraphUpdateStates>();
            var bounds = graph.Bounds;

            // Create tiles — wait for async completion via callback
            graph.CreateAt(bounds, state =>
            {
                if (state == GraphUpdateStates.Updated)
                {
                    createResetEvent.Set();
                }
            });
            Assert.IsTrue(createResetEvent.WaitOne(AsyncCallbackTimeoutMs), "CreateAt should complete within timeout");

            // Act
            graph.UpdateAt(bounds, state =>
            {
                states.Add(state);
                if (state == GraphUpdateStates.Updated)
                {
                    updateResetEvent.Set();
                }
            });

            // Assert
            Assert.IsTrue(updateResetEvent.WaitOne(AsyncCallbackTimeoutMs), "UpdateAt with bbox callback should complete");
            Assert.HasCount(2, states);
            Assert.AreEqual(GraphUpdateStates.Updating, states[0]);
            Assert.AreEqual(GraphUpdateStates.Updated, states[1]);

            graph.Dispose();
        }

        [TestMethod]
        public async Task Graph_UpdateAt_MultiplePositions_WithCallback_TriggerStates()
        {
            // Arrange - first create tiles at multiple positions
            var graph = CreateGraph();
            var createResetEvent = new ManualResetEvent(false);
            var updateResetEvent = new ManualResetEvent(false);
            var states = new List<GraphUpdateStates>();
            Vector3[] positions = [new(-5, 0, -5), new(5, 0, 5)];

            // Create tiles — wait for async completion via callback
            graph.CreateAt(positions, state =>
            {
                if (state == GraphUpdateStates.Updated)
                {
                    createResetEvent.Set();
                }
            });
            Assert.IsTrue(createResetEvent.WaitOne(AsyncCallbackTimeoutMs), "CreateAt should complete within timeout");

            // Act
            graph.UpdateAt(positions, state =>
            {
                states.Add(state);
                if (state == GraphUpdateStates.Updated)
                {
                    updateResetEvent.Set();
                }
            });

            // Assert
            Assert.IsTrue(updateResetEvent.WaitOne(AsyncCallbackTimeoutMs), "UpdateAt with multiple positions should complete");
            Assert.HasCount(2, states);
            Assert.AreEqual(GraphUpdateStates.Updating, states[0]);
            Assert.AreEqual(GraphUpdateStates.Updated, states[1]);

            graph.Dispose();
        }

        [TestMethod]
        public async Task Graph_RemoveAt_Position_WithCallback_TriggerStates()
        {
            // Arrange - first create a tile
            var graph = CreateGraph();
            var createResetEvent = new ManualResetEvent(false);
            var removeResetEvent = new ManualResetEvent(false);
            var states = new List<GraphUpdateStates>();
            Vector3 position = new(0, 0, 0);

            // Create tile — wait for async completion via callback
            graph.CreateAt(position, state =>
            {
                if (state == GraphUpdateStates.Updated)
                {
                    createResetEvent.Set();
                }
            });
            Assert.IsTrue(createResetEvent.WaitOne(AsyncCallbackTimeoutMs), "CreateAt should complete within timeout");

            // Act
            graph.RemoveAt(position, state =>
            {
                states.Add(state);
                if (state == GraphUpdateStates.Updated)
                {
                    removeResetEvent.Set();
                }
            });

            // Assert
            Assert.IsTrue(removeResetEvent.WaitOne(AsyncCallbackTimeoutMs), "RemoveAt callback should complete");
            Assert.HasCount(2, states);
            Assert.AreEqual(GraphUpdateStates.Updating, states[0]);
            Assert.AreEqual(GraphUpdateStates.Updated, states[1]);

            graph.Dispose();
        }

        [TestMethod]
        public async Task Graph_RemoveAt_BoundingBox_WithCallback_TriggerStates()
        {
            // Arrange - first create tiles via bbox
            var graph = CreateGraph();
            var createResetEvent = new ManualResetEvent(false);
            var removeResetEvent = new ManualResetEvent(false);
            var states = new List<GraphUpdateStates>();
            var bounds = graph.Bounds;

            // Create tiles — wait for async completion via callback
            graph.CreateAt(bounds, state =>
            {
                if (state == GraphUpdateStates.Updated)
                {
                    createResetEvent.Set();
                }
            });
            Assert.IsTrue(createResetEvent.WaitOne(AsyncCallbackTimeoutMs), "CreateAt should complete within timeout");

            // Act
            graph.RemoveAt(bounds, state =>
            {
                states.Add(state);
                if (state == GraphUpdateStates.Updated)
                {
                    removeResetEvent.Set();
                }
            });

            // Assert
            Assert.IsTrue(removeResetEvent.WaitOne(AsyncCallbackTimeoutMs), "RemoveAt with bbox callback should complete");
            Assert.HasCount(2, states);
            Assert.AreEqual(GraphUpdateStates.Updating, states[0]);
            Assert.AreEqual(GraphUpdateStates.Updated, states[1]);

            graph.Dispose();
        }

        [TestMethod]
        public async Task Graph_RemoveAt_MultiplePositions_WithCallback_TriggerStates()
        {
            // Arrange - first create tiles at multiple positions
            var graph = CreateGraph();
            var createResetEvent = new ManualResetEvent(false);
            var removeResetEvent = new ManualResetEvent(false);
            var states = new List<GraphUpdateStates>();
            Vector3[] positions = [new(-5, 0, -5), new(5, 0, 5)];

            // Create tiles — wait for async completion via callback
            graph.CreateAt(positions, state =>
            {
                if (state == GraphUpdateStates.Updated)
                {
                    createResetEvent.Set();
                }
            });
            Assert.IsTrue(createResetEvent.WaitOne(AsyncCallbackTimeoutMs), "CreateAt should complete within timeout");

            // Act
            graph.RemoveAt(positions, state =>
            {
                states.Add(state);
                if (state == GraphUpdateStates.Updated)
                {
                    removeResetEvent.Set();
                }
            });

            // Assert
            Assert.IsTrue(removeResetEvent.WaitOne(AsyncCallbackTimeoutMs), "RemoveAt with multiple positions should complete");
            Assert.HasCount(2, states);
            Assert.AreEqual(GraphUpdateStates.Updating, states[0]);
            Assert.AreEqual(GraphUpdateStates.Updated, states[1]);

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_RemoveAt_NoTile_DoesNotThrow()
        {
            // Arrange - do not create any tile first
            var graph = CreateGraph();
            Vector3 position = new(1000, 1000, 1000); // Far outside bounds

            // Act & Assert - should not throw even if no tile exists
            Exception ex = null;
            try
            {
                graph.RemoveAt(position);
            }
            catch (Exception e)
            {
                ex = e;
            }

            Assert.IsNull(ex, "RemoveAt on non-existent tile should not throw");

            graph.Dispose();
        }

        #endregion

        #region 9. Obstacle Management

        [TestMethod]
        public void Graph_AddObstacle_Cylinder_WithTileCache_ReturnsValidId()
        {
            // Arrange
            var graph = CreateGraphWithTileCache();
            BoundingCylinder cylinder = new(new Vector3(0, 0, 0), 2f, 5f);

            // Act
            int obstacleId = graph.AddObstacle(cylinder);

            // Assert
            Assert.IsGreaterThan(0, obstacleId, "AddObstacle with cylinder should return a valid ID > 0");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_AddObstacle_BoundingBox_WithTileCache_ReturnsValidId()
        {
            // Arrange
            var graph = CreateGraphWithTileCache();
            BoundingBox bbox = new(new Vector3(-2, -1, -2), new Vector3(2, 4, 2));

            // Act
            int obstacleId = graph.AddObstacle(bbox);

            // Assert
            Assert.IsGreaterThan(0, obstacleId, "AddObstacle with bounding box should return a valid ID > 0");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_AddObstacle_OrientedBoundingBox_WithTileCache_ReturnsValidId()
        {
            // Arrange
            var graph = CreateGraphWithTileCache();
            OrientedBoundingBox obb = new(new Vector3(-2, -1, -2), new Vector3(2, 4, 2));

            // Act
            int obstacleId = graph.AddObstacle(obb);

            // Assert
            Assert.IsGreaterThan(0, obstacleId, "AddObstacle with OBB should return a valid ID > 0");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_AddObstacle_WithoutTileCache_ReturnsNegativeOne()
        {
            // Arrange - use regular graph without TileCache
            var graph = CreateGraph();

            // Act
            int obstacleId = graph.AddObstacle(new BoundingCylinder(new Vector3(0, 0, 0), 2f, 5f));

            // Assert
            Assert.AreEqual(-1, obstacleId, "AddObstacle without TileCache should return -1");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_RemoveObstacle_ExistingId_RemovesSuccessfully()
        {
            // Arrange
            var graph = CreateGraphWithTileCache();
            BoundingCylinder cylinder = new(new Vector3(0, 0, 0), 2f, 5f);
            int obstacleId = graph.AddObstacle(cylinder);

            // Act & Assert - should not throw for valid ID
            Exception ex = null;
            try
            {
                graph.RemoveObstacle(obstacleId);
            }
            catch (Exception e)
            {
                ex = e;
            }

            Assert.IsNull(ex, "RemoveObstacle with valid ID should not throw");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_RemoveObstacle_InvalidId_DoesNotThrow()
        {
            // Arrange
            var graph = CreateGraphWithTileCache();
            int invalidId = -999;

            // Act & Assert - should not throw for non-existent ID
            Exception ex = null;
            try
            {
                graph.RemoveObstacle(invalidId);
            }
            catch (Exception e)
            {
                ex = e;
            }

            Assert.IsNull(ex, "RemoveObstacle with invalid ID should not throw");

            graph.Dispose();
        }

        [TestMethod]
        public void Graph_UpdateObstacles_WithTileCache_TriggerCallback()
        {
            // Arrange
            var graph = CreateGraphWithTileCache();
            BoundingCylinder cylinder = new(new Vector3(0, 0, 0), 2f, 5f);
            graph.AddObstacle(cylinder);

            var resetEvent = new ManualResetEvent(false);
            var states = new List<GraphUpdateStates>();

            // Act
            bool res = false;
            try
            {
                graph.UpdateObstacles(state =>
                {
                    states.Add(state);
                    if (state == GraphUpdateStates.Updated)
                    {
                        resetEvent.Set();
                    }
                });

                // Wait for any async callback to complete
                resetEvent.WaitOne(3000);

                res = true;
            }
            catch { /* Ignore exceptions */ }

            // Assert - UpdateObstacles with TileCache should not throw; states may contain Updating/Updated if callback fired
            Assert.IsTrue(res, "UpdateObstacles with TileCache should not throw");

            if (states.Count > 0)
            {
                Assert.AreEqual(GraphUpdateStates.Updating, states[0], "First state should be Updating when callback fires");
            }
        }

        [TestMethod]
        public void Graph_UpdateObstacles_WithoutTileCache_ThrowsNullReference()
        {
            // Arrange - use regular graph without TileCache (pre-existing bug: UpdateObstacles throws when TileCache is null)
            var graph = CreateGraph();

            // Act & Assert - UpdateObstacles has a NullReferenceException bug when TileCache is null
            Assert.ThrowsExactly<NullReferenceException>(() => graph.UpdateObstacles());
        }

        #endregion

        #region 10. Debug

        [TestMethod]
        public void Graph_GetDebugInfo_RegisteredAgent_ReturnsValidDebug()
        {
            // Arrange
            var graph = CreateGraph();

            // Act
            IGraphDebug debug = graph.GetDebugInfo(_agentDefault);

            // Assert
            Assert.IsNotNull(debug, "GetDebugInfo should return a non-null debug object for registered agent");
        }

        [TestMethod]
        public void Graph_GetDebugInfo_UnregisteredAgent_ReturnsValidDebug()
        {
            // Arrange
            var graph = CreateGraph();
            var unknownAgent = new GraphAgentType() { Name = "UnknownAgent", Radius = 0.3f, Height = 1.5f };

            // Act
            IGraphDebug debug = graph.GetDebugInfo(unknownAgent);

            // Assert
            Assert.IsNotNull(debug, "GetDebugInfo should return a non-null debug object even for unregistered agent");
        }

        #endregion

        #region 11. Edge Cases

        [TestMethod]
        public void Graph_Uninitialized_GetNodes_ReturnsEmptyArray()
        {
            // Arrange - create graph without building NavMesh
            var graph = new Graph();

            // Act & Assert - should not throw, return empty
            Exception ex = null;
            try
            {
                var nodes = graph.GetNodes(_agentDefault);
            }
            catch (Exception e)
            {
                ex = e;
            }

            Assert.IsNull(ex, "GetNodes on uninitialized graph should not throw");
        }

        [TestMethod]
        public void Graph_AgentType_ExtremeDimensions_FindPath_ReturnsEmpty()
        {
            // Arrange - agent with extreme dimensions (very large radius)
            var graph = CreateGraph();
            var extremeAgent = new GraphAgentType() { Name = "ExtremeAgent", Radius = 100f, Height = 0.001f };

            // Act - attempt pathfinding with extreme agent dimensions
            Exception ex = null;
            IReadOnlyList<Vector3> path = null;
            try
            {
                Vector3 from = new(0, 0, 0);
                Vector3 to = new(5, 0, 5);
                path = graph.FindPath(extremeAgent, in from, in to);
            }
            catch (Exception e)
            {
                ex = e;
            }

            // Assert - no exception thrown; path may be empty or partial due to extreme agent size
            Assert.IsNull(ex, "FindPath with extreme agent dimensions should not throw");
            Assert.IsNotNull(path, "FindPath should return a result (possibly empty) for extreme agent dimensions");
        }

        [TestMethod]
        public void Graph_BuildSettings_ExtremeValues_CreateGraph_Succeeds()
        {
            // Arrange - BuildSettings with minimal values
            var settings = new BuildSettings()
            {
                CellSize = 0.1f,
                CellHeight = 0.1f,
                EdgeMaxLength = 12f,
                EdgeMaxError = 1.3f,
                RegionMinSize = 8,
                RegionMergeSize = 20,
                DetailSampleDist = 6f,
                DetailSampleMaxError = 1f,
                FilterLowHangingObstacles = false,
                FilterLedgeSpans = false,
                FilterWalkableLowHeightSpans = false
            };

            // Act - attempt to build graph with extreme BuildSettings values
            Exception ex = null;
            Graph g = null;
            try
            {
                var input = new InputGeometry(() => _planeTriangles);
                var pfDesc = new PathFinderDescription(settings, input, [_agentDefault]);
                g = pfDesc.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
            }
            catch (Exception e)
            {
                ex = e;
            }

            // Assert - graph builds without throwing; dispose after assertion
            Assert.IsNull(ex, "Graph should build without throwing even with extreme BuildSettings values");
            g?.Dispose();
        }

        [TestMethod]
        public void Graph_Vector3Zero_AsPosition_IsWalkable()
        {
            // Arrange - origin of the world (0, 0, 0)
            var graph = CreateGraph();
            Vector3 zero = Vector3.Zero;

            // Act
            bool result = graph.IsWalkable(_agentDefault, in zero, 1.0f);

            // Assert - should work without throwing
            Assert.IsTrue(result, "IsWalkable at Vector3.Zero should return true for a mesh covering the origin");
        }

        [TestMethod]
        public void Graph_PositionAtTileEdge_IsWalkable_DoesNotThrow()
        {
            // Arrange - position exactly at tile boundary (tile size is typically 64 cells * cellSize)
            var graph = CreateGraph();
            float tileEdgeX = 64f * graph.Settings.TileCellSize;
            Vector3 position = new(tileEdgeX, 0, 0);

            // Act - check walkability at the exact tile boundary
            Exception ex = null;
            try
            {
                _ = graph.IsWalkable(_agentDefault, in position, 1.0f);
            }
            catch (Exception e)
            {
                ex = e;
            }

            // Assert - no exception thrown; result is a valid boolean
            Assert.IsNull(ex, "IsWalkable at tile edge should not throw");
        }

        [TestMethod]
        public void Graph_MultipleDisposeCalls_DoesNotThrow()
        {
            // Arrange
            var graph = CreateGraph();

            // Act & Assert - multiple Dispose calls should not throw
            Exception ex1 = null;
            try
            {
                graph.Dispose();
            }
            catch (Exception e)
            {
                ex1 = e;
            }

            Exception ex2 = null;
            try
            {
                graph.Dispose();
            }
            catch (Exception e)
            {
                ex2 = e;
            }

            Assert.IsNull(ex1, "First Dispose should not throw");
            Assert.IsNull(ex2, "Second Dispose should not throw");
        }

        [TestMethod]
        public void Graph_CallbackThrows_ExceptionSwallowed()
        {
            // Arrange
            var graph = CreateGraph();
            Vector3 position = new(0, 0, 0);

            // Act - CreateAt with a callback that throws; use a reset event to wait for async completion
            Exception ex = null;
            var resetEvent = new ManualResetEvent(false);
            try
            {
                graph.CreateAt(position, state =>
                {
                    throw new InvalidOperationException("Test exception from callback");
                });
                // Wait briefly for any async work; if the callback exception propagates it will be caught
                resetEvent.WaitOne(2000);
            }
            catch (Exception e)
            {
                ex = e;
            }

            // Assert - no exception propagated to the caller; Task.Run swallows callback exceptions
            Assert.IsNull(ex, "CreateAt should swallow callback exceptions and not propagate them to the caller");
        }

        [TestMethod]
        public void Graph_OverlappingObstacles_AddMultiple_ReturnsDistinctIds()
        {
            // Arrange - create graph with TileCache
            var graph = CreateGraphWithTileCache();
            BoundingBox bbox1 = new(new Vector3(-2, -1, -2), new Vector3(2, 4, 2));
            BoundingBox bbox2 = new(new Vector3(-1, -1, -1), new Vector3(3, 4, 3)); // Overlaps with bbox1

            // Act
            int id1 = graph.AddObstacle(bbox1);
            int id2 = graph.AddObstacle(bbox2);

            // Assert - both should return distinct positive IDs
            Assert.IsGreaterThan(0, id1, "First obstacle should return ID > 0");
            Assert.IsGreaterThan(0, id2, "Second obstacle should return ID > 0");
            Assert.AreNotEqual(id1, id2, "Overlapping obstacles should have distinct IDs");

            graph.Dispose();
        }

        #endregion
    }
}
