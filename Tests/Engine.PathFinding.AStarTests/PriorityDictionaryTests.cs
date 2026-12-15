using Engine.PathFinding.AStar;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections;
using System.Collections.Generic;

namespace Engine.PathFinding.AStarTests
{
    /// <summary>
    /// Tests for the min-heap <see cref="PriorityDictionary{TValue, TPriority}"/>.
    /// </summary>
    [TestClass]
    public class PriorityDictionaryTests
    {
        /// <summary>
        /// Reverses comparison so the highest priority sits at the root.
        /// </summary>
        private sealed class ReverseComparer : IComparer<int>
        {
            public int Compare(int x, int y) => y.CompareTo(x);
        }

        [TestMethod]
        public void DefaultCapacity_IsSixteen()
        {
            var queue = new PriorityDictionary<int, int>();

            Assert.AreEqual(16, queue.Capacity);
            Assert.AreEqual(0, queue.Count);
        }

        [TestMethod]
        public void EnqueueDequeue_ReturnsLowestPriorityFirst()
        {
            var queue = new PriorityDictionary<string, int>();
            queue.Enqueue("a", 5);
            queue.Enqueue("b", 3);
            queue.Enqueue("c", 9);

            Assert.AreEqual("b", queue.Dequeue().Value);
            Assert.AreEqual("a", queue.Dequeue().Value);
            Assert.AreEqual("c", queue.Dequeue().Value);
        }

        [TestMethod]
        public void Peek_ReturnsLowestPriorityWithoutRemoving()
        {
            var queue = new PriorityDictionary<string, int>();
            queue.Enqueue("b", 3);
            queue.Enqueue("a", 5);

            Assert.AreEqual("b", queue.Peek().Value);
            Assert.AreEqual(2, queue.Count, "Peek must not remove");
        }

        [TestMethod]
        public void Dequeue_EmptyQueue_Throws()
        {
            var queue = new PriorityDictionary<int, int>();

            Assert.ThrowsExactly<InvalidOperationException>(() => queue.Dequeue());
        }

        [TestMethod]
        public void Peek_EmptyQueue_Throws()
        {
            var queue = new PriorityDictionary<int, int>();

            Assert.ThrowsExactly<InvalidOperationException>(() => queue.Peek());
        }

        [TestMethod]
        public void Remove_ExistingItem_RemovesIt()
        {
            var queue = new PriorityDictionary<string, int>();
            queue.Enqueue("a", 1);
            queue.Enqueue("b", 2);

            queue.Remove("a");

            Assert.AreEqual(1, queue.Count);
            Assert.IsFalse(queue.Contains("a"));
            Assert.IsTrue(queue.Contains("b"));
        }

        [TestMethod]
        public void Remove_MissingItem_Throws()
        {
            var queue = new PriorityDictionary<string, int>();
            queue.Enqueue("a", 1);

            Assert.ThrowsExactly<InvalidOperationException>(() => queue.Remove("missing"));
        }

        [TestMethod]
        public void Remove_WithCustomComparer_UsesIt()
        {
            var queue = new PriorityDictionary<string, int>();
            queue.Enqueue("abc", 1);

            // A comparer that only matches the first character removes "abc" via "ax".
            queue.Remove("ax", new FirstCharComparer());

            Assert.AreEqual(0, queue.Count);
        }

        private sealed class FirstCharComparer : IEqualityComparer
        {
            public new bool Equals(object x, object y)
            {
                return x?.ToString()[0] == y?.ToString()[0];
            }

            public int GetHashCode(object obj) => obj.ToString()[0];
        }

        [TestMethod]
        public void Clear_ResetsCount()
        {
            var queue = new PriorityDictionary<int, int>();
            queue.Enqueue(1, 1);
            queue.Enqueue(2, 2);

            queue.Clear();

            Assert.AreEqual(0, queue.Count);
        }

        [TestMethod]
        public void Capacity_SetterBelowDefault_FloorsToDefault()
        {
            var queue = new PriorityDictionary<int, int>
            {
                Capacity = 5
            };

            Assert.AreEqual(16, queue.Capacity, "Capacity cannot drop below the default");
        }

        [TestMethod]
        public void Capacity_SetterBelowCount_Throws()
        {
            var queue = new PriorityDictionary<int, int>();
            for (int i = 0; i < 20; i++)
            {
                queue.Enqueue(i, i);
            }

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => queue.Capacity = 1);
        }

        [TestMethod]
        public void ToArray_ReturnsEnqueuedItems()
        {
            var queue = new PriorityDictionary<string, int>();
            queue.Enqueue("a", 2);
            queue.Enqueue("b", 1);

            var items = queue.ToArray();

            Assert.HasCount(2, items);
            Assert.AreEqual("b", items[0].Value, "Min priority comes first");
        }

        [TestMethod]
        public void CopyTo_ValidDestination_CopiesItems()
        {
            var queue = new PriorityDictionary<string, int>();
            queue.Enqueue("a", 1);
            queue.Enqueue("b", 2);

            var destination = new PriorityDictionaryItem<string, int>[4];
            queue.CopyTo(destination, 1);

            Assert.AreEqual("a", destination[1].Value);
            Assert.AreEqual("b", destination[2].Value);
        }

        [TestMethod]
        public void CopyTo_NullArray_Throws()
        {
            var queue = new PriorityDictionary<int, int>();
            queue.Enqueue(1, 1);

            Assert.ThrowsExactly<ArgumentNullException>(() => queue.CopyTo(null, 0));
        }

        [TestMethod]
        public void CopyTo_NegativeIndex_Throws()
        {
            var queue = new PriorityDictionary<int, int>();
            queue.Enqueue(1, 1);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => queue.CopyTo(new PriorityDictionaryItem<int, int>[4], -1));
        }

        [TestMethod]
        public void CopyTo_IndexBeyondLength_Throws()
        {
            var queue = new PriorityDictionary<int, int>();
            queue.Enqueue(1, 1);

            Assert.ThrowsExactly<ArgumentException>(() => queue.CopyTo(new PriorityDictionaryItem<int, int>[2], 2));
        }

        [TestMethod]
        public void CopyTo_InsufficientSpace_Throws()
        {
            var queue = new PriorityDictionary<int, int>();
            queue.Enqueue(1, 1);
            queue.Enqueue(2, 2);

            Assert.ThrowsExactly<ArgumentException>(() => queue.CopyTo(new PriorityDictionaryItem<int, int>[2], 1));
        }

        [TestMethod]
        public void GetEnumerator_YieldsAllItems()
        {
            var queue = new PriorityDictionary<string, int>();
            queue.Enqueue("a", 2);
            queue.Enqueue("b", 1);

            var values = new List<string>();
            foreach (var item in queue)
            {
                values.Add(item.Value);
            }

            Assert.HasCount(2, values);
            Assert.AreEqual("b", values[0]);
        }

        [TestMethod]
        public void IsSynchronized_IsFalse()
        {
            var queue = new PriorityDictionary<int, int>();

            Assert.IsFalse(((ICollection)queue).IsSynchronized);
        }

        [TestMethod]
        public void CustomDescendingComparer_DequeuesHighestFirst()
        {
            var queue = new PriorityDictionary<int, int>(new ReverseComparer());
            queue.Enqueue(5, 5);
            queue.Enqueue(3, 3);
            queue.Enqueue(9, 9);

            Assert.AreEqual(9, queue.Dequeue().Value);
            Assert.AreEqual(5, queue.Dequeue().Value);
            Assert.AreEqual(3, queue.Dequeue().Value);
        }

        [TestMethod]
        public void Item_ExposesValueAndPriority()
        {
            var queue = new PriorityDictionary<string, int>();
            queue.Enqueue("x", 7);

            var item = queue.Peek();

            Assert.AreEqual("x", item.Value);
            Assert.AreEqual(7, item.Priority);
            Assert.Contains("Priority", item.ToString());
        }
    }
}