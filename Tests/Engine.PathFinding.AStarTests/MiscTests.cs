using System;
using Engine.Mathematics;
using Engine.PathFinding.AStar;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.AStarTests
{
    /// <summary>
    /// Tests for the small AStar enums and default settings.
    /// </summary>
    [TestClass]
    public class MiscTests
    {
        [TestMethod]
        public void HeuristicMethods_HasFiveMembers()
        {
            Assert.HasCount(5, Enum.GetValues<HeuristicMethods>());
        }

        [TestMethod]
        public void GridNodeStates_HasExpectedValues()
        {
            Assert.AreEqual(0, (int)GridNodeStates.None);
            Assert.AreEqual(1, (int)GridNodeStates.Clear);
            Assert.AreEqual(2, (int)GridNodeStates.Closed);
        }

        [TestMethod]
        public void GridGenerationSettings_HasDefaults()
        {
            var settings = new GridGenerationSettings();

            Assert.AreEqual(10f, settings.NodeSize);
            Assert.AreEqual(MathUtils.PiOver4, settings.NodeInclination);
            Assert.IsNull(settings.Bounds, "Bounds default to null");
        }

        [TestMethod]
        public void GridAgentType_HasDefaults()
        {
            var agent = new GridAgentType();

            Assert.AreEqual("Agent", agent.Name);
            Assert.AreEqual(2.0f, agent.Height);
            Assert.IsNotNull(agent.PathFilter);
        }
    }
}