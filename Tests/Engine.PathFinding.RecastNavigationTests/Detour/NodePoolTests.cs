using System;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class NodePoolTests
    {
        [TestMethod]
        public void Constructor_ThrowsForExcessiveMaxNodes()
        {
            Assert.ThrowsExactly<ArgumentException>(() => new NodePool(1 << 24, 4));
        }

        [TestMethod]
        public void Constructor_SetsMaxNodes()
        {
            using var pool = new NodePool(8, 4);
            Assert.AreEqual(8, pool.MaxNodes);
        }

        [TestMethod]
        public void AllocateNode_FindNode_RoundTrips()
        {
            using var pool = new NodePool(8, 4);

            var node = pool.AllocateNode(5, 0);
            Assert.IsNotNull(node);
            Assert.AreEqual(5, node.Ref);
            Assert.AreEqual(0, node.State);

            Assert.AreSame(node, pool.FindNode(5, 0));
        }

        [TestMethod]
        public void AllocateNode_ReturnsExistingNodeForSameRefAndState()
        {
            using var pool = new NodePool(8, 4);

            var first = pool.AllocateNode(3, 1);
            var second = pool.AllocateNode(3, 1);

            Assert.AreSame(first, second);
        }

        [TestMethod]
        public void FindNode_ReturnsNullWhenAbsent()
        {
            using var pool = new NodePool(8, 4);
            Assert.IsNull(pool.FindNode(42, 0));
        }

        [TestMethod]
        public void FindNodes_ReturnsMatchingReferences()
        {
            using var pool = new NodePool(8, 4);

            pool.AllocateNode(7, 0);
            pool.AllocateNode(7, 1);
            pool.AllocateNode(8, 0);

            var (nodes, count) = pool.FindNodes(7, 4);

            Assert.AreEqual(2, count);
            Assert.AreEqual(7, nodes[0].Ref);
            Assert.AreEqual(7, nodes[1].Ref);
        }

        [TestMethod]
        public void GetNodeIdx_and_GetNodeAtIdx_AreInverse()
        {
            using var pool = new NodePool(8, 4);

            var node = pool.AllocateNode(5, 0);

            int nullIdx = pool.GetNodeIdx(null);
            Assert.AreEqual(0, nullIdx);
            Assert.AreEqual(1, pool.GetNodeIdx(node));
            Assert.AreSame(node, pool.GetNodeAtIdx(1));
            Assert.IsNull(pool.GetNodeAtIdx(0));
        }

        [TestMethod]
        public void IsInClosedList_ReflectsNodeState()
        {
            using var pool = new NodePool(8, 4);

            var node = pool.AllocateNode(9, 0);
            Assert.IsFalse(pool.IsInClosedList(9, 4));

            node.SetClosed();
            Assert.IsTrue(pool.IsInClosedList(9, 4));
        }

        [TestMethod]
        public void AllocateNode_ReturnsNullWhenPoolIsFull()
        {
            using var pool = new NodePool(1, 4);

            Assert.IsNotNull(pool.AllocateNode(1, 0));
            Assert.IsNull(pool.AllocateNode(2, 0));
        }

        [TestMethod]
        public void Clear_ResetsPool()
        {
            using var pool = new NodePool(8, 4);

            pool.AllocateNode(5, 0);
            pool.Clear();

            Assert.IsNull(pool.FindNode(5, 0));
        }
    }
}