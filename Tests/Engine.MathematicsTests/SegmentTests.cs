using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Engine.MathematicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class SegmentTests
    {
        public TestContext TestContext { get; set; }

        const float ZeroTolerance = 0.0001f;

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod]
        public void Constructors_DefaultConstructor_ReturnsValidSegment()
        {
            var segment = new Segment();

            Assert.AreEqual(Vector3.Zero, segment.Point1);
            Assert.AreEqual(Vector3.Zero, segment.Point2);
        }

        [TestMethod]
        public void Constructor_TwoPoints_CreatesSegmentWithCorrectPoints()
        {
            var point1 = new Vector3(1f, 2f, 3f);
            var point2 = new Vector3(4f, 5f, 6f);

            var segment = new Segment(point1, point2);

            Assert.AreEqual(point1, segment.Point1);
            Assert.AreEqual(point2, segment.Point2);
        }

        [TestMethod]
        public void Constructor_Array_CreatesSegmentWithCorrectPoints()
        {
            Assert.ThrowsExactly<ArgumentException>(() => new Segment([new Vector3(0f)]));
            Assert.ThrowsExactly<ArgumentException>(() => new Segment([
                new Vector3(0f, 0f, 0f),
                new Vector3(10f, 10f, 10f),
                new Vector3(20f, 20f, 20f)
            ]));
        }

        [TestMethod]
        public void Length_Property_ReturnsCorrectDistance()
        {
            var segment = new Segment(new Vector3(0f, 0f, 0f), new Vector3(3f, 4f, 0f));

            Assert.AreEqual(5f, segment.Length);
        }

        [TestMethod]
        public void LengthSquared_Property_ReturnsCorrectDistanceSquared()
        {
            var segment = new Segment(new Vector3(0f, 0f, 0f), new Vector3(2f, 3f, 6f));

            Assert.AreEqual(49f, segment.LengthSquared);
        }

        [TestMethod]
        public void Direction_Property_ReturnsNormalizedVector()
        {
            var segment = new Segment(new Vector3(0f, 0f, 0f), new Vector3(12f, 5f, 0f));

            // The direction should be (12, 5, 0) normalized -> approximately (0.923, 0.385, 0)
            Assert.AreEqual(12.0f / 13.0f, segment.Direction.X, ZeroTolerance);
            Assert.AreEqual(5.0f / 13.0f, segment.Direction.Y, ZeroTolerance);
            Assert.AreEqual(0.0f, segment.Direction.Z, ZeroTolerance);
        }

        [TestMethod]
        public void Direction_Property_IsNormalized()
        {
            var segment = new Segment(new Vector3(0f, 0f, 0f), new Vector3(12f, 5f, 0f));

            // The direction should be normalized (length = 1)
            Assert.AreEqual(1.0f, segment.Direction.Length());
        }

        [TestMethod]
        public void Operators_Equality_ReturnsCorrectResults()
        {
            var segment1 = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));
            var segment2 = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));
            var segment3 = new Segment(new Vector3(7f, 8f, 9f), new Vector3(10f, 11f, 12f));

            Assert.AreEqual(segment1, segment2);
            Assert.AreNotEqual(segment1, segment3);
        }

        [TestMethod]
        public void Operators_Inequality_ReturnsCorrectResults()
        {
            var segment1 = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));
            var segment2 = new Segment(new Vector3(7f, 8f, 9f), new Vector3(10f, 11f, 12f));

            Assert.AreNotEqual(segment1, segment2);
        }

        [TestMethod]
        public void GetHashCode_ReturnsDifferentValuesForDifferentSegments()
        {
            var segment1 = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));
            var segment2 = new Segment(new Vector3(7f, 8f, 9f), new Vector3(10f, 11f, 12f));

            Assert.AreNotEqual(segment1.GetHashCode(), segment2.GetHashCode());
        }

        [TestMethod]
        public void GetHashCode_ReturnsSameValuesForEqualSegments()
        {
            var segment1 = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));
            var segment2 = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));

            Assert.AreEqual(segment1.GetHashCode(), segment2.GetHashCode());
        }

        [TestMethod]
        public void ToString_Method_ReturnsExpectedFormat()
        {
            var segment = new Segment(new Vector3(0f, 0f, 0f), new Vector3(3f, 4f, 5f));

            var result = segment.ToString();
            Assert.IsNotNull(result);
            Assert.Contains("X:0 Y:0 Z:0", result);
            Assert.Contains("X:3 Y:4 Z:5", result);
        }

        [TestMethod]
        public void ToString_Method_WithFormat_ReturnsExpectedFormat()
        {
            var segment = new Segment(new Vector3(0, 0, 0), new Vector3(10, 20, 0));

            var result = segment.ToString("G6");
            Assert.IsNotNull(result);
        }

        [TestMethod]
        public void ToString_Method_WithFormatAndProvider_ReturnsExpectedFormat()
        {
            var segment = new Segment(new Vector3(0f, 0f, 0f), new Vector3(10f, 20f, 30f));

            var result = segment.ToString(CultureInfo.CurrentCulture);
            Assert.IsNotNull(result);
            result = segment.ToString("G6", CultureInfo.CurrentCulture);
            Assert.IsNotNull(result);
        }

        [TestMethod]
        public void ToRay_Method_ReturnsCorrectRay()
        {
            Vector3 segment1Point1 = new(0f, 0f, 0f);
            Vector3 segment1Point2 = new(5f, 5f, 5f);

            var segment1 = new Segment(segment1Point1, segment1Point2);
            var ray = segment1.ToRay(out float outLength);

            // Expected length: sqrt(5^2 + 5^2 + 5^2) = sqrt(75) ≈ 8.6602545
            Assert.AreEqual(8.660254f, outLength, ZeroTolerance);
            Assert.AreEqual(Vector3.Zero, ray.Position);
            // Direction should be normalized (1, 1, 1) -> approximately (0.577, 0.577, 0.577) = (1/sqrt(3), 1/sqrt(3), 1/sqrt(3))
            Assert.AreEqual(ray.Direction.X, 1.0f / (float)Math.Sqrt(3), ZeroTolerance);
            Assert.AreEqual(ray.Direction.Y, 1.0f / (float)Math.Sqrt(3), ZeroTolerance);
            Assert.AreEqual(ray.Direction.Z, 1.0f / (float)Math.Sqrt(3), ZeroTolerance);
        }

        [TestMethod]
        public void NearEqual_Method_SameSegments_ReturnsTrue()
        {
            var segment1 = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));
            var segment2 = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));

            Assert.IsTrue(Segment.NearEqual(ref segment1, ref segment2));
            Assert.IsTrue(Segment.NearEqual(segment1, segment2));
        }

        [TestMethod]
        public void NearEqual_Method_DifferentSegments_ReturnsFalse()
        {
            var segment1 = new Segment(new Vector3(0f, 0f, 0f), new Vector3(10f, 20f, 30f));
            var segment2 = new Segment(new Vector3(10f, 20f, 30f), new Vector3(40f, 50f, 60f));

            Assert.IsFalse(Segment.NearEqual(ref segment1, ref segment2));
            Assert.IsFalse(Segment.NearEqual(segment1, segment2));
        }

        [TestMethod]
        public void NearEqual_Method_WithCustomEpsilon_ReturnsCorrectResult()
        {
            var segment1 = new Segment(new Vector3(0f, 0f, 0f), new Vector3(10f, 20f, 30f));
            var segment2 = new Segment(new Vector3(5f, 5f, 5f), new Vector3(15f, 25f, 35f));

            Assert.IsFalse(Segment.NearEqual(ref segment1, ref segment2));
            Assert.IsTrue(Segment.NearEqual(ref segment1, ref segment2, 9.0f));
            Assert.IsFalse(Segment.NearEqual(segment1, segment2));
            Assert.IsTrue(Segment.NearEqual(segment1, segment2, 9.0f));
        }

        [TestMethod]
        public void Equals_Method_RefParameter_ReturnsCorrectResult()
        {
            var segment1 = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));
            var segment2 = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));

            // Test with ref parameter - should return true for equal segments
            Assert.IsTrue(segment1.Equals(ref segment2));
            Assert.IsTrue(segment1 == segment2);
            Assert.IsFalse(segment1 != segment2);

            // Test with different segments - should return false
            var segment3 = new Segment(new Vector3(7f, 8f, 9f), new Vector3(10f, 11f, 12f));
            Assert.IsFalse(segment1.Equals(ref segment3));
            Assert.IsFalse(segment1 == segment3);
            Assert.IsTrue(segment1 != segment3);
        }

        [TestMethod]
        public void Equals_Method_ValueParameter_ReturnsCorrectResult()
        {
            var segment1 = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));
            var segment2 = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));

            // Test with value parameter - should return true for equal segments
            Assert.IsTrue(segment1.Equals(segment2));
            Assert.IsTrue(segment1 == segment2);
            Assert.IsFalse(segment1 != segment2);

            // Test with different segments - should return false
            var segment3 = new Segment(new Vector3(7f, 8f, 9f), new Vector3(10f, 11f, 12f));
            Assert.IsFalse(segment1.Equals(segment3));
            Assert.IsFalse(segment1 == segment3);
            Assert.IsTrue(segment1 != segment3);
        }

        [TestMethod]
        public void Equals_Method_ObjectParameter_ReturnsCorrectResult()
        {
            var segment = new Segment(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f));

            // Test with same type - should return true for equal segments
            Assert.IsTrue(segment.Equals(segment));

            // Test with null object - should return false
            Assert.IsFalse(segment.Equals((object)null));

            // Test with different type - should return false
            Assert.IsFalse(segment.Equals("string"));
            Assert.IsFalse(segment.Equals(123));
        }
    }
}
