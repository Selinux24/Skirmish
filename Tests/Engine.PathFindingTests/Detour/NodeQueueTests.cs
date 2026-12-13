using System;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFindingTests.Detour
{
    [TestClass]
    public sealed class NodeQueueTests
    {
        private static Node MakeNode(int total) => new() { Total = total };

        [TestMethod]
        public void Constructor_SetsCapacity()
        {
            using var queue = new NodeQueue(10);
            Assert.AreEqual(10, queue.GetCapacity());
        }

        [TestMethod]
        public void Empty_ReturnsTrueWhenNoNodes()
        {
            using var queue = new NodeQueue(4);
            Assert.IsTrue(queue.Empty());
        }

        [TestMethod]
        public void Push_Pop_ExtractsInMinHeapOrder()
        {
            using var queue = new NodeQueue(4);

            queue.Push(MakeNode(3));
            queue.Push(MakeNode(1));
            queue.Push(MakeNode(2));

            Assert.IsFalse(queue.Empty());
            Assert.AreEqual(1f, queue.Pop().Total);
            Assert.AreEqual(2f, queue.Pop().Total);
            Assert.AreEqual(3f, queue.Pop().Total);
            Assert.IsTrue(queue.Empty());
        }

        [TestMethod]
        public void Top_ReturnsLowestTotalNode()
        {
            using var queue = new NodeQueue(4);

            queue.Push(MakeNode(5));
            queue.Push(MakeNode(2));

            Assert.AreEqual(2f, queue.Top().Total);
        }

        [TestMethod]
        public void Clear_ResetsQueue()
        {
            using var queue = new NodeQueue(4);
            queue.Push(MakeNode(1));

            queue.Clear();
            Assert.IsTrue(queue.Empty());
        }

        [TestMethod]
        public void Modify_ReheapifiesUpdatedNode()
        {
            using var queue = new NodeQueue(4);

            var low = MakeNode(1);
            var high = MakeNode(9);
            queue.Push(low);
            queue.Push(high);

            low.Total = 8f;
            queue.Modify(low);

            Assert.AreEqual(8f, queue.Top().Total, "The updated node should now be the minimum.");
        }

        [TestMethod]
        public void GetMemUsed_ThrowsForManagedQueueType()
        {
            using var queue = new NodeQueue(4);

            // GetMemUsed calls Marshal.SizeOf on the queue instance itself, which .NET
            // rejects for managed reference types.
            Assert.ThrowsExactly<ArgumentException>(() => queue.GetMemUsed());
        }

        [TestMethod]
        public void Dispose_FreesHeapButKeepsCapacity()
        {
            var queue = new NodeQueue(4);
            queue.Dispose();

            Assert.AreEqual(4, queue.GetCapacity());
        }
    }
}