using Engine.PathFinding.AStar;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Engine.PathFinding.AStarTests
{
    /// <summary>
    /// Tests the A* pathfinder factory. Groups are not supported yet.
    /// </summary>
    [TestClass()]
    public class AStarPathFinderTests
    {
        [TestMethod]
        public void Backend_NameAndCapabilities()
        {
            IPathFinder backend = new AStarPathFinder();

            Assert.AreEqual("AStar", backend.Name);
            Assert.IsFalse(backend.SupportsGroups);
        }

        [TestMethod]
        public void CreateSettings_ReturnsGridSettings()
        {
            Assert.IsInstanceOfType<GridGenerationSettings>(new AStarPathFinder().CreateSettings());
        }

        [TestMethod]
        public void CreateGeometryInput_ReturnsGridInput()
        {
            Assert.IsInstanceOfType<GridInput>(new AStarPathFinder().CreateGeometryInput(() => []));
        }

        [TestMethod]
        public void Groups_ThrowNotSupported()
        {
            IPathFinder backend = new AStarPathFinder();

            Assert.Throws<NotSupportedException>(() => backend.CreateGroupManaged(null, new AgentType(), 1));
            Assert.Throws<NotSupportedException>(() => backend.CreateGroupCustom(null, new AgentType(), 1));
        }
    }
}