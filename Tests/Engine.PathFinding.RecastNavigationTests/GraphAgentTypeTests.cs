using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// GraphAgentType tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class GraphAgentTypeTests
    {
        /// <summary>
        /// The default agent carries the documented default values.
        /// </summary>
        [TestMethod]
        public void Default_HasExpectedValues()
        {
            var agent = GraphAgentType.Default;

            Assert.AreEqual("Graph-Agent", agent.Name);
            Assert.AreEqual(2.0f, agent.Height);
            Assert.AreEqual(0.6f, agent.Radius);
            Assert.AreEqual(0.9f, agent.MaxClimb);
            Assert.AreEqual(45.0f, agent.MaxSlope);
        }

        /// <summary>
        /// The constructor applies base and agent defaults.
        /// </summary>
        [TestMethod]
        public void Constructor_AppliesBaseAndAgentDefaults()
        {
            var agent = new GraphAgentType();

            Assert.AreEqual("Agent", agent.Name);
            Assert.AreEqual(2.0f, agent.Height);
            Assert.AreEqual(0.6f, agent.Radius);
            Assert.AreEqual(0.9f, agent.MaxClimb);
            Assert.AreEqual(45.0f, agent.MaxSlope);
            Assert.IsInstanceOfType<BasicQueryFilter>(agent.PathFilter);
        }

        /// <summary>
        /// Property setters update the agent values.
        /// </summary>
        [TestMethod]
        public void Setters_UpdateValues()
        {
            var agent = new GraphAgentType
            {
                Name = "Guard",
                Height = 1.8f,
                Radius = 0.4f,
                MaxClimb = 0.5f,
                MaxSlope = 30.0f,
            };

            Assert.AreEqual("Guard", agent.Name);
            Assert.AreEqual(1.8f, agent.Height);
            Assert.AreEqual(0.4f, agent.Radius);
            Assert.AreEqual(0.5f, agent.MaxClimb);
            Assert.AreEqual(30.0f, agent.MaxSlope);
        }

        /// <summary>
        /// Agents with equal values are equal.
        /// </summary>
        [TestMethod]
        public void Equals_SameValuesAreEqual()
        {
            var a = new GraphAgentType { Name = "Unit", Height = 2.0f, Radius = 0.6f, MaxClimb = 0.9f, MaxSlope = 45.0f };
            var b = new GraphAgentType { Name = "Unit", Height = 2.0f, Radius = 0.6f, MaxClimb = 0.9f, MaxSlope = 45.0f };

            Assert.IsTrue(a.Equals(b));
            Assert.IsTrue(b.Equals(a));
        }

        /// <summary>
        /// Any differing field makes agents unequal.
        /// </summary>
        [TestMethod]
        public void Equals_DifferingValuesAreNotEqual()
        {
            var reference = new GraphAgentType { Name = "Unit", Height = 2.0f, Radius = 0.6f, MaxClimb = 0.9f, MaxSlope = 45.0f };

            Assert.IsFalse(reference.Equals(new GraphAgentType { Name = "Other", Height = 2.0f, Radius = 0.6f, MaxClimb = 0.9f, MaxSlope = 45.0f }), "Name must matter");
            Assert.IsFalse(reference.Equals(new GraphAgentType { Name = "Unit", Height = 3.0f, Radius = 0.6f, MaxClimb = 0.9f, MaxSlope = 45.0f }), "Height must matter");
            Assert.IsFalse(reference.Equals(new GraphAgentType { Name = "Unit", Height = 2.0f, Radius = 0.3f, MaxClimb = 0.9f, MaxSlope = 45.0f }), "Radius must matter");
            Assert.IsFalse(reference.Equals(new GraphAgentType { Name = "Unit", Height = 2.0f, Radius = 0.6f, MaxClimb = 0.4f, MaxSlope = 45.0f }), "MaxClimb must matter");
            Assert.IsFalse(reference.Equals(new GraphAgentType { Name = "Unit", Height = 2.0f, Radius = 0.6f, MaxClimb = 0.9f, MaxSlope = 60.0f }), "MaxSlope must matter");
        }

        /// <summary>
        /// Null and unrelated objects are not equal.
        /// </summary>
        [TestMethod]
        public void Equals_NullAndForeignObjectsAreNotEqual()
        {
            var agent = new GraphAgentType();

            Assert.IsFalse(agent.Equals(null));
            Assert.IsFalse(agent.Equals("Graph-Agent"));
        }

        /// <summary>
        /// Equal agents produce the same hash code.
        /// </summary>
        [TestMethod]
        public void GetHashCode_EqualAgentsShareHashCode()
        {
            var a = new GraphAgentType { Name = "Unit", Height = 2.0f, Radius = 0.6f, MaxClimb = 0.9f, MaxSlope = 45.0f };
            var b = new GraphAgentType { Name = "Unit", Height = 2.0f, Radius = 0.6f, MaxClimb = 0.9f, MaxSlope = 45.0f };

            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
        }
    }
}