using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class NodeTests
    {
        [TestMethod]
        public void Properties_StoreAndQueryValues()
        {
            var node = new Node
            {
                Pos = new Vector3(1, 2, 3),
                Cost = 4f,
                Total = 5f,
                PIdx = 6,
                State = 7,
                Ref = 8,
                Flags = NodeFlagTypes.Open,
            };

            Assert.AreEqual(1f, node.Pos.X);
            Assert.AreEqual(4f, node.Cost);
            Assert.AreEqual(5f, node.Total);
            Assert.AreEqual(6, node.PIdx);
            Assert.AreEqual(7, node.State);
            Assert.AreEqual(8, node.Ref);
        }

        [TestMethod]
        public void IsOpen_and_IsClosed_ReflectFlags()
        {
            var node = new Node();

            node.SetOpened();
            Assert.IsTrue(node.IsOpen);
            Assert.IsFalse(node.IsClosed);

            node.SetClosed();
            Assert.IsFalse(node.IsOpen);
            Assert.IsTrue(node.IsClosed);
        }

        [TestMethod]
        public void SetOpened_ClearsClosedFlag()
        {
            var node = new Node { Flags = NodeFlagTypes.Closed };
            node.SetOpened();

            Assert.IsTrue(node.IsOpen);
            Assert.IsFalse(node.IsClosed);
        }

        [TestMethod]
        public void SetClosed_ClearsOpenFlag()
        {
            var node = new Node { Flags = NodeFlagTypes.Open };
            node.SetClosed();

            Assert.IsFalse(node.IsOpen);
            Assert.IsTrue(node.IsClosed);
        }

        [TestMethod]
        public void RemoveOpened_and_RemoveClosed_ClearRespectiveFlag()
        {
            var node = new Node { Flags = NodeFlagTypes.Open };
            node.RemoveOpened();
            Assert.IsFalse(node.IsOpen);

            node.Flags = NodeFlagTypes.Closed;
            node.RemoveClosed();
            Assert.IsFalse(node.IsClosed);
        }

        [TestMethod]
        public void Clear_ResetsAllFlags()
        {
            var node = new Node { Flags = NodeFlagTypes.Open | NodeFlagTypes.Closed };
            node.Clear();

            Assert.AreEqual(NodeFlagTypes.None, node.Flags);
            Assert.IsFalse(node.IsOpen);
            Assert.IsFalse(node.IsClosed);
        }
    }
}