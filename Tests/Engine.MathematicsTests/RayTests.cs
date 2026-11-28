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
    public class RayTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        const float ZeroTolerance = 0.0001f;

        #region Fields

        [TestMethod]
        public void Fields_PositionAndDirection_Accessible()
        {
            var ray = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            Assert.AreEqual(1f, ray.Position.X);
            Assert.AreEqual(2f, ray.Position.Y);
            Assert.AreEqual(3f, ray.Position.Z);

            Assert.AreEqual(0f, ray.Direction.X);
            Assert.AreEqual(1f, ray.Direction.Y);
            Assert.AreEqual(0f, ray.Direction.Z);

            ray.Position = new Vector3(5f, 6f, 7f);
            ray.Direction = new Vector3(0f, 0f, 1f);

            Assert.AreEqual(5f, ray.Position.X);
            Assert.AreEqual(6f, ray.Position.Y);
            Assert.AreEqual(7f, ray.Position.Z);

            Assert.AreEqual(0f, ray.Direction.X);
            Assert.AreEqual(0f, ray.Direction.Y);
            Assert.AreEqual(1f, ray.Direction.Z);
        }

        #endregion

        #region Constructor

        [TestMethod]
        public void Constructor_SetsPositionAndDirection()
        {
            var position = new Vector3(1f, 2f, 3f);
            var direction = new Vector3(0f, 1f, 0f);

            var ray = new Ray(position, direction);

            Assert.IsTrue(Vector3.NearEqual(ray.Position, position, ZeroTolerance));
            Assert.IsTrue(Vector3.NearEqual(ray.Direction, direction, ZeroTolerance));
        }

        [TestMethod]
        public void Constructor_DirectionNotNormalized()
        {
            var position = Vector3.Zero;
            var direction = new Vector3(3f, 4f, 0f);

            var ray = new Ray(position, direction);

            Assert.IsTrue(Vector3.NearEqual(ray.Position, position, ZeroTolerance));
            Assert.IsTrue(Vector3.NearEqual(ray.Direction, direction, ZeroTolerance));
        }

        #endregion

        #region FromPoints

        [TestMethod]
        public void FromPoints_PositionIsStartPoint()
        {
            var start = new Vector3(1f, 2f, 3f);
            var end = new Vector3(4f, 5f, 6f);

            var ray = Ray.FromPoints(start, end);

            Assert.IsTrue(Vector3.NearEqual(ray.Position, start, ZeroTolerance));
        }

        [TestMethod]
        public void FromPoints_DirectionNormalized()
        {
            var start = Vector3.Zero;
            var end = new Vector3(3f, 4f, 0f);

            var ray = Ray.FromPoints(start, end);

            float directionLength = ray.Direction.Length();
            Assert.AreEqual(1f, directionLength, ZeroTolerance);
        }

        [TestMethod]
        public void FromPoints_DirectionPointsFromStartToEnd()
        {
            var start = new Vector3(0f, 0f, 0f);
            var end = new Vector3(1f, 0f, 0f);

            var ray = Ray.FromPoints(start, end);

            Assert.IsTrue(Vector3.NearEqual(ray.Direction, Vector3.UnitX, ZeroTolerance));
        }

        [TestMethod]
        public void FromPoints_DirectionCorrectIn3D()
        {
            var start = new Vector3(1f, 1f, 1f);
            var end = new Vector3(4f, 5f, 0f);
            var expectedDirection = Vector3.Normalize(end - start);

            var ray = Ray.FromPoints(start, end);

            Assert.IsTrue(Vector3.NearEqual(ray.Direction, expectedDirection, ZeroTolerance));
        }

        [TestMethod]
        public void FromPoints_SamePoints_ZeroLengthDirection()
        {
            var point = new Vector3(1f, 2f, 3f);

            var ray = Ray.FromPoints(point, point);

            Assert.IsTrue(Vector3.NearEqual(ray.Position, point, ZeroTolerance));
            Assert.IsTrue(Vector3.NearEqual(ray.Direction, Vector3.Zero, ZeroTolerance));
        }

        [TestMethod]
        public void FromPoints_NegativeDirection()
        {
            var start = new Vector3(5f, 5f, 5f);
            var end = new Vector3(0f, 0f, 0f);
            var expectedDirection = Vector3.Normalize(end - start);

            var ray = Ray.FromPoints(start, end);

            Assert.IsTrue(Vector3.NearEqual(ray.Direction, expectedDirection, ZeroTolerance));
        }

        [TestMethod]
        public void FromPoints_WithAxisDirections()
        {
            var start = Vector3.Zero;

            var rayX = Ray.FromPoints(start, Vector3.UnitX);
            var rayY = Ray.FromPoints(start, Vector3.UnitY);
            var rayZ = Ray.FromPoints(start, Vector3.UnitZ);

            Assert.IsTrue(Vector3.NearEqual(rayX.Direction, Vector3.UnitX, ZeroTolerance));
            Assert.IsTrue(Vector3.NearEqual(rayY.Direction, Vector3.UnitY, ZeroTolerance));
            Assert.IsTrue(Vector3.NearEqual(rayZ.Direction, Vector3.UnitZ, ZeroTolerance));
        }

        #endregion
        #region Intersects_Point

        [TestMethod]
        public void Intersects_Point_OnRay_ReturnsTrue()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var point = new Vector3(0f, 0f, 5f);

            Assert.IsTrue(ray.Intersects(ref point));
        }

        [TestMethod]
        public void Intersects_Point_AtOrigin_ReturnsTrue()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitX);
            var point = Vector3.Zero;

            Assert.IsTrue(ray.Intersects(ref point));
        }

        [TestMethod]
        public void Intersects_Point_NotOnRay_ReturnsFalse()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var point = new Vector3(5f, 5f, 5f);

            Assert.IsFalse(ray.Intersects(ref point));
        }

        [TestMethod]
        public void Intersects_Point_BehindRay_ReturnsFalse()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var point = new Vector3(0f, 0f, -5f);

            Assert.IsFalse(ray.Intersects(ref point));
        }

        [TestMethod]
        public void Intersects_Point_OffAxis_ReturnsFalse()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitX);
            var point = new Vector3(3f, 1f, 0f);

            Assert.IsFalse(ray.Intersects(ref point));
        }

        #endregion

        #region Intersects_Ray

        [TestMethod]
        public void Intersects_Ray_Collinear_SameDirection_ReturnsTrue()
        {
            var ray1 = new Ray(Vector3.Zero, Vector3.UnitZ);
            var ray2 = new Ray(new Vector3(0f, 0f, 5f), Vector3.UnitZ);

            Assert.IsTrue(ray1.Intersects(ref ray2));
        }

        [TestMethod]
        public void Intersects_Ray_Collinear_OppositeDirection_ReturnsTrue()
        {
            var ray1 = new Ray(Vector3.Zero, Vector3.UnitZ);
            var ray2 = new Ray(new Vector3(0f, 0f, 5f), -Vector3.UnitZ);

            Assert.IsTrue(ray1.Intersects(ref ray2));
        }

        [TestMethod]
        public void Intersects_Ray_Crossing_ReturnsTrue()
        {
            var ray1 = new Ray(Vector3.Zero, Vector3.UnitX);
            var ray2 = new Ray(new Vector3(5f, 0f, 0f), Vector3.UnitZ);

            Assert.IsTrue(ray1.Intersects(ref ray2));
        }

        [TestMethod]
        public void Intersects_Ray_Parallel_DifferentPositions_ReturnsFalse()
        {
            var ray1 = new Ray(Vector3.Zero, Vector3.UnitZ);
            var ray2 = new Ray(new Vector3(5f, 0f, 0f), Vector3.UnitZ);

            Assert.IsFalse(ray1.Intersects(ref ray2));
        }

        [TestMethod]
        public void Intersects_Ray_Perpendicular_Diverging_ReturnsFalse()
        {
            var ray1 = new Ray(Vector3.Zero, Vector3.UnitX);
            var ray2 = new Ray(new Vector3(0f, 0f, 5f), Vector3.UnitY);

            Assert.IsFalse(ray1.Intersects(ref ray2));
        }

        [TestMethod]
        public void Intersects_Ray_WithOutPoint_IntersectionFound()
        {
            var ray1 = new Ray(Vector3.Zero, Vector3.UnitX);
            var ray2 = new Ray(new Vector3(5f, 0f, 0f), Vector3.UnitZ);

            bool intersects = ray1.Intersects(ref ray2, out Vector3 point);

            Assert.IsTrue(intersects);
            Assert.IsTrue(Vector3.NearEqual(point, new Vector3(5f, 0f, 0f), ZeroTolerance));
        }

        [TestMethod]
        public void Intersects_Ray_WithOutPoint_NoIntersection_ReturnsDefault()
        {
            var ray1 = new Ray(Vector3.Zero, Vector3.UnitZ);
            var ray2 = new Ray(new Vector3(5f, 0f, 0f), Vector3.UnitZ);

            bool intersects = ray1.Intersects(ref ray2, out Vector3 point);

            Assert.IsFalse(intersects);
            Assert.IsTrue(Vector3.NearEqual(point, Vector3.Zero, ZeroTolerance));
        }

        [TestMethod]
        public void Intersects_Ray_WithOutPoint_CollinearIntersection()
        {
            var ray1 = new Ray(new Vector3(0f, 0f, 0f), Vector3.UnitZ);
            var ray2 = new Ray(new Vector3(0f, 0f, 3f), Vector3.UnitZ);

            bool intersects = ray1.Intersects(ref ray2, out Vector3 point);

            Assert.IsTrue(intersects);
            Assert.IsTrue(Vector3.NearEqual(point, new Vector3(0f, 0f, 0f), ZeroTolerance));

            intersects = ray2.Intersects(ref ray1, out point);

            Assert.IsTrue(intersects);
            Assert.IsTrue(Vector3.NearEqual(point, new Vector3(0f, 0f, 3f), ZeroTolerance));
        }

        #endregion

        #region Intersects_Plane

        [TestMethod]
        public void Intersects_Plane_Standard_ReturnsTrue()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var plane = new Plane(Vector3.UnitZ, 5f);

            Assert.IsTrue(ray.Intersects(ref plane));
        }

        [TestMethod]
        public void Intersects_Plane_RayParallelToPlane_ReturnsFalse()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitX);
            var plane = new Plane(Vector3.UnitZ, 5f);

            Assert.IsFalse(ray.Intersects(ref plane));
        }

        [TestMethod]
        public void Intersects_Plane_RayInPlane_ReturnsTrue()
        {
            var ray = new Ray(new Vector3(0f, 0f, 5f), Vector3.UnitZ);
            var plane = new Plane(Vector3.UnitZ, 5f);

            Assert.IsTrue(ray.Intersects(ref plane));
        }

        [TestMethod]
        public void Intersects_Plane_WithOutDistance_IntersectionFound()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var plane = new Plane(Vector3.UnitZ, 5f);

            bool intersects = ray.Intersects(ref plane, out float distance);

            Assert.IsTrue(intersects);
            Assert.AreEqual(5f, distance, ZeroTolerance);
        }

        [TestMethod]
        public void Intersects_Plane_WithOutDistance_NoIntersection_ReturnsZero()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitX);
            var plane = new Plane(Vector3.UnitZ, 5f);

            bool intersects = ray.Intersects(ref plane, out float distance);

            Assert.IsFalse(intersects);
            Assert.AreEqual(float.MaxValue, distance, ZeroTolerance);
        }

        [TestMethod]
        public void Intersects_Plane_WithOutDistance_NegativeDirection()
        {
            var ray = new Ray(new Vector3(0f, 0f, 10f), -Vector3.UnitZ);
            var plane = new Plane(Vector3.UnitZ, 0f);

            bool intersects = ray.Intersects(ref plane, out float distance);

            Assert.IsTrue(intersects);
            Assert.AreEqual(10f, distance, ZeroTolerance);
        }

        [TestMethod]
        public void Intersects_Plane_WithOutPoint_IntersectionFound()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var plane = new Plane(Vector3.UnitZ, 5f);

            bool intersects = ray.Intersects(ref plane, out Vector3 point);

            Assert.IsTrue(intersects);
            Assert.IsTrue(Vector3.NearEqual(point, new Vector3(0f, 0f, 5f), ZeroTolerance));
        }

        [TestMethod]
        public void Intersects_Plane_WithOutPoint_NoIntersection_ReturnsZero()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitX);
            var plane = new Plane(Vector3.UnitZ, 5f);

            bool intersects = ray.Intersects(ref plane, out Vector3 point);

            Assert.IsFalse(intersects);
            Assert.IsTrue(Vector3.NearEqual(point, Vector3.Zero, ZeroTolerance));
        }

        [TestMethod]
        public void Intersects_Plane_WithOutPoint_SkewedPlane()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var plane = new Plane(0f, 0f, -1f, 3f);

            bool intersects = ray.Intersects(ref plane, out Vector3 point);

            Assert.IsTrue(intersects);
            Assert.IsTrue(Vector3.NearEqual(point, new Vector3(0f, 0f, 3f), ZeroTolerance));
        }

        #endregion

        #region Intersects_Triangle

        [TestMethod]
        public void Intersects_Triangle_StandardIntersection_ReturnsTrue()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var v1 = new Vector3(-1f, -1f, 1f);
            var v2 = new Vector3(1f, -1f, 1f);
            var v3 = new Vector3(0f, 1f, 1f);

            Assert.IsTrue(ray.Intersects(ref v1, ref v2, ref v3));
        }

        [TestMethod]
        public void Intersects_Triangle_NoIntersection_ReturnsFalse()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var v1 = new Vector3(-1f, -1f, 5f);
            var v2 = new Vector3(1f, -1f, 5f);
            var v3 = new Vector3(0f, 1f, 5f);

            Assert.IsTrue(ray.Intersects(ref v1, ref v2, ref v3));
        }

        [TestMethod]
        public void Intersects_Triangle_RayBehindTriangle_ReturnsFalse()
        {
            var ray = new Ray(new Vector3(0f, 0f, 10f), Vector3.UnitZ);
            var v1 = new Vector3(-1f, -1f, 0f);
            var v2 = new Vector3(1f, -1f, 0f);
            var v3 = new Vector3(0f, 1f, 0f);

            Assert.IsFalse(ray.Intersects(ref v1, ref v2, ref v3));
        }

        [TestMethod]
        public void Intersects_Triangle_WithOutDistance_IntersectionFound()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var v1 = new Vector3(-1f, -1f, 3f);
            var v2 = new Vector3(1f, -1f, 3f);
            var v3 = new Vector3(0f, 1f, 3f);

            bool intersects = ray.Intersects(ref v1, ref v2, ref v3, out float distance);

            Assert.IsTrue(intersects);
            Assert.AreEqual(3f, distance, ZeroTolerance);
        }

        [TestMethod]
        public void Intersects_Triangle_WithOutDistance_NoIntersection_ReturnsZero()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var v1 = new Vector3(-1f, -1f, 5f);
            var v2 = new Vector3(1f, -1f, 5f);
            var v3 = new Vector3(0f, 1f, 5f);

            bool intersects = ray.Intersects(ref v1, ref v2, ref v3, out float distance);

            Assert.IsTrue(intersects);
            Assert.AreEqual(5f, distance, ZeroTolerance);
        }

        [TestMethod]
        public void Intersects_Triangle_WithOutPoint_IntersectionFound()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var v1 = new Vector3(-1f, -1f, 2f);
            var v2 = new Vector3(1f, -1f, 2f);
            var v3 = new Vector3(0f, 1f, 2f);

            bool intersects = ray.Intersects(ref v1, ref v2, ref v3, out Vector3 point);

            Assert.IsTrue(intersects);
            Assert.IsTrue(Vector3.NearEqual(point, new Vector3(0f, 0f, 2f), ZeroTolerance));
        }

        [TestMethod]
        public void Intersects_Triangle_WithOutPoint_NoIntersection_ReturnsZero()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var v1 = new Vector3(-1f, -1f, 5f);
            var v2 = new Vector3(1f, -1f, 5f);
            var v3 = new Vector3(0f, 1f, 5f);

            bool intersects = ray.Intersects(ref v1, ref v2, ref v3, out Vector3 point);

            Assert.IsTrue(intersects);
            Assert.IsTrue(Vector3.NearEqual(point, new Vector3(0f, 0f, 5f), ZeroTolerance));
        }

        [TestMethod]
        public void Intersects_Triangle_SkewedTriangle()
        {
            var ray = new Ray(new Vector3(0f, 0f, 0f), new Vector3(1f, 1f, 1f));
            var v1 = new Vector3(-2f, -2f, 2f);
            var v2 = new Vector3(2f, -2f, 2f);
            var v3 = new Vector3(0f, 2f, 2f);

            Assert.IsTrue(ray.Intersects(ref v1, ref v2, ref v3));
        }

        #endregion

        #region Intersects_BoundingBox

        [TestMethod]
        public void Intersects_BoundingBox_RayStartsInside_ReturnsTrue()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitX);
            var box = new BoundingBox(new Vector3(-1f), new Vector3(1f));

            Assert.IsTrue(ray.Intersects(ref box));
        }

        [TestMethod]
        public void Intersects_BoundingBox_RayHitsBox_ReturnsTrue()
        {
            var ray = new Ray(new Vector3(-5f, 0f, 0f), Vector3.UnitX);
            var box = new BoundingBox(new Vector3(-1f), new Vector3(1f));

            Assert.IsTrue(ray.Intersects(ref box));
        }

        [TestMethod]
        public void Intersects_BoundingBox_RayMissesBox_ReturnsFalse()
        {
            var ray = new Ray(new Vector3(0f, 0f, 5f), Vector3.UnitZ);
            var box = new BoundingBox(new Vector3(-1f), new Vector3(1f));

            Assert.IsFalse(ray.Intersects(ref box));
        }

        [TestMethod]
        public void Intersects_BoundingBox_ValueParam_ReturnsTrue()
        {
            var ray = new Ray(new Vector3(-5f, 0f, 0f), Vector3.UnitX);
            var box = new BoundingBox(new Vector3(-1f), new Vector3(1f));

            Assert.IsTrue(ray.Intersects(box));
        }

        [TestMethod]
        public void Intersects_BoundingBox_ValueParam_Miss_ReturnsFalse()
        {
            var ray = new Ray(new Vector3(0f, 0f, 5f), Vector3.UnitZ);
            var box = new BoundingBox(new Vector3(-1f), new Vector3(1f));

            Assert.IsFalse(ray.Intersects(box));
        }

        [TestMethod]
        public void Intersects_BoundingBox_WithOutDistance_IntersectionFound()
        {
            var ray = new Ray(new Vector3(-5f, 0f, 0f), Vector3.UnitX);
            var box = new BoundingBox(new Vector3(-1f), new Vector3(1f));

            bool intersects = ray.Intersects(ref box, out float distance);

            Assert.IsTrue(intersects);
            Assert.AreEqual(4f, distance, ZeroTolerance);
        }

        [TestMethod]
        public void Intersects_BoundingBox_WithOutDistance_NoIntersection_ReturnsZero()
        {
            var ray = new Ray(new Vector3(0f, 0f, 5f), Vector3.UnitZ);
            var box = new BoundingBox(new Vector3(-1f), new Vector3(1f));

            bool intersects = ray.Intersects(ref box, out float distance);

            Assert.IsFalse(intersects);
            Assert.AreEqual(float.MaxValue, distance);
        }

        [TestMethod]
        public void Intersects_BoundingBox_WithOutPoint_IntersectionFound()
        {
            var ray = new Ray(new Vector3(-5f, 0f, 0f), Vector3.UnitX);
            var box = new BoundingBox(new Vector3(-1f), new Vector3(1f));

            bool intersects = ray.Intersects(ref box, out Vector3 point);

            Assert.IsTrue(intersects);
            Assert.IsTrue(Vector3.NearEqual(point, new Vector3(-1f, 0f, 0f), ZeroTolerance));
        }

        [TestMethod]
        public void Intersects_BoundingBox_WithOutPoint_NoIntersection_ReturnsZero()
        {
            var ray = new Ray(new Vector3(0f, 0f, 5f), Vector3.UnitZ);
            var box = new BoundingBox(new Vector3(-1f), new Vector3(1f));

            bool intersects = ray.Intersects(ref box, out Vector3 point);

            Assert.IsFalse(intersects);
            Assert.IsTrue(Vector3.NearEqual(point, Vector3.Zero, ZeroTolerance));
        }

        [TestMethod]
        public void Intersects_BoundingBox_DiagonalRay()
        {
            var ray = new Ray(new Vector3(-5f, -5f, -5f), Vector3.One);
            var box = new BoundingBox(new Vector3(-1f), new Vector3(1f));

            Assert.IsTrue(ray.Intersects(ref box));
        }

        #endregion

        #region Intersects_BoundingSphere

        [TestMethod]
        public void Intersects_BoundingSphere_RayHitsSphere_ReturnsTrue()
        {
            var ray = new Ray(new Vector3(-5f, 0f, 0f), Vector3.UnitX);
            var sphere = new BoundingSphere(Vector3.Zero, 2f);

            Assert.IsTrue(ray.Intersects(ref sphere));
        }

        [TestMethod]
        public void Intersects_BoundingSphere_RayStartsInsideSphere_ReturnsTrue()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitX);
            var sphere = new BoundingSphere(Vector3.Zero, 2f);

            Assert.IsTrue(ray.Intersects(ref sphere));
        }

        [TestMethod]
        public void Intersects_BoundingSphere_RayMissesSphere_ReturnsFalse()
        {
            var ray = new Ray(new Vector3(0f, 0f, 5f), Vector3.UnitZ);
            var sphere = new BoundingSphere(Vector3.Zero, 1f);

            Assert.IsFalse(ray.Intersects(ref sphere));
        }

        [TestMethod]
        public void Intersects_BoundingSphere_ValueParam_ReturnsTrue()
        {
            var ray = new Ray(new Vector3(-5f, 0f, 0f), Vector3.UnitX);
            var sphere = new BoundingSphere(Vector3.Zero, 2f);

            Assert.IsTrue(ray.Intersects(sphere));
        }

        [TestMethod]
        public void Intersects_BoundingSphere_ValueParam_Miss_ReturnsFalse()
        {
            var ray = new Ray(new Vector3(0f, 0f, 5f), Vector3.UnitZ);
            var sphere = new BoundingSphere(Vector3.Zero, 1f);

            Assert.IsFalse(ray.Intersects(sphere));
        }

        [TestMethod]
        public void Intersects_BoundingSphere_WithOutDistance_IntersectionFound()
        {
            var ray = new Ray(new Vector3(-5f, 0f, 0f), Vector3.UnitX);
            var sphere = new BoundingSphere(Vector3.Zero, 2f);

            bool intersects = ray.Intersects(ref sphere, out float distance);

            Assert.IsTrue(intersects);
            Assert.AreEqual(3f, distance, ZeroTolerance);
        }

        [TestMethod]
        public void Intersects_BoundingSphere_WithOutDistance_NoIntersection_ReturnsZero()
        {
            var ray = new Ray(new Vector3(0f, 0f, 5f), Vector3.UnitZ);
            var sphere = new BoundingSphere(Vector3.Zero, 1f);

            bool intersects = ray.Intersects(ref sphere, out float distance);

            Assert.IsFalse(intersects);
            Assert.AreEqual(0f, distance, ZeroTolerance);
        }

        [TestMethod]
        public void Intersects_BoundingSphere_WithOutDistanceAndPoint_IntersectionFound()
        {
            var ray = new Ray(new Vector3(-5f, 0f, 0f), Vector3.UnitX);
            var sphere = new BoundingSphere(Vector3.Zero, 2f);

            bool intersects = ray.Intersects(ref sphere, out float distance, out Vector3 point);

            Assert.IsTrue(intersects);
            Assert.AreEqual(3f, distance, ZeroTolerance);
            Assert.IsTrue(Vector3.NearEqual(point, new Vector3(-2f, 0f, 0f), ZeroTolerance));
        }

        [TestMethod]
        public void Intersects_BoundingSphere_WithOutDistanceAndPoint_NoIntersection_ReturnsDefault()
        {
            var ray = new Ray(new Vector3(0f, 0f, 5f), Vector3.UnitZ);
            var sphere = new BoundingSphere(Vector3.Zero, 1f);

            bool intersects = ray.Intersects(ref sphere, out float distance, out Vector3 point);

            Assert.IsFalse(intersects);
            Assert.AreEqual(float.MaxValue, distance, ZeroTolerance);
            Assert.IsTrue(Vector3.NearEqual(point, Vector3.Zero, ZeroTolerance));
        }

        [TestMethod]
        public void Intersects_BoundingSphere_TangentIntersection()
        {
            var ray = new Ray(new Vector3(0f, -2f, 0f), Vector3.UnitX);
            var sphere = new BoundingSphere(Vector3.Zero, 2f);

            Assert.IsTrue(ray.Intersects(ref sphere));
        }

        #endregion

        #region GetPickRay

        [TestMethod]
        public void GetPickRay_ReturnsValidRay()
        {
            var viewport = new Viewport(0, 0, 800, 600);
            var wvp = Matrix4x4.Identity;

            var ray = Ray.GetPickRay(400, 300, viewport, wvp);

            Assert.IsTrue(Vector3.NearEqual(ray.Direction, Vector3.ForwardLH));
        }

        [TestMethod]
        public void GetPickRay_WithPerspectiveMatrix_ReturnsValidDirection()
        {
            var viewport = new Viewport(0, 0, 800, 600);

            float zNear = 0.1f;
            float zFar = 100f;
            var perspective = Matrix4x4.PerspectiveFovLH(
                MathF.PI / 4,
                viewport.Width / viewport.Height,
                zNear, zFar);

            var eye = new Vector3(0, 0, -5);
            var tgt = Vector3.Zero;
            var view = Matrix4x4.LookAtLH(eye, tgt, Vector3.Up);

            var wvp = view * perspective;

            var ray = Ray.GetPickRay(400, 300, viewport, wvp);
            var expectedDir = Vector3.Normalize(tgt - eye);
            var expectedPos = eye + (expectedDir * zNear);

            Assert.IsTrue(Vector3.NearEqual(ray.Position, expectedPos));
            Assert.IsTrue(Vector3.NearEqual(ray.Direction, expectedDir));
            Assert.AreEqual(1f, ray.Direction.Length());
        }

        [TestMethod]
        public void GetPickRay_CornerCoordinate_ReturnsDifferentRay()
        {
            var viewport = new Viewport(0, 0, 800, 600);
            var perspective = Matrix4x4.PerspectiveFovLH(
                MathF.PI / 4,
                viewport.Width / viewport.Height,
                0.1f, 100f);

            var view = Matrix4x4.LookAtLH(
                new Vector3(0, 0, -5),
                Vector3.Zero,
                Vector3.UnitY);

            var wvp = perspective * view;

            var rayCenter = Ray.GetPickRay(400, 300, viewport, wvp);
            var rayTopLeft = Ray.GetPickRay(0, 0, viewport, wvp);

            Assert.IsFalse(Vector3.NearEqual(rayCenter.Position, rayTopLeft.Position));
        }

        #endregion

        #region Equals

        [TestMethod]
        public void Equals_SameRay_ReturnsTrue()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            Assert.IsTrue(ray1.Equals(ray2));
        }

        [TestMethod]
        public void Equals_DifferentPosition_ReturnsFalse()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(4f, 5f, 6f), new Vector3(0f, 1f, 0f));

            Assert.IsFalse(ray1.Equals(ray2));
        }

        [TestMethod]
        public void Equals_DifferentDirection_ReturnsFalse()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 0f, 1f));

            Assert.IsFalse(ray1.Equals(ray2));
        }

        [TestMethod]
        public void Equals_RefOverload_SameRay_ReturnsTrue()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            Assert.IsTrue(ray1.Equals(ref ray2));
        }

        [TestMethod]
        public void Equals_ObjectOverload_SameRay_ReturnsTrue()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            object rayObj = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            Assert.IsTrue(ray1.Equals(rayObj));
        }

        [TestMethod]
        public void Equals_ObjectOverload_DifferentRay_ReturnsFalse()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            object rayObj = new Ray(new Vector3(4f, 5f, 6f), new Vector3(0f, 1f, 0f));

            Assert.IsFalse(ray1.Equals(rayObj));
        }

        [TestMethod]
        public void Equals_ObjectOverload_NonRay_ReturnsFalse()
        {
            var ray = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            Assert.IsFalse(ray.Equals("not a ray"));
            Assert.IsFalse(ray.Equals(42));
            Assert.IsFalse(ray.Equals(null));
        }

        [TestMethod]
        public void NearEqual_SameRay_ReturnsTrue()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            Assert.IsTrue(Ray.NearEqual(ray1, ray2, ZeroTolerance));
        }

        [TestMethod]
        public void NearEqual_NearlyEqualPosition_ReturnsTrue()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(1f + 0.00005f, 2f, 3f), new Vector3(0f, 1f, 0f));

            Assert.IsTrue(Ray.NearEqual(ray1, ray2, ZeroTolerance));
        }

        [TestMethod]
        public void NearEqual_DifferentPosition_ReturnsFalse()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(1f + 0.1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            Assert.IsFalse(Ray.NearEqual(ray1, ray2, ZeroTolerance));
        }

        [TestMethod]
        public void NearEqual_CustomEpsilon_ReturnsTrue()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(1.05f, 2f, 3f), new Vector3(0f, 1f, 0f));

            Assert.IsTrue(Ray.NearEqual(ray1, ray2, 0.1f));
        }

        #endregion

        #region GetHashCode

        [TestMethod]
        public void GetHashCode_EqualRays_ReturnSameHashCode()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            Assert.AreEqual(ray1.GetHashCode(), ray2.GetHashCode());
        }

        [TestMethod]
        public void GetHashCode_DifferentRays_DifferentHashCode()
        {
            var ray1 = new Ray(Vector3.Zero, Vector3.UnitX);
            var ray2 = new Ray(Vector3.Zero, Vector3.UnitY);

            Assert.AreNotEqual(ray1.GetHashCode(), ray2.GetHashCode());
        }

        #endregion

        #region Operators

        [TestMethod]
        public void EqualityOperator_EqualRays_ReturnsTrue()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            Assert.IsTrue(ray1 == ray2);
        }

        [TestMethod]
        public void EqualityOperator_DifferentRays_ReturnsFalse()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(4f, 5f, 6f), new Vector3(0f, 1f, 0f));

            Assert.IsFalse(ray1 == ray2);
        }

        [TestMethod]
        public void InequalityOperator_EqualRays_ReturnsFalse()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            Assert.IsFalse(ray1 != ray2);
        }

        [TestMethod]
        public void InequalityOperator_DifferentRays_ReturnsTrue()
        {
            var ray1 = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));
            var ray2 = new Ray(new Vector3(4f, 5f, 6f), new Vector3(0f, 1f, 0f));

            Assert.IsTrue(ray1 != ray2);
        }

        #endregion

        #region ToString

        [TestMethod]
        public void ToString_Default_ReturnsFormattedString()
        {
            var ray = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            var result = ray.ToString();

            Assert.IsNotNull(result);
            Assert.Contains("Position:", result);
            Assert.Contains("Direction:", result);
        }

        [TestMethod]
        public void ToString_WithNullFormatProvider_ReturnsFormattedString()
        {
            var ray = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            var result = ray.ToString((IFormatProvider)null);

            Assert.IsNotNull(result);
            Assert.Contains("Position:", result);
            Assert.Contains("Direction:", result);
        }

        [TestMethod]
        public void ToString_WithCustomFormat_ReturnsFormattedString()
        {
            var ray = new Ray(new Vector3(1.25f, 2.35f, 3.45f), new Vector3(0f, 1f, 0f));

            var result = ray.ToString("F1");

            Assert.IsNotNull(result);
            Assert.Contains("Position:", result);
            Assert.Contains("Direction:", result);
        }

        [TestMethod]
        public void ToString_WithCustomFormatAndProvider_ReturnsFormattedString()
        {
            var ray = new Ray(new Vector3(1.25f, 2.35f, 3.45f), new Vector3(0f, 1f, 0f));

            var result = ray.ToString("F1", CultureInfo.InvariantCulture);

            Assert.IsNotNull(result);
            Assert.Contains("Position:", result);
            Assert.Contains("Direction:", result);
        }

        [TestMethod]
        public void ToString_WithNullFormatAndProvider_DelegatesToProvider()
        {
            var ray = new Ray(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f));

            var result = ray.ToString(null, CultureInfo.InvariantCulture);

            Assert.IsNotNull(result);
            Assert.Contains("Position:", result);
            Assert.Contains("Direction:", result);
        }

        [TestMethod]
        public void Intersects_BoundingSphere_WithDistanceAndPoint_IntersectionFound()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitZ);
            var sphere = new BoundingSphere(new Vector3(0f, 0f, 5f), 1f);

            bool result = ray.Intersects(ref sphere, out float distance, out Vector3 point);

            Assert.IsTrue(result);
            Assert.AreEqual(4f, distance, ZeroTolerance);
            Assert.AreEqual(Vector3.UnitZ * 4f, point);
        }

        [TestMethod]
        public void Intersects_BoundingSphere_WithDistanceAndPoint_NoIntersection_ReturnsDefaults()
        {
            var ray = new Ray(Vector3.Zero, Vector3.UnitX);
            var sphere = new BoundingSphere(new Vector3(0f, 10f, 0f), 1f);

            bool result = ray.Intersects(ref sphere, out float distance, out Vector3 point);

            Assert.IsFalse(result);
            Assert.AreEqual(float.MaxValue, distance);
            Assert.AreEqual(Vector3.Zero, point);
        }

        [TestMethod]
        public void Intersects_BoundingSphere_WithDistanceAndPoint_RayStartsInside()
        {
            var ray = new Ray(new Vector3(0f, 0f, 0f), Vector3.UnitZ);
            var sphere = new BoundingSphere(new Vector3(0f, 0f, 0f), 2f);

            bool result = ray.Intersects(ref sphere, out float distance, out Vector3 point);

            Assert.IsTrue(result);
            Assert.AreEqual(0f, distance);
            Assert.AreEqual(Vector3.Zero, point);
        }

        [TestMethod]
        public void Intersects_BoundingSphere_WithDistanceAndPoint_TangentIntersection()
        {
            var ray = new Ray(new Vector3(0f, 0f, -5f), Vector3.UnitZ);
            var sphere = new BoundingSphere(new Vector3(0f, 2f, 0f), 1f);

            bool result = ray.Intersects(ref sphere, out float distance, out Vector3 point);

            Assert.IsFalse(result);
            Assert.AreEqual(float.MaxValue, distance);
            Assert.AreEqual(Vector3.Zero, point);
        }

        [TestMethod]
        public void Intersects_BoundingSphere_WithDistanceAndPoint_ObliqueAngle()
        {
            var ray = new Ray(new Vector3(-3f, 0f, -5f), Vector3.Normalize(new Vector3(3f, 0f, 5f)));
            var sphere = new BoundingSphere(Vector3.Zero, 2f);

            bool result = ray.Intersects(ref sphere, out float distance, out Vector3 point);

            Assert.IsTrue(result);
            Assert.IsGreaterThan(0f, distance);
            Assert.IsLessThanOrEqualTo(distance, point.Length());
        }

        #endregion
    }
}
