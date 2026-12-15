using Engine.Mathematics;
using Engine.PathFinding.AStar;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.AStarTests
{
    /// <summary>
    /// Tests for <see cref="GridNodeFile"/> node serialization mapping.
    /// </summary>
    [TestClass]
    public class GridNodeFileTests
    {
        private static GridNode Sample() => new(
            new Vector3(10, 1, 10), new Vector3(0, 1, 10),
            new Vector3(0, 1, 0), new Vector3(10, 1, 0),
            new Vector3(5, 1, 5), 3f)
        {
            State = GridNodeStates.Closed,
        };

        [TestMethod]
        public void FromNode_CopiesAllFields()
        {
            var node = Sample();

            var file = GridNodeFile.FromNode(node);

            Assert.AreEqual(GridNodeStates.Closed, file.State);
            Assert.AreEqual(3f, file.TotalCost);
            Assert.AreEqual(new Vector3(10, 1, 10), file.NorthEast);
            Assert.AreEqual(new Vector3(0, 1, 0), file.SouthWest);
            Assert.AreEqual(new Vector3(5, 1, 5), file.Center);
        }

        [TestMethod]
        public void FromFile_RebuildsNodeWithState()
        {
            var file = GridNodeFile.FromNode(Sample());

            var node = GridNodeFile.FromFile(file);

            Assert.AreEqual(GridNodeStates.Closed, node.State, "State must survive the round trip");
            Assert.AreEqual(3f, node.TotalCost);
            Assert.AreEqual(new Vector3(10, 1, 10), node.NorthEast);
            Assert.AreEqual(new Vector3(5, 1, 5), node.Center);
        }
    }
}