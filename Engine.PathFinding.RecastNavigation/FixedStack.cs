using System;
using System.Runtime.CompilerServices;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Fixed capacity stack implemented as a value type with inline backing array.
    /// Zero heap allocation for the stack itself; the array is allocated inline within the struct.
    /// </summary>
    /// <typeparam name="T">Element type.</typeparam>
    public struct FixedStack<T>
    {
        private readonly T[] items;
        private int count;

        /// <summary>
        /// Gets the stack capacity.
        /// </summary>
        public int Capacity { get; }
        /// <summary>
        /// Gets the number of elements in the stack.
        /// </summary>
        public readonly int Count => count;
        /// <summary>
        /// Gets or sets the element at the specified index (top of stack is at index Count-1).
        /// </summary>
        public readonly T this[int index]
        {
            get => items[index];
            set => items[index] = value;
        }

        /// <summary>
        /// Creates a new FixedStack with the specified capacity.
        /// </summary>
        /// <param name="capacity">Maximum number of elements the stack can hold.</param>
        public FixedStack(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

            Capacity = capacity;
            items = new T[capacity];
            count = 0;
        }

        /// <summary>
        /// Pushes an item onto the stack.
        /// </summary>
        /// <param name="item">Item to push.</param>
        /// <returns>true if the item was pushed successfully; false if the stack is full.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Push(T item)
        {
            if (count < Capacity)
            {
                items[count++] = item;
                return true;
            }

            return false;
        }
        /// <summary>
        /// Pushes multiple items onto the stack in bulk.
        /// </summary>
        /// <param name="items">Items to push.</param>
        /// <returns>The number of items actually pushed.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int PushRange(ReadOnlySpan<T> items)
        {
            int pushed = 0;
            while (pushed < items.Length && count < Capacity)
            {
                this.items[count++] = items[pushed];
                pushed++;
            }

            return pushed;
        }
        /// <summary>
        /// Pushes multiple items onto the stack in bulk.
        /// </summary>
        /// <param name="items">Items to push.</param>
        /// <returns>The number of items actually pushed.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int PushRange(T[] items)
        {
            return PushRange(new ReadOnlySpan<T>(items));
        }

        /// <summary>
        /// Removes and returns the top item from the stack.
        /// </summary>
        /// <exception cref="InvalidOperationException">The stack is empty.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Pop()
        {
            if (count == 0) throw new InvalidOperationException("Stack is empty");

            return items[--count];
        }
        /// <summary>
        /// Tries to pop an item from the stack.
        /// </summary>
        /// <param name="result">The popped item, or default(T) if the stack is empty.</param>
        /// <returns>true if an item was popped; false if the stack is empty.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryPop(out T result)
        {
            if (count > 0)
            {
                result = items[--count];
                return true;
            }

            result = default;
            return false;
        }

        /// <summary>
        /// Returns the top item without removing it.
        /// </summary>
        /// <exception cref="InvalidOperationException">The stack is empty.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly T Peek()
        {
            if (count == 0) throw new InvalidOperationException("Stack is empty");

            return items[count - 1];
        }
        /// <summary>
        /// Tries to peek at the top item without removing it.
        /// </summary>
        /// <param name="result">The top item, or default(T) if the stack is empty.</param>
        /// <returns>true if the stack is not empty; false otherwise.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly bool TryPeek(out T result)
        {
            if (count > 0)
            {
                result = items[count - 1];
                return true;
            }

            result = default;
            return false;
        }

        /// <summary>
        /// Removes all items from the stack.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear()
        {
            count = 0;
        }

        /// <summary>
        /// Copies all items to an array in stack order (top of stack at index 0).
        /// </summary>
        /// <param name="array">Target array.</param>
        /// <param name="startIndex">Index in the target array to start copying.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly void CopyTo(T[] array, int startIndex = 0)
        {
            ArgumentNullException.ThrowIfNull(array);
            if (startIndex < 0 || startIndex >= array.Length) throw new ArgumentOutOfRangeException(nameof(startIndex));
            if (count > array.Length - startIndex) throw new ArgumentException("Not enough space in target array", nameof(startIndex));

            Array.Copy(items, 0, array, startIndex, count);
        }

        /// <summary>
        /// Returns an array containing all items in stack order (top of stack at index 0).
        /// </summary>
        public readonly T[] ToArray()
        {
            T[] result = new T[count];
            Array.Copy(items, result, count);
            return result;
        }
    }
}
