using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class HelperTests
    {
        const float Tolerance = 1e-3f;

        public TestContext TestContext { get; set; }

        #region Random

        [TestMethod]
        public void NewGenerator_Seeded_IsDeterministic()
        {
            var a = Helper.NewGenerator(42);
            var b = Helper.NewGenerator(42);

            Assert.IsNotNull(a);
            Assert.IsNotNull(b);
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(a.NextSingle(), b.NextSingle(), Tolerance);
            }
        }

        [TestMethod]
        public void NewGenerator_Parameterless_NotNull()
        {
            Assert.IsNotNull(Helper.NewGenerator());
        }

        [TestMethod]
        public void NextSingle_StaysWithinBounds()
        {
            var rand = Helper.NewGenerator(7);
            for (int i = 0; i < 200; i++)
            {
                float v = rand.NextSingle(-5f, 5f);
                Assert.IsInRange(-5f, 5f, v);
            }
        }

        [TestMethod]
        public void NextVector3_StaysWithinBounds()
        {
            var rand = Helper.NewGenerator(7);
            var min = new Vector3(-2f, -4f, -6f);
            var max = new Vector3(2f, 4f, 6f);

            for (int i = 0; i < 100; i++)
            {
                Vector3 v = rand.NextVector3(min, max);
                Assert.IsInRange(min.X, max.X, v.X);
                Assert.IsInRange(min.Y, max.Y, v.Y);
                Assert.IsInRange(min.Z, max.Z, v.Z);
            }
        }

        [TestMethod]
        public void NextVector2AndVector4_StayWithinBounds()
        {
            var rand = Helper.NewGenerator(9);

            Vector2 v2 = rand.NextVector2(new Vector2(-1f, -1f), new Vector2(1f, 1f));
            Assert.IsInRange(-1f, 1f, v2.X);
            Assert.IsInRange(-1f, 1f, v2.Y);

            Vector4 v4 = rand.NextVector4(new Vector4(-1f, -2f, -3f, -4f), new Vector4(1f, 2f, 3f, 4f));
            Assert.IsInRange(-1f, 1f, v4.X);
            Assert.IsInRange(-2f, 2f, v4.Y);
            Assert.IsInRange(-3f, 3f, v4.Z);
            Assert.IsInRange(-4f, 4f, v4.W);
        }

        #endregion

        #region Memory

        [TestMethod]
        public void Swap_ExchangesRefValues()
        {
            int left = 1;
            int right = 2;
            Helper.Swap(ref left, ref right);

            Assert.AreEqual(2, left);
            Assert.AreEqual(1, right);
        }

        [TestMethod]
        public void Swap_WorksForReferenceTypes()
        {
            string a = "x";
            string b = "y";
            Helper.Swap(ref a, ref b);

            Assert.AreEqual("y", a);
            Assert.AreEqual("x", b);
        }

        [TestMethod]
        public void CopyToMemory_Stream_CopiesContentAndResetsPosition()
        {
            var bytes = new byte[] { 1, 2, 3, 4 };
            using var src = new MemoryStream(bytes);

            using var ms = src.CopyToMemory();

            Assert.AreEqual(0, ms.Position);
            Assert.AreSequenceEqual(bytes, ms.ToArray());
        }

        [TestMethod]
        public void CopyToMemory_File_CopiesContent()
        {
            string file = Path.GetTempFileName();
            try
            {
                File.WriteAllBytes(file, [9, 8, 7]);

                using var ms = file.CopyToMemory();

                Assert.AreEqual(0, ms.Position);
                Assert.AreSequenceEqual(new byte[] { 9, 8, 7 }, ms.ToArray());
            }
            finally
            {
                File.Delete(file);
            }
        }

        #endregion

        #region Security

        [TestMethod]
        public void GetMd5Sum_Buffer_IsDeterministicAndDistinct()
        {
            string first = ((byte[])[1, 2, 3]).GetMd5Sum();
            string same = ((byte[])[1, 2, 3]).GetMd5Sum();
            string other = ((byte[])[1, 2, 4]).GetMd5Sum();

            Assert.AreEqual(16, first.Length);
            Assert.AreEqual(first, same);
            Assert.AreNotEqual(first, other);
        }

        [TestMethod]
        public void GetMd5Sum_NullBuffer_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Helper.GetMd5Sum((byte[])null));
        }

        [TestMethod]
        public void GetMd5Sum_String_MatchesUnicodeBytes()
        {
            string hash = "Skirmish".GetMd5Sum();

            Assert.AreEqual(16, hash.Length);
            Assert.AreEqual(hash, "Skirmish".GetMd5Sum());
            Assert.AreEqual(hash, Encoding.Unicode.GetBytes("Skirmish").GetMd5Sum());
            Assert.AreNotEqual(hash, "skirmish".GetMd5Sum());
        }

        [TestMethod]
        public void GetMd5Sum_StringList_ConcatenatesMemberHashes()
        {
            var list = new List<string> { "ab", "cd" };

            string expected = "ab".GetMd5Sum() + "cd".GetMd5Sum();

            Assert.AreEqual(expected, list.GetMd5Sum());
        }

        [TestMethod]
        public void GetMd5Sum_EmptyStringList_ReturnsNull()
        {
            Assert.IsNull(((IEnumerable<string>)[]).GetMd5Sum());
        }

        [TestMethod]
        public void GetMd5Sum_MemoryStream_MatchesBuffer()
        {
            var bytes = new byte[] { 5, 6, 7 };
            using var ms = new MemoryStream(bytes);

            Assert.AreEqual(bytes.GetMd5Sum(), ms.GetMd5Sum());
        }

        [TestMethod]
        public void GetMd5Sum_StreamList_ConcatenatesMemberHashes()
        {
            using var s1 = new MemoryStream([1]);
            using var s2 = new MemoryStream([2]);

            string expected = s1.GetMd5Sum() + s2.GetMd5Sum();

            Assert.AreEqual(expected, new List<MemoryStream> { s1, s2 }.GetMd5Sum());
        }

        #endregion

        #region Retry

        [TestMethod]
        public void Retry_Action_SucceedsOnFirstAttempt()
        {
            int calls = 0;

            Helper.Retry<int>(x => calls++, 5, 3);

            Assert.AreEqual(1, calls);
        }

        [TestMethod]
        public void Retry_Action_AlwaysThrows_RethrowsLastException()
        {
            int calls = 0;

            Assert.Throws<InvalidOperationException>(() =>
                Helper.Retry<int>(_ =>
                {
                    calls++;
                    throw new InvalidOperationException("always");
                }, 1, 3));

            Assert.AreEqual(3, calls);
        }

        [TestMethod]
        public void Retry_Action_FailsThenSucceeds()
        {
            int calls = 0;

            Helper.Retry<int>(_ =>
            {
                calls++;
                if (calls < 2)
                {
                    throw new InvalidOperationException("flaky");
                }
            }, 1, 3);

            Assert.AreEqual(2, calls);
        }

        [TestMethod]
        public void Retry_Action_WithDelay_FailsThenSucceeds()
        {
            int calls = 0;

            Helper.Retry<int>(_ =>
            {
                calls++;
                if (calls < 2)
                {
                    throw new InvalidOperationException("flaky");
                }
            }, 1, 3, TimeSpan.FromMilliseconds(1));

            Assert.AreEqual(2, calls);
        }

        [TestMethod]
        public void Retry_Function_ReturnsResult()
        {
            int result = Helper.Retry<int, int>(x => x * 2, 4, 3);

            Assert.AreEqual(8, result);
        }

        [TestMethod]
        public void Retry_Function_FailsThenSucceeds()
        {
            int calls = 0;

            int result = Helper.Retry<int, int>(_ =>
            {
                calls++;
                if (calls < 2)
                {
                    throw new InvalidOperationException("flaky");
                }
                return 7;
            }, 1, 3);

            Assert.AreEqual(7, result);
            Assert.AreEqual(2, calls);
        }

        [TestMethod]
        public void Retry_Function_AlwaysThrows_Rethrows()
        {
            int calls = 0;

            Assert.Throws<InvalidOperationException>(() =>
                Helper.Retry<int, int>(_ =>
                {
                    calls++;
                    throw new InvalidOperationException("always");
                }, 1, 2));

            Assert.AreEqual(2, calls);
        }

        [TestMethod]
        public void Retry_BeforeSucceeds_ReturnsTrueWhenEventuallyTrue()
        {
            int calls = 0;

            bool result = Helper.Retry(() =>
            {
                calls++;
                return calls >= 3;
            }, 5);

            Assert.IsTrue(result);
            Assert.AreEqual(3, calls);
        }

        [TestMethod]
        public void Retry_BeforeAlwaysFalse_ReturnsFalseAfterExhaustingRetries()
        {
            int calls = 0;

            bool result = Helper.Retry(() =>
            {
                calls++;
                return false;
            }, 2, TimeSpan.FromMilliseconds(1));

            Assert.IsFalse(result);
            Assert.AreEqual(2, calls);
        }

        #endregion

        #region Array utils

        [TestMethod]
        public void CreateSequentialArray_DefaultsAndStart()
        {
            Assert.AreSequenceEqual([0, 1, 2, 3], Helper.CreateSequentialArray(4));
            Assert.AreSequenceEqual([5, 6, 7], Helper.CreateSequentialArray(3, 5));
        }

        [TestMethod]
        public void CreateArray_DefaultValue_FillsAllElements()
        {
            uint[] byUint = Helper.CreateArray(3, 7u);
            int[] byInt = Helper.CreateArray(3, 7);

            Assert.AreSequenceEqual([7u, 7u, 7u], byUint);
            Assert.AreSequenceEqual([7, 7, 7], byInt);
        }

        [TestMethod]
        public void CreateArray_Func_CallsPerElement()
        {
            int calls = 0;

            int[] arr = Helper.CreateArray(3, () =>
            {
                calls++;
                return 4;
            });

            Assert.AreSequenceEqual([4, 4, 4], arr);
            Assert.AreEqual(3, calls);
        }

        [TestMethod]
        public void CreateArray_IndexedFunc_UsesIndex()
        {
            int[] arr = Helper.CreateArray(4, i => i * 2);

            Assert.AreSequenceEqual([0, 2, 4, 6], arr);
        }

        [TestMethod]
        public void InitializeArray_ValueAndFuncVariants()
        {
            int[] byValue = new int[3];
            byValue.InitializeArray(9);
            Assert.AreSequenceEqual([9, 9, 9], byValue);

            int[] byFunc = new int[2];
            byFunc.InitializeArray(() => 5);
            Assert.AreSequenceEqual([5, 5], byFunc);

            int[] byIndexed = new int[3];
            byIndexed.InitializeArray(i => i + 1);
            Assert.AreSequenceEqual([1, 2, 3], byIndexed);
        }

        [TestMethod]
        public void MaxAndMin_Params()
        {
            Assert.AreEqual(9, Helper.Max(3, 9, 5));
            Assert.AreEqual(3, Helper.Min(3, 9, 5));
            Assert.AreEqual(9.5f, Helper.Max(1.5f, 9.5f, 4f));
            Assert.AreEqual(1.5f, Helper.Min(1.5f, 9.5f, 4f));
        }

        [TestMethod]
        public void MaxAndMin_Empty_ReturnDefault()
        {
            Assert.AreEqual(0, Helper.Max<int>());
            Assert.AreEqual(0, Helper.Min<int>());
        }

        [TestMethod]
        public void NextAndPrev_WrapAround()
        {
            Assert.AreEqual(3, Helper.Next(2, 5));
            Assert.AreEqual(0, Helper.Next(4, 5));
            Assert.AreEqual(2, Helper.Prev(3, 5));
            Assert.AreEqual(4, Helper.Prev(0, 5));
        }

        [TestMethod]
        public void NextPairAndNextOdd()
        {
            Assert.AreEqual(4, 4.NextPair());
            Assert.AreEqual(6, 5.NextPair());
            Assert.AreEqual(5, 4.NextOdd());
            Assert.AreEqual(5, 5.NextOdd());
        }

        [TestMethod]
        public void NextPowerOfTwo_KnownValues()
        {
            Assert.AreEqual(0, Helper.NextPowerOfTwo(0));
            Assert.AreEqual(1, Helper.NextPowerOfTwo(1));
            Assert.AreEqual(8, Helper.NextPowerOfTwo(5));
            Assert.AreEqual(16, Helper.NextPowerOfTwo(16));
            Assert.AreEqual(32, Helper.NextPowerOfTwo(17));
        }

        [TestMethod]
        public void Join_WithAndWithoutSeparator()
        {
            Assert.AreEqual("a,b,c", ((IEnumerable<string>)["a", "b", "c"]).Join(","));
            Assert.AreEqual("abc", ((IEnumerable<string>)["a", "b", "c"]).Join());
            Assert.AreEqual("", ((IEnumerable<string>)[]).Join(","));
        }

        [TestMethod]
        public void PopFirstAndPopLast_RemoveEnds()
        {
            var list = new List<int> { 1, 2, 3 };

            Assert.AreEqual(1, list.PopFirst());
            Assert.AreEqual(3, list.PopLast());
            Assert.AreSequenceEqual([2], list);
        }

        [TestMethod]
        public void CompareLists_Cases()
        {
            var list = new List<int> { 1, 2, 3 };

            Assert.IsTrue(Helper.CompareLists(list, list));
            Assert.IsTrue(Helper.CompareLists(list, [1, 2, 3]));
            Assert.IsFalse(Helper.CompareLists(list, [1, 2]));
            Assert.IsFalse(Helper.CompareLists(list, [1, 2, 4]));
            Assert.IsFalse(Helper.CompareLists(list, null));
        }

        [TestMethod]
        public void CompareArrays_Cases()
        {
            int[] array = [1, 2, 3];

            Assert.IsTrue(Helper.CompareArrays(array, array));
            Assert.IsTrue(Helper.CompareArrays(array, [1, 2, 3]));
            Assert.IsFalse(Helper.CompareArrays(array, [1, 2]));
            Assert.IsFalse(Helper.CompareArrays(array, [1, 2, 4]));
            Assert.IsFalse(Helper.CompareArrays(array, null));
        }

        [TestMethod]
        public void Truncate_NullShortAndLong()
        {
            Assert.IsEmpty(Helper.Truncate((int[])null, 3));
            Assert.AreSequenceEqual([1, 2, 3], Helper.Truncate([1, 2, 3], 5));
            Assert.AreSequenceEqual([1, 2], Helper.Truncate([1, 2, 3], 2));
        }

        [TestMethod]
        public void SortDistinct_NullEmptySingleAndDuplicates()
        {
            Assert.Throws<ArgumentNullException>(() => Helper.SortDistinct((int[])null));
            Assert.IsEmpty(Helper.SortDistinct(Array.Empty<int>()));
            Assert.AreSequenceEqual([7], Helper.SortDistinct([7]));
            Assert.AreSequenceEqual([1, 2, 3], Helper.SortDistinct([3, 1, 2, 1, 3]));
        }

        [TestMethod]
        public void Distinct_PreservesOrder()
        {
            Assert.Throws<ArgumentNullException>(() => Helper.Distinct((int[])null));
            Assert.IsEmpty(Helper.Distinct(Array.Empty<int>()));
            Assert.AreSequenceEqual([3, 1, 2], Helper.Distinct([3, 1, 2, 1, 3]));
        }

        [TestMethod]
        public void Take_NormalClampAndInvalid()
        {
            Assert.Throws<ArgumentNullException>(() => Helper.Take((int[])null, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => Helper.Take([1, 2], -1));

            Assert.AreSequenceEqual([1, 2], Helper.Take([1, 2, 3], 2));
            Assert.AreSequenceEqual([1, 2, 3], Helper.Take([1, 2, 3], 10));
        }

        #endregion

        #region Stacks and concurrent

        [TestMethod]
        public void PushRange_PushesInOrder()
        {
            var stack = new Stack<int>();
            stack.Push(1);
            stack.PushRange([10, 20]);

            Assert.AreEqual(20, stack.Pop());
            Assert.AreEqual(10, stack.Pop());
            Assert.AreEqual(1, stack.Pop());
        }

        [TestMethod]
        public void PushRange_EmptyOrNull_NoOp()
        {
            var stack = new Stack<int>();
            stack.Push(1);

            stack.PushRange([]);
            stack.PushRange(null);

            Assert.HasCount(1, stack);
        }

        [TestMethod]
        public void Clear_ConcurrentBag_EmptiesIt()
        {
            var bag = new ConcurrentBag<int>
            {
                1,
                2,
                3
            };

            bag.Clear();

            Assert.IsTrue(bag.IsEmpty);
        }

        #endregion

        #region Conversions

        [TestMethod]
        public void ToRawRect_FromRectIAndRect()
        {
            Vortice.RawRect fromInt = new RectI(1, 2, 3, 4).ToRawRect();
            Assert.AreEqual(1, fromInt.Left);
            Assert.AreEqual(2, fromInt.Top);
            Assert.AreEqual(4, fromInt.Right);
            Assert.AreEqual(6, fromInt.Bottom);

            Vortice.RawRect fromFloat = new Rect(1.5f, 2.5f, 3.5f, 4.5f).ToRawRect();
            Assert.AreEqual(1, fromFloat.Left);
            Assert.AreEqual(2, fromFloat.Top);
            Assert.AreEqual(5, fromFloat.Right);
            Assert.AreEqual(7, fromFloat.Bottom);
        }

        [TestMethod]
        public void ToRectI_FromRawRect()
        {
            RectI rect = new Vortice.RawRect(1, 2, 5, 7).ToRectI();

            Assert.AreEqual(1, rect.X);
            Assert.AreEqual(2, rect.Y);
            Assert.AreEqual(4, rect.Width);
            Assert.AreEqual(5, rect.Height);
        }

        [TestMethod]
        public void ToRect_FromRectI()
        {
            Vortice.Mathematics.Rect rect = new RectI(1, 2, 3, 4).ToRect();

            Assert.AreEqual(1f, rect.Left, Tolerance);
            Assert.AreEqual(2f, rect.Top, Tolerance);
            Assert.AreEqual(4f, rect.Right, Tolerance);
            Assert.AreEqual(6f, rect.Bottom, Tolerance);
        }

        [TestMethod]
        public void ColorConversions()
        {
            Color4 toFloat = new Color(10, 20, 30, 40).ToColor4();
            Assert.AreEqual(10f / 255f, toFloat.Red, Tolerance);
            Assert.AreEqual(20f / 255f, toFloat.Green, Tolerance);
            Assert.AreEqual(30f / 255f, toFloat.Blue, Tolerance);
            Assert.AreEqual(40f / 255f, toFloat.Alpha, Tolerance);

            Vortice.Mathematics.Color3 toVortice = new Color3(0.2f, 0.4f, 0.6f).ToColor3();
            Assert.AreEqual(0.2f, toVortice.R, Tolerance);
            Assert.AreEqual(0.4f, toVortice.G, Tolerance);
            Assert.AreEqual(0.6f, toVortice.B, Tolerance);
        }

        [TestMethod]
        public void SizeAndVectorConversions()
        {
            Vortice.Mathematics.Size size = new Vector2(3f, 4f).ToSize();
            Assert.AreEqual(3f, size.Width, Tolerance);
            Assert.AreEqual(4f, size.Height, Tolerance);

            System.Numerics.Vector2 back = size.ToVector2();
            Assert.AreEqual(3f, back.X, Tolerance);
            Assert.AreEqual(4f, back.Y, Tolerance);

            Vector3I v3 = new Vortice.Mathematics.Int3(1, 2, 3).ToVector3I();
            Assert.AreEqual(1, v3.X);
            Assert.AreEqual(2, v3.Y);
            Assert.AreEqual(3, v3.Z);

            Vortice.Mathematics.Int2 i2 = new Vector2I(4, 5).ToInt2();
            Assert.AreEqual(4, i2.X);
            Assert.AreEqual(5, i2.Y);
        }

        [TestMethod]
        public void RandomGenerator_ReturnsSharedInstance()
        {
            Random generator = Helper.RandomGenerator;
            Assert.IsNotNull(generator);
            Assert.AreSame(generator, Helper.RandomGenerator);
        }

        [TestMethod]
        public void CreateArray_UintLengthOverloads()
        {
            Assert.AreSequenceEqual([7, 7, 7], Helper.CreateArray(3u, 7));
            Assert.AreSequenceEqual([9u, 9u], Helper.CreateArray<uint>(2u, () => 9u));
            Assert.AreSequenceEqual([0, 2, 4], Helper.CreateArray(3u, i => i * 2));
        }

        [TestMethod]
        public void MaxAndMin_AscendingAndDescendingReplacement()
        {
            Assert.AreEqual(3, Helper.Max(1, 2, 3));
            Assert.AreEqual(1, Helper.Min(3, 2, 1));
            Assert.AreEqual(0.75f, Helper.Max(0.25f, 0.75f, 0.5f), Tolerance);
            Assert.AreEqual(0.25f, Helper.Min(0.75f, 0.25f, 0.5f), Tolerance);
        }

        [TestMethod]
        public void CompareLists_NullFirstArgument_ReturnsFalse()
        {
            Assert.IsFalse(Helper.CompareLists(null, [1, 2, 3]));
        }

        [TestMethod]
        public void SortDistinct_AllDuplicates()
        {
            Assert.AreSequenceEqual([2], Helper.SortDistinct([2, 2]));
        }

        [TestMethod]
        public void Distinct_SingleElement()
        {
            Assert.AreSequenceEqual([7], Helper.Distinct([7]));
        }

        [TestMethod]
        public void RectConversionOverloads()
        {
            Vortice.Mathematics.RectI vInt = Helper.ToRectI(new RectI(1, 2, 3, 4));
            Assert.AreEqual(1, vInt.X);
            Assert.AreEqual(2, vInt.Y);
            Assert.AreEqual(3, vInt.Width);
            Assert.AreEqual(4, vInt.Height);

            Vortice.Mathematics.RectI vFloat = Helper.ToRectI(new Rect(1.5f, 2.5f, 3.5f, 4.5f));
            Assert.AreEqual(1, vFloat.X);
            Assert.AreEqual(2, vFloat.Y);
            Assert.AreEqual(3, vFloat.Width);
            Assert.AreEqual(4, vFloat.Height);

            Rect fromRaw = Helper.ToRect(new Vortice.RawRect(1, 2, 5, 7));
            Assert.AreEqual(1f, fromRaw.X, Tolerance);
            Assert.AreEqual(2f, fromRaw.Y, Tolerance);
            Assert.AreEqual(4f, fromRaw.Width, Tolerance);
            Assert.AreEqual(5f, fromRaw.Height, Tolerance);

            Vortice.Mathematics.Rect vRect = Helper.ToRect(new Rect(1.5f, 2.5f, 3.5f, 4.5f));
            Assert.AreEqual(1.5f, vRect.Left, Tolerance);
            Assert.AreEqual(2.5f, vRect.Top, Tolerance);
            Assert.AreEqual(3.5f, vRect.Width, Tolerance);
            Assert.AreEqual(4.5f, vRect.Height, Tolerance);
        }

        [TestMethod]
        public void IntAndSizeConversionOverloads()
        {
            Vortice.Mathematics.Int3 i3 = Helper.ToInt3(new Vector3I(1, 2, 3));
            Assert.AreEqual(1, i3.X);
            Assert.AreEqual(2, i3.Y);
            Assert.AreEqual(3, i3.Z);

            Vector2I fromSizeI = Helper.ToVector2I(new Vortice.Mathematics.SizeI(4, 5));
            Assert.AreEqual(4, fromSizeI.X);
            Assert.AreEqual(5, fromSizeI.Y);

            Vector2I fromInt2 = Helper.ToVector2I(new Vortice.Mathematics.Int2(6, 7));
            Assert.AreEqual(6, fromInt2.X);
            Assert.AreEqual(7, fromInt2.Y);

            Vector3I fromSize3 = Helper.ToVector3I(new Vortice.Mathematics.Size3(1, 2, 3));
            Assert.AreEqual(1, fromSize3.X);
            Assert.AreEqual(2, fromSize3.Y);
            Assert.AreEqual(3, fromSize3.Z);

            Vortice.Mathematics.SizeI sizeI = Helper.ToSizeI(new Vector2I(8, 9));
            Assert.AreEqual(8, sizeI.Width);
            Assert.AreEqual(9, sizeI.Height);

            Vortice.Mathematics.Size3 size3 = Helper.ToSize3(new Vector3I(1, 2, 3));
            Assert.AreEqual(1, size3.Width);
            Assert.AreEqual(2, size3.Height);
            Assert.AreEqual(3, size3.Depth);

            var fromSize = Helper.ToVector2(new Vortice.Mathematics.Size(3f, 4f));
            Assert.AreEqual(3f, fromSize.X, Tolerance);
            Assert.AreEqual(4f, fromSize.Y, Tolerance);
        }

        [TestMethod]
        public void ColorConversionOverloads()
        {
            Color fromVorticeColor4 = Helper.ToColor(new Vortice.Mathematics.Color4(1f, 0.5f, 0f, 1f));
            Assert.AreEqual(255, fromVorticeColor4.R);
            Assert.AreEqual(127, fromVorticeColor4.G);
            Assert.AreEqual(0, fromVorticeColor4.B);
            Assert.AreEqual(255, fromVorticeColor4.A);

            Color3 fromVorticeColor3 = Helper.ToColor3(new Vortice.Mathematics.Color3(0.2f, 0.4f, 0.6f));
            Assert.AreEqual(0.2f, fromVorticeColor3.Red, Tolerance);
            Assert.AreEqual(0.4f, fromVorticeColor3.Green, Tolerance);
            Assert.AreEqual(0.6f, fromVorticeColor3.Blue, Tolerance);

            Color4 color4 = Helper.ToColor4(new Vortice.Mathematics.Color4(0.2f, 0.4f, 0.6f, 0.8f));
            Assert.AreEqual(0.2f, color4.Red, Tolerance);
            Assert.AreEqual(0.4f, color4.Green, Tolerance);
            Assert.AreEqual(0.6f, color4.Blue, Tolerance);
            Assert.AreEqual(0.8f, color4.Alpha, Tolerance);
        }

        #endregion
    }
}