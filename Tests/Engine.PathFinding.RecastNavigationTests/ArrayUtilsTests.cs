using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// Test class for ArrayUtils unit tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class ArrayUtilsTests
    {
        public TestContext TestContext { get; set; }

        #region Fixtures

        private const int TestArrayLength = 5;
        private static readonly int[] _testArray;

        static ArrayUtilsTests()
        {
            _testArray = new int[TestArrayLength];
            for (int i = 0; i < TestArrayLength; i++)
            {
                _testArray[i] = i * 10;
            }
        }

        #endregion

        #region Test Initialize / Cleanup

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        #endregion

        #region Next Tests

        [TestMethod]
        public void Next_NormalIndex_ReturnsNextIndex()
        {
            // Arrange & Act
            int result = ArrayUtils.Next(0, TestArrayLength);

            // Assert
            Assert.AreEqual(1, result);
        }

        [TestMethod]
        public void Next_IntermediateIndex_ReturnsNextIndex()
        {
            // Arrange & Act
            int result = ArrayUtils.Next(2, TestArrayLength);

            // Assert
            Assert.AreEqual(3, result);
        }

        [TestMethod]
        public void Next_LastIndex_WrapsToZero()
        {
            // Arrange & Act (last index = length - 1)
            int result = ArrayUtils.Next(TestArrayLength - 1, TestArrayLength);

            // Assert
            Assert.AreEqual(0, result);
        }

        [TestMethod]
        public void Next_IndexOneLessThanLength_WrapsToZero()
        {
            // Arrange & Act
            int result = ArrayUtils.Next(3, 4);

            // Assert
            Assert.AreEqual(0, result);
        }

        [TestMethod]
        public void Next_SingleElementArray_ReturnsZero()
        {
            // Arrange & Act (array of size 1)
            int result = ArrayUtils.Next(0, 1);

            // Assert
            Assert.AreEqual(0, result);
        }

        [TestMethod]
        public void Next_SequentialCalls_CircularBehavior()
        {
            // Arrange & Act
            int index = 0;
            for (int step = 0; step < TestArrayLength; step++)
            {
                index = ArrayUtils.Next(index, TestArrayLength);
            }

            // Assert — after 5 calls starting from 0, should wrap back to 0
            Assert.AreEqual(0, index);
        }

        #endregion

        #region Prev Tests

        [TestMethod]
        public void Prev_NormalIndex_ReturnsPreviousIndex()
        {
            // Arrange & Act
            int result = ArrayUtils.Prev(1, TestArrayLength);

            // Assert
            Assert.AreEqual(0, result);
        }

        [TestMethod]
        public void Prev_IntermediateIndex_ReturnsPreviousIndex()
        {
            // Arrange & Act
            int result = ArrayUtils.Prev(3, TestArrayLength);

            // Assert
            Assert.AreEqual(2, result);
        }

        [TestMethod]
        public void Prev_FirstIndex_WrapsToLast()
        {
            // Arrange & Act (first index = 0)
            int result = ArrayUtils.Prev(0, TestArrayLength);

            // Assert
            Assert.AreEqual(TestArrayLength - 1, result);
        }

        [TestMethod]
        public void Prev_IndexOne_ReturnsZero()
        {
            // Arrange & Act
            int result = ArrayUtils.Prev(1, TestArrayLength);

            // Assert
            Assert.AreEqual(0, result);
        }

        [TestMethod]
        public void Prev_SingleElementArray_ReturnsZero()
        {
            // Arrange & Act (array of size 1)
            int result = ArrayUtils.Prev(0, 1);

            // Assert
            Assert.AreEqual(0, result);
        }

        [TestMethod]
        public void Prev_SequentialCalls_CircularBehavior()
        {
            // Arrange & Act
            int index = TestArrayLength - 1;
            for (int step = 0; step < TestArrayLength; step++)
            {
                index = ArrayUtils.Prev(index, TestArrayLength);
            }

            // Assert — after 5 calls starting from last, should wrap back to last
            Assert.AreEqual(TestArrayLength - 1, index);
        }

        [TestMethod]
        public void Next_Prev_Complementary_ForAllIndices()
        {
            // Arrange & Act — Next and Prev should be complementary for all valid indices
            for (int i = 0; i < TestArrayLength; i++)
            {
                int nextResult = ArrayUtils.Next(ArrayUtils.Prev(i, TestArrayLength), TestArrayLength);
                int prevResult = ArrayUtils.Prev(ArrayUtils.Next(i, TestArrayLength), TestArrayLength);

                // Assert
                Assert.AreEqual(i, nextResult, $"Next(Prev({i})) should equal {i}");
                Assert.AreEqual(i, prevResult, $"Prev(Next({i})) should equal {i}");
            }
        }

        #endregion

        #region PushFront Tests

        [TestMethod]
        public void PushFront_EmptyArray_InsertsAtBeginning()
        {
            // Arrange
            var arr = new string[5];
            int an = 0;

            // Act
            ArrayUtils.PushFront("A", arr, ref an);

            // Assert
            Assert.AreEqual(1, an);
            Assert.AreEqual("A", arr[0]);
        }

        [TestMethod]
        public void PushFront_NonEmptyArray_DisplacesExistingElements()
        {
            // Arrange
            var arr = new string[] { "B", "C", "D", null, null };
            int an = 3;

            // Act
            ArrayUtils.PushFront("A", arr, ref an);

            // Assert
            Assert.AreEqual(4, an);
            Assert.AreEqual("A", arr[0]);
            Assert.AreEqual("B", arr[1]);
            Assert.AreEqual("C", arr[2]);
            Assert.AreEqual("D", arr[3]);
        }

        [TestMethod]
        public void PushFront_IntType_DisplacesCorrectly()
        {
            // Arrange
            var arr = new int[] { 10, 20, 30, 0, 0 };
            int an = 3;

            // Act
            ArrayUtils.PushFront(5, arr, ref an);

            // Assert
            Assert.AreEqual(4, an);
            Assert.AreEqual(5, arr[0]);
            Assert.AreEqual(10, arr[1]);
            Assert.AreEqual(20, arr[2]);
            Assert.AreEqual(30, arr[3]);
        }

        [TestMethod]
        public void PushFront_MultipleConsecutiveCalls_LastInsertedIsAtIndex0()
        {
            // Arrange
            var arr = new int[5];
            int an = 0;

            // Act — push 3 elements
            ArrayUtils.PushFront(1, arr, ref an);
            ArrayUtils.PushFront(2, arr, ref an);
            ArrayUtils.PushFront(3, arr, ref an);

            // Assert
            Assert.AreEqual(3, an);
            Assert.AreEqual(3, arr[0]); // last inserted
            Assert.AreEqual(2, arr[1]);
            Assert.AreEqual(1, arr[2]);
        }

        [TestMethod]
        public void PushFront_StructType_AssignsStructCorrectly()
        {
            // Arrange
            var arr = new Vector3[5];
            int an = 0;
            Vector3 original = new(1f, 2f, 3f);

            // Act
            ArrayUtils.PushFront(in original, arr, ref an);

            // Assert
            Assert.AreEqual(1, an);
            Assert.AreEqual(1f, arr[0].X);
            Assert.AreEqual(2f, arr[0].Y);
            Assert.AreEqual(3f, arr[0].Z);
        }

        [TestMethod]
        public void PushFront_FullCapacity_PushesToLastSlot()
        {
            // Arrange — array with 4 elements, 1 slot remaining
            var arr = new int[] { 1, 2, 3, 4, 0 };
            int an = 4;

            // Act
            ArrayUtils.PushFront(0, arr, ref an);

            // Assert — all elements shift right, new element at index 0
            Assert.AreEqual(5, an);
            Assert.AreEqual(0, arr[0]);
            Assert.AreEqual(1, arr[1]);
            Assert.AreEqual(2, arr[2]);
            Assert.AreEqual(3, arr[3]);
            Assert.AreEqual(4, arr[4]);
        }

        #endregion

        #region PushBack Tests

        [TestMethod]
        public void PushBack_EmptyArray_AppendsAtEnd()
        {
            // Arrange
            var arr = new string[5];
            int an = 0;

            // Act
            ArrayUtils.PushBack("A", arr, ref an);

            // Assert
            Assert.AreEqual(1, an);
            Assert.AreEqual("A", arr[0]);
        }

        [TestMethod]
        public void PushBack_NonEmptyArray_AppendsAfterLastElement()
        {
            // Arrange
            var arr = new string[] { "A", "B", null, null, null };
            int an = 2;

            // Act
            ArrayUtils.PushBack("C", arr, ref an);

            // Assert
            Assert.AreEqual(3, an);
            Assert.AreEqual("A", arr[0]);
            Assert.AreEqual("B", arr[1]);
            Assert.AreEqual("C", arr[2]);
        }

        [TestMethod]
        public void PushBack_MultipleConsecutiveCalls_ElementsInOrder()
        {
            // Arrange
            var arr = new int[5];
            int an = 0;

            // Act — push 4 elements
            ArrayUtils.PushBack(1, arr, ref an);
            ArrayUtils.PushBack(2, arr, ref an);
            ArrayUtils.PushBack(3, arr, ref an);
            ArrayUtils.PushBack(4, arr, ref an);

            // Assert
            Assert.AreEqual(4, an);
            Assert.AreEqual(1, arr[0]);
            Assert.AreEqual(2, arr[1]);
            Assert.AreEqual(3, arr[2]);
            Assert.AreEqual(4, arr[3]);
        }

        [TestMethod]
        public void PushBack_IntType_SequenceCorrect()
        {
            // Arrange
            var arr = new int[5];
            int an = 0;

            // Act
            ArrayUtils.PushBack(10, arr, ref an);
            ArrayUtils.PushBack(20, arr, ref an);
            ArrayUtils.PushBack(30, arr, ref an);

            // Assert
            Assert.AreEqual(3, an);
            Assert.AreEqual(10, arr[0]);
            Assert.AreEqual(20, arr[1]);
            Assert.AreEqual(30, arr[2]);
        }

        [TestMethod]
        public void PushBack_NearFullArray_FillsLastSlot()
        {
            // Arrange — array with 4 elements, 1 slot remaining
            var arr = new int[] { 1, 2, 3, 4, 0 };
            int an = 4;

            // Act
            ArrayUtils.PushBack(5, arr, ref an);

            // Assert
            Assert.AreEqual(5, an);
            Assert.AreEqual(1, arr[0]);
            Assert.AreEqual(2, arr[1]);
            Assert.AreEqual(3, arr[2]);
            Assert.AreEqual(4, arr[3]);
            Assert.AreEqual(5, arr[4]);
        }

        [TestMethod]
        public void PushBack_PushFront_CombinedBehavior()
        {
            // Arrange
            var arr = new int[6];
            int an = 0;

            // Act — push back, then front, then back
            ArrayUtils.PushBack(1, arr, ref an);
            ArrayUtils.PushFront(0, arr, ref an);
            ArrayUtils.PushBack(2, arr, ref an);

            // Assert
            Assert.AreEqual(3, an);
            Assert.AreEqual(0, arr[0]); // front inserted
            Assert.AreEqual(1, arr[1]);
            Assert.AreEqual(2, arr[2]); // back appended
        }

        #endregion

        #region RemoveAt Tests

        [TestMethod]
        public void RemoveAt_Index0_DisplacesAllFollowingElements()
        {
            // Arrange — array must be at least n+1 elements (RemoveAt reads arr[i+1])
            var arr = new int[] { 1, 2, 3, 4, 5, 99 };
            int n = 5;

            // Act
            ArrayUtils.RemoveAt(arr, 0, n);

            // Assert — elements shift left, arr[n] (99) fills last slot
            Assert.AreEqual(2, arr[0]);
            Assert.AreEqual(3, arr[1]);
            Assert.AreEqual(4, arr[2]);
            Assert.AreEqual(5, arr[3]);
            Assert.AreEqual(99, arr[4]); // arr[n] value copied to last position
        }

        [TestMethod]
        public void RemoveAt_IndexMiddle_DisplacesFollowingElements()
        {
            // Arrange — array must be at least n+1 elements
            var arr = new int[] { 1, 2, 3, 4, 5, 99 };
            int n = 5;

            // Act — remove element at index 2 (value 3)
            ArrayUtils.RemoveAt(arr, 2, n);

            // Assert
            Assert.AreEqual(1, arr[0]);
            Assert.AreEqual(2, arr[1]);
            Assert.AreEqual(4, arr[2]); // shifted from index 3
            Assert.AreEqual(5, arr[3]); // shifted from index 4
            Assert.AreEqual(99, arr[4]); // arr[n] value copied to last position
        }

        [TestMethod]
        public void RemoveAt_IndexLast_CopiesArrNToLastSlot()
        {
            // Arrange — array must be at least n+1 elements
            var arr = new int[] { 1, 2, 3, 4, 5, 99 };
            int n = 5;

            // Act — remove element at index 4 (last)
            ArrayUtils.RemoveAt(arr, 4, n);

            // Assert — arr[4] = arr[5] (self-overwrite with guard value)
            Assert.AreEqual(1, arr[0]);
            Assert.AreEqual(2, arr[1]);
            Assert.AreEqual(3, arr[2]);
            Assert.AreEqual(4, arr[3]);
            Assert.AreEqual(99, arr[4]); // arr[n] copied to last position
        }

        [TestMethod]
        public void RemoveAt_IntType_ShiftsCorrectly()
        {
            // Arrange — array must be at least n+1 elements
            var arr = new int[] { 10, 20, 30, 40, 50, 99 };
            int n = 5;

            // Act
            ArrayUtils.RemoveAt(arr, 1, n);

            // Assert — loop copies arr[i+1] to arr[i] for i=1..4
            Assert.AreEqual(10, arr[0]); // untouched
            Assert.AreEqual(30, arr[1]); // was 40 (arr[2])
            Assert.AreEqual(40, arr[2]); // was 50 (arr[3])
            Assert.AreEqual(50, arr[3]); // was 99 (arr[4])
            Assert.AreEqual(99, arr[4]); // was arr[5]
        }

        [TestMethod]
        public void RemoveAt_StringType_ShiftsCorrectly()
        {
            // Arrange — array must be at least n+1 elements
            var arr = new string[] { "A", "B", "C", "D", null, "GUARD" };
            int n = 4;

            // Act — remove "B" at index 1
            ArrayUtils.RemoveAt(arr, 1, n);

            // Assert — loop copies arr[i+1] to arr[i] for i=1..3
            Assert.AreEqual("A", arr[0]); // untouched
            Assert.AreEqual("C", arr[1]); // was "D" (arr[2])
            Assert.AreEqual("D", arr[2]); // was null (arr[3])
            Assert.IsNull(arr[3]); // was null (arr[4])
            Assert.IsNull(arr[4]); // untouched (beyond loop range)
        }

        [TestMethod]
        public void RemoveAt_StructType_ShiftsCorrectly()
        {
            // Arrange — array must be at least n+1 elements
            var arr = new Vector3[]
            {
                new(1f, 0, 0),
                new(2f, 0, 0),
                new(3f, 0, 0),
                new(99f, 0, 0) // guard element at index n
            };
            int n = 3;

            // Act — remove middle element
            ArrayUtils.RemoveAt(arr, 1, n);

            // Assert
            Assert.AreEqual(1f, arr[0].X);
            Assert.AreEqual(3f, arr[1].X); // shifted from index 2
            Assert.AreEqual(99f, arr[2].X); // arr[n] value copied to last position
        }

        [TestMethod]
        public void RemoveAt_MultipleConsecutiveCalls_RemovesCorrectSequence()
        {
            // Arrange — array must be at least n+1 elements
            var arr = new int[] { 1, 2, 3, 4, 5, 99 };
            int n = 5;

            // Act — remove index 1 (value 2), then index 1 again (value 4 after first removal)
            ArrayUtils.RemoveAt(arr, 1, n);
            // After first: [1, 3, 4, 5, 99, 99]
            ArrayUtils.RemoveAt(arr, 1, n - 1);
            // After second (n=4): [1, 4, 5, 99, 99, 99]

            // Assert
            Assert.AreEqual(1, arr[0]);
            Assert.AreEqual(4, arr[1]); // shifted from index 2 after both removals
            Assert.AreEqual(5, arr[2]); // shifted from index 3
            Assert.AreEqual(99, arr[3]); // shifted from index 4
            Assert.AreEqual(99, arr[4]); // arr[n] value from first removal
        }

        [TestMethod]
        public void RemoveAt_IndexOne_RemovesSecondElement()
        {
            // Arrange — array must be at least n+1 elements
            var arr = new int[] { 10, 20, 30, 40, 50, 99 };
            int n = 3;

            // Act — remove element at index 1
            ArrayUtils.RemoveAt(arr, 1, n);

            // Assert — loop copies arr[i+1] to arr[i] for i=1..2
            Assert.AreEqual(10, arr[0]); // untouched
            Assert.AreEqual(30, arr[1]); // was arr[2]
            Assert.AreEqual(40, arr[2]); // was arr[3]
        }

        #endregion

        #region ResetArray Tests (count overload)

        [TestMethod]
        public void ResetArray_Count_ResetFirstElementsToValue()
        {
            // Arrange
            var arr = new int[] { 1, 2, 3, 4, 5 };

            // Act — resets first 3 elements to 99
            ArrayUtils.ResetArray(arr, 3, 99);

            // Assert
            Assert.AreEqual(99, arr[0]);
            Assert.AreEqual(99, arr[1]);
            Assert.AreEqual(99, arr[2]);
            Assert.AreEqual(4, arr[3]); // untouched
            Assert.AreEqual(5, arr[4]); // untouched
        }

        [TestMethod]
        public void ResetArray_Count_DefaultValue_ResetsToDefault()
        {
            // Arrange
            var arr = new int[] { 1, 2, 3, 4, 5 };

            // Act — resets first 3 elements to default (0 for int)
            ArrayUtils.ResetArray(arr, 3, default);

            // Assert
            Assert.AreEqual(0, arr[0]);
            Assert.AreEqual(0, arr[1]);
            Assert.AreEqual(0, arr[2]);
        }

        [TestMethod]
        public void ResetArray_Count_ZeroCount_NoAction()
        {
            // Arrange
            var arr = new int[] { 1, 2, 3, 4, 5 };

            // Act
            ArrayUtils.ResetArray(arr, 0, 99);

            // Assert — no modification
            Assert.AreEqual(1, arr[0]);
            Assert.AreEqual(2, arr[1]);
            Assert.AreEqual(3, arr[2]);
        }

        [TestMethod]
        public void ResetArray_Count_NegativeCount_NoAction()
        {
            // Arrange
            var arr = new int[] { 1, 2, 3, 4, 5 };

            // Act
            ArrayUtils.ResetArray(arr, -1, 99);

            // Assert — no modification (count <= 0)
            Assert.AreEqual(1, arr[0]);
            Assert.AreEqual(2, arr[1]);
        }

        [TestMethod]
        public void ResetArray_Count_EmptyArray_NoAction()
        {
            // Arrange
            var arr = Array.Empty<int>();

            // Act — should not throw
            ArrayUtils.ResetArray(arr, 0, 99);

            // Assert — empty array remains empty
            Assert.IsEmpty(arr);
        }

        [TestMethod]
        public void ResetArray_Count_NullArray_NoAction()
        {
            // Arrange
            int[] arr = null;

            // Act — should not throw (null-conditional handles this)
            Exception ex = null;
            try
            {
                ArrayUtils.ResetArray(arr, 3, 99);
            }
            catch (Exception e)
            {
                ex = e;
            }

            // Assert — null stays null and nothing is thrown
            Assert.IsNull(arr);
            Assert.IsNull(ex, "ResetArray must tolerate a null array");

            // Control — the guard is specific to null arrays, not a blanket no-op
            var real = new int[] { 1, 2, 3, 4, 5 };
            ArrayUtils.ResetArray(real, 3, 99);
            Assert.AreEqual(99, real[0]);
        }

        [TestMethod]
        public void ResetArray_Count_StringType_ResetsCorrectly()
        {
            // Arrange
            var arr = new string[] { "A", "B", "C", "D", null };

            // Act — resets first 3 elements to "X"
            ArrayUtils.ResetArray(arr, 3, "X");

            // Assert
            Assert.AreEqual("X", arr[0]);
            Assert.AreEqual("X", arr[1]);
            Assert.AreEqual("X", arr[2]);
            Assert.AreEqual("D", arr[3]); // untouched
        }

        [TestMethod]
        public void ResetArray_Count_StructType_ResetsCorrectly()
        {
            // Arrange
            var arr = new Vector3[]
            {
                new(1f, 0, 0),
                new(2f, 0, 0),
                new(3f, 0, 0),
                new(4f, 0, 0)
            };

            // Act — resets first 2 elements to Vector3(99,99,99)
            ArrayUtils.ResetArray(arr, 2, new Vector3(99f, 99f, 99f));

            // Assert
            Assert.AreEqual(99f, arr[0].X);
            Assert.AreEqual(99f, arr[1].X);
            Assert.AreEqual(3f, arr[2].X); // untouched
        }

        [TestMethod]
        public void ResetArray_Count_FullArray_ResetsAllElements()
        {
            // Arrange
            var arr = new int[] { 1, 2, 3, 4, 5 };

            // Act
            ArrayUtils.ResetArray(arr, 5, 0);

            // Assert
            Assert.AreEqual(0, arr[0]);
            Assert.AreEqual(0, arr[1]);
            Assert.AreEqual(0, arr[2]);
            Assert.AreEqual(0, arr[3]);
            Assert.AreEqual(0, arr[4]);
        }

        #endregion

        #region ResetArray Tests (start, count overload)

        [TestMethod]
        public void ResetArray_StartCount_ResetFromStartIndex()
        {
            // Arrange
            var arr = new int[] { 1, 2, 3, 4, 5 };

            // Act — resets from index 2, 3 elements (indices 2,3,4)
            ArrayUtils.ResetArray(arr, 2, 3, 99);

            // Assert
            Assert.AreEqual(1, arr[0]); // untouched
            Assert.AreEqual(2, arr[1]); // untouched
            Assert.AreEqual(99, arr[2]);
            Assert.AreEqual(99, arr[3]);
            Assert.AreEqual(99, arr[4]);
        }

        [TestMethod]
        public void ResetArray_StartCount_StartZero_EquivalentToCountOverload()
        {
            // Arrange
            var arr1 = new int[] { 1, 2, 3, 4, 5 };
            var arr2 = new int[] { 1, 2, 3, 4, 5 };

            // Act
            ArrayUtils.ResetArray(arr1, 3, 99); // count overload
            ArrayUtils.ResetArray(arr2, 0, 3, 99); // start overload

            // Assert — both should produce same result
            Assert.AreEqual(arr1[0], arr2[0]);
            Assert.AreEqual(arr1[1], arr2[1]);
            Assert.AreEqual(arr1[2], arr2[2]);
            Assert.AreEqual(arr1[3], arr2[3]);
            Assert.AreEqual(arr1[4], arr2[4]);
        }

        [TestMethod]
        public void ResetArray_StartCount_ZeroCount_NoAction()
        {
            // Arrange
            var arr = new int[] { 1, 2, 3, 4, 5 };

            // Act
            ArrayUtils.ResetArray(arr, 2, 0, 99);

            // Assert — no modification (count <= 0)
            Assert.AreEqual(1, arr[0]);
            Assert.AreEqual(2, arr[1]);
            Assert.AreEqual(3, arr[2]);
        }

        [TestMethod]
        public void ResetArray_StartCount_NegativeCount_NoAction()
        {
            // Arrange
            var arr = new int[] { 1, 2, 3, 4, 5 };

            // Act
            ArrayUtils.ResetArray(arr, 2, -1, 99);

            // Assert — no modification (count <= 0)
            Assert.AreEqual(1, arr[0]);
        }

        [TestMethod]
        public void ResetArray_StartCount_EmptyArray_NoAction()
        {
            // Arrange
            var arr = Array.Empty<int>();

            // Act — should not throw
            ArrayUtils.ResetArray(arr, 0, 3, 99);

            // Assert — empty array remains empty
            Assert.IsEmpty(arr);
        }

        [TestMethod]
        public void ResetArray_StartCount_NullArray_NoAction()
        {
            // Arrange
            int[] arr = null;

            // Act — should not throw (null-conditional handles this)
            ArrayUtils.ResetArray(arr, 2, 3, 99);

            // Assert — remains null
            Assert.IsNull(arr);
        }

        [TestMethod]
        public void ResetArray_StartCount_BoundaryExactMatch_ResetsAll()
        {
            // Arrange — array.Length=5 == start+count=5: proceeds to reset
            var arr = new int[] { 1, 2, 3, 4, 5 };

            // Act — resets from index 2, 3 elements (indices 2,3,4)
            ArrayUtils.ResetArray(arr, 2, 3, 0);

            // Assert — all elements from index 2 reset
            Assert.AreEqual(1, arr[0]);
            Assert.AreEqual(2, arr[1]);
            Assert.AreEqual(0, arr[2]);
            Assert.AreEqual(0, arr[3]);
            Assert.AreEqual(0, arr[4]);
        }

        [TestMethod]
        public void ResetArray_StartCount_OutOfBounds_DoesNotReset()
        {
            // Arrange — array.Length=5 < start+count=6 → early return (correctly prevents out-of-bounds)
            var arr = new int[] { 1, 2, 3, 4, 5 };

            // Act
            ArrayUtils.ResetArray(arr, 2, 4, 99);

            // Assert — no reset (boundary check correctly prevents out-of-bounds access)
            Assert.AreEqual(1, arr[0]);
            Assert.AreEqual(2, arr[1]);
            Assert.AreEqual(3, arr[2]);
            Assert.AreEqual(4, arr[3]);
            Assert.AreEqual(5, arr[4]);
        }

        [TestMethod]
        public void ResetArray_StartCount_StringType_ResetsCorrectly()
        {
            // Arrange
            var arr = new string[] { "A", "B", "C", "D", "E" };

            // Act — resets from index 1, 2 elements (indices 1,2)
            ArrayUtils.ResetArray(arr, 1, 2, "X");

            // Assert
            Assert.AreEqual("A", arr[0]); // untouched
            Assert.AreEqual("X", arr[1]);
            Assert.AreEqual("X", arr[2]);
            Assert.AreEqual("D", arr[3]); // untouched
        }

        [TestMethod]
        public void ResetArray_StartCount_StructType_ResetsCorrectly()
        {
            // Arrange
            var arr = new Vector3[]
            {
                new(1f, 0, 0),
                new(2f, 0, 0),
                new(3f, 0, 0),
                new(4f, 0, 0)
            };

            // Act — resets from index 1, 2 elements (indices 1,2)
            ArrayUtils.ResetArray(arr, 1, 2, new Vector3(99f, 99f, 99f));

            // Assert
            Assert.AreEqual(1f, arr[0].X); // untouched
            Assert.AreEqual(99f, arr[1].X);
            Assert.AreEqual(99f, arr[2].X);
            Assert.AreEqual(4f, arr[3].X); // untouched
        }

        [TestMethod]
        public void ResetArray_StartCount_SingleElement_Reset()
        {
            // Arrange
            var arr = new int[] { 1, 2, 3, 4, 5 };

            // Act — resets single element at index 3
            ArrayUtils.ResetArray(arr, 3, 1, 99);

            // Assert
            Assert.AreEqual(1, arr[0]);
            Assert.AreEqual(2, arr[1]);
            Assert.AreEqual(3, arr[2]);
            Assert.AreEqual(99, arr[3]);
            Assert.AreEqual(5, arr[4]);
        }

        #endregion
    }
}
