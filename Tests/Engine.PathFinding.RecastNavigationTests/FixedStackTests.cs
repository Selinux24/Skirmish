using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// FixedStack tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class FixedStackTests
    {
        /// <summary>
        /// Capacity is stored and the stack starts empty.
        /// </summary>
        [TestMethod]
        public void Constructor_StoresCapacityAndStartsEmpty()
        {
            var stack = new FixedStack<int>(4);

            Assert.AreEqual(4, stack.Capacity);
            Assert.AreEqual(0, stack.Count);
            Assert.IsEmpty(stack.ToArray());
        }

        /// <summary>
        /// Zero and negative capacities are rejected.
        /// </summary>
        [TestMethod]
        public void Constructor_RejectsZeroAndNegativeCapacity()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new FixedStack<int>(0));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new FixedStack<int>(-3));
        }

        /// <summary>
        /// Push succeeds until capacity is reached, then fails.
        /// </summary>
        [TestMethod]
        public void Push_FillsToCapacityAndRejectsOverflow()
        {
            var stack = new FixedStack<int>(2);

            Assert.IsTrue(stack.Push(1));
            Assert.IsTrue(stack.Push(2));
            Assert.IsFalse(stack.Push(3), "A full stack must reject pushes");

            Assert.AreEqual(2, stack.Count);
            Assert.AreEqual(2, stack[1]);
        }

        /// <summary>
        /// The indexer reads and writes elements.
        /// </summary>
        [TestMethod]
        public void Indexer_ReadsAndWritesElements()
        {
            var stack = new FixedStack<int>(3);
            stack.Push(7);

            Assert.AreEqual(7, stack[0]);

            stack[0] = 9;
            Assert.AreEqual(9, stack.Peek());
        }

        /// <summary>
        /// PushRange pushes up to capacity and reports the pushed count.
        /// </summary>
        [TestMethod]
        public void PushRange_StopsAtCapacity()
        {
            var stack = new FixedStack<int>(3);
            int[] items = [1, 2, 3, 4, 5];

            Assert.AreEqual(3, stack.PushRange(items));
            Assert.HasCount(3, stack.ToArray());
            Assert.AreEqual(3, stack[2]);
        }

        /// <summary>
        /// PushRange over a span pushes elements in order.
        /// </summary>
        [TestMethod]
        public void PushRange_SpanPushesAllWhenCapacityAllows()
        {
            var stack = new FixedStack<int>(4);
            int[] items = [1, 2];

            Assert.AreEqual(2, stack.PushRange(items.AsSpan()));
            Assert.HasCount(2, stack.ToArray());
            Assert.AreEqual(0, stack.PushRange([]));
        }

        /// <summary>
        /// Pop removes the top element and throws on an empty stack.
        /// </summary>
        [TestMethod]
        public void Pop_RemovesTopAndThrowsWhenEmpty()
        {
            var stack = new FixedStack<int>(3);
            stack.Push(1);
            stack.Push(2);

            Assert.AreEqual(2, stack.Pop());
            Assert.AreEqual(1, stack.Pop());
            Assert.AreEqual(0, stack.Count);

            var ex = Assert.ThrowsExactly<InvalidOperationException>(() => stack.Pop());
            Assert.AreEqual("Stack is empty", ex.Message);
        }

        /// <summary>
        /// TryPop returns the top when available, default when empty.
        /// </summary>
        [TestMethod]
        public void TryPop_ReturnsTrueWithTopAndFalseWhenEmpty()
        {
            var stack = new FixedStack<int>(2);
            stack.Push(5);

            Assert.IsTrue(stack.TryPop(out int value));
            Assert.AreEqual(5, value);

            Assert.IsFalse(stack.TryPop(out value));
            Assert.AreEqual(0, value);
        }

        /// <summary>
        /// Peek reads the top without removing it and throws when empty.
        /// </summary>
        [TestMethod]
        public void Peek_ReadsTopWithoutRemovingAndThrowsWhenEmpty()
        {
            var stack = new FixedStack<int>(3);
            stack.Push(4);

            Assert.AreEqual(4, stack.Peek());
            Assert.AreEqual(1, stack.Count);

            stack.Clear();
            Assert.ThrowsExactly<InvalidOperationException>(() => stack.Peek());
        }

        /// <summary>
        /// TryPeek returns the top when available, default when empty.
        /// </summary>
        [TestMethod]
        public void TryPeek_ReturnsTrueWithTopAndFalseWhenEmpty()
        {
            var stack = new FixedStack<int>(1);

            Assert.IsFalse(stack.TryPeek(out int value));
            Assert.AreEqual(0, value);

            stack.Push(6);
            Assert.IsTrue(stack.TryPeek(out value));
            Assert.AreEqual(6, value);
            Assert.AreEqual(1, stack.Count);
        }

        /// <summary>
        /// Clear empties the stack and allows further pushes.
        /// </summary>
        [TestMethod]
        public void Clear_EmptiesStackAndAllowsReuse()
        {
            var stack = new FixedStack<int>(2);
            stack.Push(1);
            stack.Push(2);

            stack.Clear();
            Assert.AreEqual(0, stack.Count);

            Assert.IsTrue(stack.Push(3));
            Assert.AreEqual(3, stack.Peek());
        }

        /// <summary>
        /// CopyTo writes elements and validates the target array.
        /// </summary>
        [TestMethod]
        public void CopyTo_CopiesElementsAndValidatesTarget()
        {
            var stack = new FixedStack<int>(3);
            stack.Push(1);
            stack.Push(2);

            int[] target = new int[4];
            stack.CopyTo(target, 1);
            Assert.AreEqual(1, target[1]);
            Assert.AreEqual(2, target[2]);
            Assert.AreEqual(0, target[0]);

            Assert.ThrowsExactly<ArgumentNullException>(() => stack.CopyTo(null));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => stack.CopyTo(target, -1));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => stack.CopyTo(target, target.Length));
            Assert.ThrowsExactly<ArgumentException>(() => stack.CopyTo(target, 3));
        }

        /// <summary>
        /// ToArray returns an independent snapshot in insertion order.
        /// </summary>
        [TestMethod]
        public void ToArray_ReturnsIndependentSnapshot()
        {
            var stack = new FixedStack<int>(3);
            stack.Push(7);
            stack.Push(8);

            int[] snapshot = stack.ToArray();
            Assert.HasCount(2, snapshot);
            Assert.AreEqual(7, snapshot[0]);
            Assert.AreEqual(8, snapshot[1]);

            snapshot[0] = 99;
            Assert.AreEqual(7, stack[0]);
        }
    }
}