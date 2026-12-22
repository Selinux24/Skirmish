using Engine.Mathematics;
using Engine.PathFinding;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;

namespace Engine.PathFindingTests
{
    /// <summary>
    /// Tests for groups, settings and debug data
    /// </summary>
    [TestClass()]
    public class GroupTests
    {
        [TestMethod()]
        public void GroupManagerUpdatesAllGroups()
        {
            var manager = new GroupManager<FakeAgentSettings>();
            var g1 = new FakeGroup();
            var g2 = new FakeGroup();

            manager.Add(g1);
            manager.Add(g2);

            var time = new Mock<IGameTime>().Object;
            manager.Update(time);

            Assert.AreEqual(1, g1.UpdateCalls);
            Assert.AreEqual(1, g2.UpdateCalls);
            Assert.AreSame(time, g1.LastGameTime);
        }

        [TestMethod()]
        public void GroupManagerWithoutGroups_UpdateIsNoOp()
        {
            var manager = new GroupManager<FakeAgentSettings>();
            var time = new Mock<IGameTime>();

            manager.Update(time.Object);

            // An empty manager must not touch the game time: a true no-op.
            Assert.IsEmpty(time.Invocations);
        }

        [TestMethod()]
        public void GroupManagerRemove_StopsUpdatingRemovedGroup()
        {
            var manager = new GroupManager<FakeAgentSettings>();
            var g1 = new FakeGroup();
            var g2 = new FakeGroup();

            manager.Add(g1);
            manager.Add(g2);

            Assert.IsTrue(manager.Remove(g1));
            Assert.IsFalse(manager.Remove(g1));

            manager.Update(new Mock<IGameTime>().Object);

            Assert.AreEqual(0, g1.UpdateCalls);
            Assert.AreEqual(1, g2.UpdateCalls);
        }

        [TestMethod()]
        public void GroupSettingsProperties()
        {
            var agent = new TestAgentType();
            var settings = new GroupSettings<TestAgentType>(agent, 10);

            Assert.AreSame(agent, settings.Agent);
            Assert.AreEqual(10, settings.MaxAgents);

            settings.MaxAgents = 20;
            Assert.AreEqual(20, settings.MaxAgents);
        }

        [TestMethod()]
        public void GraphDebugDataCollectionProperties()
        {
            var data = new Dictionary<Color4, Vector3[]>
            {
                [new Color4(1f, 0f, 0f, 1f)] = [new Vector3(0f, 0f, 0f)]
            };
            var collection = new GraphDebugDataCollection("debug", Topology.TriangleList, data, "trace");

            Assert.AreEqual("debug", collection.Name);
            Assert.AreEqual(Topology.TriangleList, collection.Topology);
            Assert.HasCount(1, collection.Data);
            Assert.AreEqual("trace", collection.Trace);

            collection.Name = "other";
            collection.Topology = Topology.LineList;
            collection.Trace = null;

            Assert.AreEqual("other", collection.Name);
            Assert.AreEqual(Topology.LineList, collection.Topology);
            Assert.IsNull(collection.Trace);
        }

        [TestMethod()]
        public void AgentTypeDefaults()
        {
            var agent = new TestAgentType();

            Assert.AreEqual("Agent", agent.Name);
            Assert.AreEqual(2.0f, agent.Height);
            Assert.IsInstanceOfType<BasicQueryFilter>(agent.PathFilter);
        }

        [TestMethod()]
        public void AgentTypeProperties()
        {
            var agent = new TestAgentType
            {
                Name = "Soldier",
                Height = 1.75f,
                Radius = 0.3f
            };

            Assert.AreEqual("Soldier", agent.Name);
            Assert.AreEqual(1.75f, agent.Height);
            Assert.AreEqual(0.3f, agent.Radius);
        }

        [TestMethod()]
        public void AgentTypeEquality()
        {
            var a1 = new TestAgentType();
            var a2 = new TestAgentType();
            a1.Name = "Soldier";
            a2.Name = "Soldier";

            Assert.IsTrue(a1.Equals(a2));
            Assert.IsTrue(a2.Equals(a1));
            Assert.AreEqual(a1.GetHashCode(), a2.GetHashCode());

            Assert.IsFalse(a1.Equals(null));
            Assert.IsFalse(a1.Equals("not an agent"));

            var a3 = new TestAgentType
            {
                Name = "Archer"
            };
            Assert.IsFalse(a1.Equals(a3));

            a2.Height = 3f;
            Assert.IsFalse(a1.Equals(a2));
        }

        [TestMethod()]
        public void FakeGraphDebugExposesGraphAndAgent()
        {
            var graph = new FakeGraph();
            var agent = new TestAgentType();
            var debug = new FakeGraphDebug(graph, agent);

            Assert.AreSame(graph, debug.Graph);
            Assert.AreSame(agent, debug.Agent);
            Assert.HasCount(1, debug.GetAvailableDebugInformation());
        }

        [TestMethod()]
        public void FakeGraphNodeContains()
        {
            var node = new FakeGraphNode(1, new Vector3(5f, 0f, 5f));

            Assert.AreEqual(1, node.Id);
            Assert.AreEqual(1f, node.TotalCost);
            Assert.IsTrue(node.Contains(new Vector3(5f, 0f, 5f)));
            Assert.IsFalse(node.Contains(new Vector3(0f, 0f, 0f)));
            Assert.HasCount(1, node.GetPoints());
        }
    }
}