using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.MathematicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class PickingRayTests
    {
        public TestContext TestContext { get; set; }

        static Vector3 position;
        static Vector3 direction;
        static Ray testRay;
        static PickingHullTypes testRayParams;
        static float testRayLength;
        static PickingHullTypes facingOnlyParams;
        static PickingHullTypes allFacesParams;
        static float badRayLength;
        static Segment testSegment;
        static Segment testSegmentWithParams;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            position = Vector3.One;
            direction = Vector3.Normalize(Vector3.One);
            testRay = new Ray(position, direction);
            testRayParams = PickingHullTypes.Geometry;
            testRayLength = 100f;

            facingOnlyParams = PickingHullTypes.FacingOnly;
            allFacesParams = PickingHullTypes.None;

            badRayLength = -1;
            testSegment = new Segment(Vector3.Zero, Vector3.UnitX);
            testSegmentWithParams = new Segment(Vector3.Zero, new Vector3(3, 4, 0));
        }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod()]
        public void RayConstructorTest1()
        {
            var p = new PickingRay(testRay);

            Assert.AreEqual(testRay.Position, p.Position);
            Assert.AreEqual(testRay.Direction, p.Direction);
            Assert.AreEqual(float.MaxValue, p.Length);
            Assert.AreEqual(PickingHullTypes.Default, p.PickingParams);
        }
        [TestMethod()]
        public void RayConstructorTest2()
        {
            var p = new PickingRay(testRay, testRayParams);

            Assert.AreEqual(testRay.Position, p.Position);
            Assert.AreEqual(testRay.Direction, p.Direction);
            Assert.AreEqual(float.MaxValue, p.Length);
            Assert.AreEqual(testRayParams, p.PickingParams);
        }
        [TestMethod()]
        public void RayConstructorTest3()
        {
            var p = new PickingRay(testRay, testRayParams, testRayLength);

            Assert.AreEqual(testRay.Position, p.Position);
            Assert.AreEqual(testRay.Direction, p.Direction);
            Assert.AreEqual(testRayLength, p.Length);
            Assert.AreEqual(testRayParams, p.PickingParams);
        }
        [TestMethod()]
        public void RayConstructorTest4()
        {
            var p = new PickingRay(position, direction);

            Assert.AreEqual(position, p.Position);
            Assert.AreEqual(direction, p.Direction);
            Assert.AreEqual(float.MaxValue, p.Length);
            Assert.AreEqual(PickingHullTypes.Default, p.PickingParams);
        }
        [TestMethod()]
        public void RayConstructorTest5()
        {
            var p = new PickingRay(position, direction, testRayParams);

            Assert.AreEqual(position, p.Position);
            Assert.AreEqual(direction, p.Direction);
            Assert.AreEqual(float.MaxValue, p.Length);
            Assert.AreEqual(testRayParams, p.PickingParams);
        }
        [TestMethod()]
        public void RayConstructorTest6()
        {
            var p = new PickingRay(position, direction, testRayParams, testRayLength);

            Assert.AreEqual(position, p.Position);
            Assert.AreEqual(direction, p.Direction);
            Assert.AreEqual(testRayLength, p.Length);
            Assert.AreEqual(testRayParams, p.PickingParams);
        }

        [TestMethod()]
        public void FacingOnlyTest()
        {
            var p = new PickingRay(position, direction, facingOnlyParams);

            Assert.IsTrue(p.FacingOnly);
        }
        [TestMethod()]
        public void AllFacesTest()
        {
            var p = new PickingRay(position, direction, allFacesParams);

            Assert.IsFalse(p.FacingOnly);
        }

        [TestMethod()]
        public void MaxDistanceTest()
        {
            Assert.Throws<ArgumentException>(() => { var p = new PickingRay(position, direction, allFacesParams, badRayLength); });
        }

        [TestMethod()]
        public void ImplicitConversionTest1()
        {
            var ray = new Ray(position, direction);
            PickingRay p = ray;

            Assert.AreEqual(testRay.Position, p.Position);
            Assert.AreEqual(testRay.Direction, p.Direction);
            Assert.AreEqual(float.MaxValue, p.Length);
            Assert.AreEqual(PickingHullTypes.Default, p.PickingParams);
        }
        [TestMethod()]
        public void ImplicitConversionTest2()
        {
            var ray = new PickingRay(position, direction);
            Ray p = ray;

            Assert.AreEqual(testRay.Position, p.Position);
            Assert.AreEqual(testRay.Direction, p.Direction);
        }

        [TestMethod()]
        public void SegmentConstructorTest()
        {
            var p = new PickingRay(testSegment);

            Assert.AreEqual(testSegment.Point1, p.Position);
            Assert.AreEqual(testSegment.Direction, p.Direction);
            Assert.AreEqual(testSegment.Length, p.Length);
            Assert.AreEqual(PickingHullTypes.Default, p.PickingParams);
        }
        [TestMethod()]
        public void SegmentConstructorWithParamsTest()
        {
            var p = new PickingRay(testSegmentWithParams, testRayParams);

            Assert.AreEqual(testSegmentWithParams.Point1, p.Position);
            Assert.AreEqual(testSegmentWithParams.Direction, p.Direction);
            Assert.AreEqual(testSegmentWithParams.Length, p.Length);
            Assert.AreEqual(testRayParams, p.PickingParams);
        }

        [TestMethod()]
        public void TargetPropertyTest()
        {
            var p = new PickingRay(position, direction, allFacesParams, testRayLength);

            Vector3 expectedTarget = position + direction * testRayLength;
            Assert.AreEqual(expectedTarget, p.Target);
        }
        [TestMethod()]
        public void TargetPropertyZeroLengthTest()
        {
            var p = new PickingRay(position, direction, allFacesParams, 0f);

            Assert.AreEqual(position, p.Target);
        }

        [TestMethod()]
        public void EqualsTest()
        {
            var p1 = new PickingRay(position, direction, testRayParams, testRayLength);
            var p2 = new PickingRay(position, direction, testRayParams, testRayLength);

            Assert.IsTrue(p1.Equals(p2));
        }
        [TestMethod()]
        public void EqualsDifferentPositionTest()
        {
            var p1 = new PickingRay(position, direction, testRayParams, testRayLength);
            var p2 = new PickingRay(Vector3.Zero, direction, testRayParams, testRayLength);

            Assert.IsFalse(p1.Equals(p2));
        }
        [TestMethod()]
        public void EqualsDifferentDirectionTest()
        {
            var p1 = new PickingRay(position, direction, testRayParams, testRayLength);
            var p2 = new PickingRay(position, Vector3.UnitX, testRayParams, testRayLength);

            Assert.IsFalse(p1.Equals(p2));
        }
        [TestMethod()]
        public void EqualsDifferentLengthTest()
        {
            var p1 = new PickingRay(position, direction, testRayParams, testRayLength);
            var p2 = new PickingRay(position, direction, testRayParams, testRayLength * 2);

            Assert.IsFalse(p1.Equals(p2));
        }
        [TestMethod()]
        public void EqualsDifferentPickingParamsTest()
        {
            var p1 = new PickingRay(position, direction, testRayParams, testRayLength);
            var p2 = new PickingRay(position, direction, PickingHullTypes.FacingOnly, testRayLength);

            Assert.IsFalse(p1.Equals(p2));
        }

        [TestMethod()]
        public void EqualsObjectTest()
        {
            var p1 = new PickingRay(position, direction, testRayParams, testRayLength);
            object p2 = new PickingRay(position, direction, testRayParams, testRayLength);

            Assert.IsTrue(p1.Equals(p2));
        }
        [TestMethod()]
        public void EqualsObjectNullTest()
        {
            var p1 = new PickingRay(position, direction, testRayParams, testRayLength);
            object p2 = null;

            Assert.IsFalse(p1.Equals(p2));
        }
        [TestMethod()]
        public void EqualsObjectDifferentTypeTest()
        {
            var p1 = new PickingRay(position, direction, testRayParams, testRayLength);
            object p2 = "not a picking ray";

            Assert.IsFalse(p1.Equals(p2));
        }

        [TestMethod()]
        public void OperatorEqualTest()
        {
            var p1 = new PickingRay(position, direction, testRayParams, testRayLength);
            var p2 = new PickingRay(position, direction, testRayParams, testRayLength);

            Assert.IsTrue(p1 == p2);
        }
        [TestMethod()]
        public void OperatorNotEqualTest()
        {
            var p1 = new PickingRay(position, direction, testRayParams, testRayLength);
            var p2 = new PickingRay(Vector3.Zero, direction, testRayParams, testRayLength);

            Assert.IsTrue(p1 != p2);
        }

        [TestMethod()]
        public void GetHashCodeTest()
        {
            var p1 = new PickingRay(position, direction, testRayParams, testRayLength);
            var p2 = new PickingRay(position, direction, testRayParams, testRayLength);

            Assert.AreEqual(p1.GetHashCode(), p2.GetHashCode());
        }

        [TestMethod()]
        public void DirectionNormalizedTest()
        {
            Vector3 unnormalized = new (3, 4, 0);
            var p = new PickingRay(position, unnormalized, allFacesParams, testRayLength);

            Assert.AreEqual(Vector3.Normalize(unnormalized), p.Direction);
        }
    }
}

