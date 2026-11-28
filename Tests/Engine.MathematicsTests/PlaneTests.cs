using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.MathematicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class PlaneTests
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
        public void Fields_NormalAndD_Accessible()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);

            Assert.AreEqual(1f, plane.Normal.X);
            Assert.AreEqual(2f, plane.Normal.Y);
            Assert.AreEqual(3f, plane.Normal.Z);
            Assert.AreEqual(4f, plane.D);

            plane.Normal = new Vector3(5f, 6f, 7f);
            plane.D = 8f;

            Assert.AreEqual(5f, plane.Normal.X);
            Assert.AreEqual(6f, plane.Normal.Y);
            Assert.AreEqual(7f, plane.Normal.Z);
            Assert.AreEqual(8f, plane.D);
        }

        #endregion

        #region Indexer

        [TestMethod]
        public void Indexer_Get_ReturnsCorrectComponents()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);

            Assert.AreEqual(1f, plane[0]);
            Assert.AreEqual(2f, plane[1]);
            Assert.AreEqual(3f, plane[2]);
            Assert.AreEqual(4f, plane[3]);
        }

        [TestMethod]
        public void Indexer_Set_ModifiesCorrectComponents()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);

            plane[0] = 10f;
            Assert.AreEqual(10f, plane.Normal.X);

            plane[1] = 20f;
            Assert.AreEqual(20f, plane.Normal.Y);

            plane[2] = 30f;
            Assert.AreEqual(30f, plane.Normal.Z);

            plane[3] = 40f;
            Assert.AreEqual(40f, plane.D);
        }

        [TestMethod]
        public void Indexer_InvalidIndex_ThrowsArgumentOutOfRangeException()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => plane[-1]);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => plane[4]);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => plane[100]);

            var mutablePlane = new Plane(1f, 2f, 3f, 4f);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => mutablePlane[-1] = 1f);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => mutablePlane[4] = 1f);
        }

        #endregion

        #region Constructors

        [TestMethod]
        public void Constructor_ScalarValue_SetsAllComponents()
        {
            var plane = new Plane(5f);

            Assert.AreEqual(5f, plane.Normal.X);
            Assert.AreEqual(5f, plane.Normal.Y);
            Assert.AreEqual(5f, plane.Normal.Z);
            Assert.AreEqual(5f, plane.D);
        }

        [TestMethod]
        public void Constructor_ComponentValues_SetsAllComponents()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);

            Assert.AreEqual(1f, plane.Normal.X);
            Assert.AreEqual(2f, plane.Normal.Y);
            Assert.AreEqual(3f, plane.Normal.Z);
            Assert.AreEqual(4f, plane.D);
        }

        [TestMethod]
        public void Constructor_PointAndNormal_CalculatesD()
        {
            var point = new Vector3(1f, 0f, 0f);
            var normal = new Vector3(1f, 0f, 0f);
            var plane = new Plane(point, normal);

            Assert.AreEqual(1f, plane.Normal.X);
            Assert.AreEqual(0f, plane.Normal.Y);
            Assert.AreEqual(0f, plane.Normal.Z);
            Assert.AreEqual(-1f, plane.D);
        }

        [TestMethod]
        public void Constructor_NormalAndDistance_SetsValues()
        {
            var normal = new Vector3(0f, 1f, 0f);
            var plane = new Plane(normal, 5f);

            Assert.AreEqual(0f, plane.Normal.X);
            Assert.AreEqual(1f, plane.Normal.Y);
            Assert.AreEqual(0f, plane.Normal.Z);
            Assert.AreEqual(-5f, plane.D);
        }

        [TestMethod]
        public void Constructor_ThreePoints_CalculatesPlaneFromTriangle()
        {
            var p1 = new Vector3(1f, 0f, 0f);
            var p2 = new Vector3(0f, 1f, 0f);
            var p3 = new Vector3(0f, 0f, 0f);
            var plane = new Plane(p1, p2, p3);

            // The triangle lies in the XY plane, so normal should be (0,0,1) or (0,0,-1)
            Assert.IsGreaterThan(0.9f, Math.Abs(plane.Normal.Z));
            // D should be 0 since the origin lies on the plane
            Assert.IsLessThan(0.0001f, Math.Abs(plane.D));
        }

        [TestMethod]
        public void Constructor_Array_SetsAllComponents()
        {
            var plane = new Plane([1f, 2f, 3f, 4f]);

            Assert.AreEqual(1f, plane.Normal.X);
            Assert.AreEqual(2f, plane.Normal.Y);
            Assert.AreEqual(3f, plane.Normal.Z);
            Assert.AreEqual(4f, plane.D);
        }

        [TestMethod]
        public void Constructor_Array_Null_ThrowsArgumentNullException()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new Plane(null));
        }

        [TestMethod]
        public void Constructor_Array_WrongLength_ThrowsArgumentOutOfRangeException()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Plane([1f, 2f, 3f]));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Plane([1f, 2f, 3f, 4f, 5f]));
        }

        #endregion

        #region Normalize

        [TestMethod]
        public void Normalize_Instance_NormalizesPlane()
        {
            var plane = new Plane(3f, 4f, 0f, 10f);
            plane.Normalize();

            float expectedMagnitude = 1f / 5f;
            Assert.AreEqual(3f * expectedMagnitude, plane.Normal.X, 0.0001f);
            Assert.AreEqual(4f * expectedMagnitude, plane.Normal.Y, 0.0001f);
            Assert.AreEqual(0f, plane.Normal.Z, 0.0001f);
            Assert.AreEqual(10f * expectedMagnitude, plane.D, 0.0001f);
        }

        [TestMethod]
        public void Normalize_Static_NormalizesPlane()
        {
            var plane = new Plane(3f, 4f, 0f, 10f);
            Plane.Normalize(ref plane, out Plane result);

            float expectedMagnitude = 1f / 5f;
            Assert.AreEqual(3f * expectedMagnitude, result.Normal.X, 0.0001f);
            Assert.AreEqual(4f * expectedMagnitude, result.Normal.Y, 0.0001f);
            Assert.AreEqual(0f, result.Normal.Z, 0.0001f);
            Assert.AreEqual(10f * expectedMagnitude, result.D, 0.0001f);
        }

        [TestMethod]
        public void Normalize_Static_ReturnValue_NormalizesPlane()
        {
            var plane = new Plane(3f, 4f, 0f, 10f);
            Plane result = Plane.Normalize(plane);

            float expectedMagnitude = 1f / 5f;
            Assert.AreEqual(3f * expectedMagnitude, result.Normal.X, 0.0001f);
            Assert.AreEqual(4f * expectedMagnitude, result.Normal.Y, 0.0001f);
            Assert.AreEqual(0f, result.Normal.Z, 0.0001f);
            Assert.AreEqual(10f * expectedMagnitude, result.D, 0.0001f);
        }

        #endregion

        #region ToArray

        [TestMethod]
        public void ToArray_ReturnsCorrectArray()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);
            var array = plane.ToArray();

            Assert.HasCount(4, array);
            Assert.AreEqual(1f, array[0]);
            Assert.AreEqual(2f, array[1]);
            Assert.AreEqual(3f, array[2]);
            Assert.AreEqual(4f, array[3]);
        }

        #endregion

        #region Intersects (point)

        [TestMethod]
        public void Intersects_Point_ReturnsPlaneIntersectionType()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane at origin
            var point1 = new Vector3(0f, 0f, 5f);
            var point2 = new Vector3(0f, 0f, -5f);
            var point3 = new Vector3(0f, 0f, 0f);

            Assert.AreEqual(PlaneIntersectionType.Front, plane.Intersects(ref point1));
            Assert.AreEqual(PlaneIntersectionType.Back, plane.Intersects(ref point2));
            Assert.AreEqual(PlaneIntersectionType.Intersecting, plane.Intersects(ref point3));
        }

        #endregion

        #region Intersects (Ray)

        [TestMethod]
        public void Intersects_Ray_ReturnsTrueWhenRayHitsPlane()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane at origin
            var ray = new Ray(new Vector3(0f, 0f, 5f), new Vector3(0f, 0f, -1f));

            Assert.IsTrue(plane.Intersects(ref ray));
        }

        [TestMethod]
        public void Intersects_Ray_ReturnsFalseWhenRayParallelToPlane()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane at origin
            var ray = new Ray(new Vector3(0f, 0f, 5f), new Vector3(1f, 0f, 0f));

            Assert.IsFalse(plane.Intersects(ref ray));
        }

        [TestMethod]
        public void Intersects_Ray_OutDistance_ReturnsCorrectDistance()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane at origin
            var ray = new Ray(new Vector3(0f, 0f, 5f), new Vector3(0f, 0f, -1f));

            Assert.IsTrue(plane.Intersects(ref ray, out float distance));
            Assert.AreEqual(5f, distance, 0.0001f);
        }

        [TestMethod]
        public void Intersects_Ray_OutPoint_ReturnsCorrectIntersectionPoint()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane at origin
            var ray = new Ray(new Vector3(0f, 0f, 5f), new Vector3(0f, 0f, -1f));

            Assert.IsTrue(plane.Intersects(ref ray, out Vector3 point));
            Assert.AreEqual(Vector3.Zero, point);
        }

        #endregion

        #region Intersects (Plane)

        [TestMethod]
        public void Intersects_Plane_ReturnsTrueWhenPlanesIntersect()
        {
            var plane1 = new Plane(0f, 0f, 1f, 0f); // XY plane
            var plane2 = new Plane(1f, 0f, 0f, 0f); // YZ plane

            Assert.IsTrue(plane1.Intersects(ref plane2));
        }

        [TestMethod]
        public void Intersects_Plane_ReturnsFalseWhenPlanesParallel()
        {
            var plane1 = new Plane(0f, 0f, 1f, 0f); // XY plane
            var plane2 = new Plane(0f, 0f, 1f, 5f); // Parallel XY plane

            Assert.IsFalse(plane1.Intersects(ref plane2));
        }

        [TestMethod]
        public void Intersects_Plane_OutRay_ReturnsIntersectionLine()
        {
            var plane1 = new Plane(0f, 0f, 1f, 0f); // XY plane
            var plane2 = new Plane(1f, 0f, 0f, 0f); // YZ plane

            Assert.IsTrue(plane1.Intersects(ref plane2, out Ray line));
            // The intersection line should be along the Y axis
            Assert.IsGreaterThan(0.9f, Math.Abs(line.Direction.Y));
        }

        #endregion

        #region Intersects (Triangle)

        [TestMethod]
        public void Intersects_Triangle_ReturnsCorrectIntersectionType()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane at origin
            var v1 = new Vector3(-1f, -1f, 0f);
            var v2 = new Vector3(1f, -1f, 0f);
            var v3 = new Vector3(0f, 1f, 0f);

            Assert.AreEqual(PlaneIntersectionType.Intersecting, plane.Intersects(ref v1, ref v2, ref v3));
        }

        #endregion

        #region Intersects (BoundingBox)

        [TestMethod]
        public void Intersects_BoundingBox_ReturnsCorrectIntersectionType()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane at origin
            var box = new BoundingBox(new Vector3(-1f, -1f, -1f), new Vector3(1f, 1f, 1f));

            Assert.AreEqual(PlaneIntersectionType.Intersecting, plane.Intersects(ref box));
        }

        #endregion

        #region Intersects (BoundingSphere)

        [TestMethod]
        public void Intersects_BoundingSphere_ReturnsCorrectIntersectionType()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane at origin
            var sphere = new BoundingSphere(new Vector3(0f, 0f, 0f), 1f);

            Assert.AreEqual(PlaneIntersectionType.Intersecting, plane.Intersects(ref sphere));
        }

        #endregion

        #region Reflection

        [TestMethod]
        public void Reflection_Instance_ReturnsCorrectMatrix()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane
            var matrix = plane.Reflection();

            // Reflecting about XY plane should flip Z
            Assert.AreEqual(1f, matrix.M11, 0.0001f);
            Assert.AreEqual(1f, matrix.M22, 0.0001f);
            Assert.AreEqual(-1f, matrix.M33, 0.0001f);
            Assert.AreEqual(1f, matrix.M44, 0.0001f);
        }

        [TestMethod]
        public void Reflection_Out_ReturnsCorrectMatrix()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane
            plane.Reflection(out Matrix4x4 matrix);

            Assert.AreEqual(1f, matrix.M11, 0.0001f);
            Assert.AreEqual(1f, matrix.M22, 0.0001f);
            Assert.AreEqual(-1f, matrix.M33, 0.0001f);
            Assert.AreEqual(1f, matrix.M44, 0.0001f);
        }

        #endregion

        #region Shadow

        [TestMethod]
        public void Shadow_Instance_ReturnsCorrectMatrix()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane
            var light = new Vector4(0f, 0f, -1f, 0f); // Directional light from above

            var matrix = plane.Shadow(light);

            // Shadow matrix should project onto the plane
            Assert.AreEqual(-1f, matrix.M11, 0.0001f);
            Assert.AreEqual(-1f, matrix.M22, 0.0001f);
            Assert.AreEqual(0f, matrix.M33, 0.0001f);
            Assert.AreEqual(-1f, matrix.M44, 0.0001f);
        }

        [TestMethod]
        public void Shadow_Out_ReturnsCorrectMatrix()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane
            var light = new Vector4(0f, 0f, -1f, 0f); // Directional light from above

            plane.Shadow(ref light, out Matrix4x4 matrix);

            Assert.AreEqual(-1f, matrix.M11, ZeroTolerance);
            Assert.AreEqual(-1f, matrix.M22, ZeroTolerance);
            Assert.AreEqual(0f, matrix.M33, ZeroTolerance);
            Assert.AreEqual(-1f, matrix.M44, ZeroTolerance);
        }

        #endregion

        #region Reflection3x3

        [TestMethod]
        public void Reflection3x3_Instance_ReturnsCorrectMatrix()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane
            var matrix = plane.Reflection3x3();

            Assert.AreEqual(1f, matrix.M11, ZeroTolerance);
            Assert.AreEqual(1f, matrix.M22, ZeroTolerance);
            Assert.AreEqual(-1f, matrix.M33, ZeroTolerance);
        }

        [TestMethod]
        public void Reflection3x3_Out_ReturnsCorrectMatrix()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane
            plane.Reflection3x3(out Matrix3x3 matrix);

            Assert.AreEqual(1f, matrix.M11, ZeroTolerance);
            Assert.AreEqual(1f, matrix.M22, ZeroTolerance);
            Assert.AreEqual(-1f, matrix.M33, ZeroTolerance);
        }

        #endregion

        #region Shadow3x3 (static)

        [TestMethod]
        public void Shadow3x3_Static_ReturnsCorrectMatrix()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane
            var light = new Vector4(0f, 0f, -1f, 0f); // Directional light from above

            var matrix = Plane.Shadow3x3(light, plane);

            Assert.AreEqual(-1f, matrix.M11, ZeroTolerance);
            Assert.AreEqual(-1f, matrix.M22, ZeroTolerance);
            Assert.AreEqual(0f, matrix.M33, ZeroTolerance);
        }

        [TestMethod]
        public void Shadow3x3_Out_ReturnsCorrectMatrix()
        {
            var plane = new Plane(0f, 0f, 1f, 0f); // XY plane
            var light = new Vector4(0f, 0f, -1f, 0f); // Directional light from above

            Plane.Shadow3x3(ref light, ref plane, out Matrix3x3 matrix);

            Assert.AreEqual(-1f, matrix.M11, ZeroTolerance);
            Assert.AreEqual(-1f, matrix.M22, ZeroTolerance);
            Assert.AreEqual(0f, matrix.M33, ZeroTolerance);
        }

        #endregion

        #region Multiply

        [TestMethod]
        public void Multiply_Static_ReturnValue_ScalesPlane()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);
            var result = Plane.Multiply(plane, 2f);

            Assert.AreEqual(2f, result.Normal.X);
            Assert.AreEqual(4f, result.Normal.Y);
            Assert.AreEqual(6f, result.Normal.Z);
            Assert.AreEqual(8f, result.D);
        }

        [TestMethod]
        public void Multiply_Static_Out_ScalesPlane()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);
            Plane.Multiply(ref plane, 3f, out Plane result);

            Assert.AreEqual(3f, result.Normal.X);
            Assert.AreEqual(6f, result.Normal.Y);
            Assert.AreEqual(9f, result.Normal.Z);
            Assert.AreEqual(12f, result.D);
        }

        #endregion

        #region Dot

        [TestMethod]
        public void Dot_Static_ReturnValue_CalculatesCorrectDotProduct()
        {
            var plane = new Plane(1f, 0f, 0f, 0f);
            var vector = new Vector4(2f, 3f, 4f, 5f);

            float result = Plane.Dot(plane, vector);

            Assert.AreEqual(2f, result);
        }

        [TestMethod]
        public void Dot_Static_Out_CalculatesCorrectDotProduct()
        {
            var plane = new Plane(1f, 0f, 0f, 0f);
            var vector = new Vector4(2f, 3f, 4f, 5f);

            Plane.Dot(ref plane, ref vector, out float result);

            Assert.AreEqual(2f, result);
        }

        #endregion

        #region DotCoordinate

        [TestMethod]
        public void DotCoordinate_Static_ReturnValue_CalculatesCorrectDotProduct()
        {
            var plane = new Plane(1f, 0f, 0f, 5f);
            var vector = new Vector3(3f, 0f, 0f);

            float result = Plane.DotCoordinate(plane, vector);

            Assert.AreEqual(8f, result); // 1*3 + 0*0 + 0*0 + 5 = 8
        }

        [TestMethod]
        public void DotCoordinate_Static_Out_CalculatesCorrectDotProduct()
        {
            var plane = new Plane(1f, 0f, 0f, 5f);
            var vector = new Vector3(3f, 0f, 0f);

            Plane.DotCoordinate(ref plane, ref vector, out float result);

            Assert.AreEqual(8f, result);
        }

        #endregion

        #region DotNormal

        [TestMethod]
        public void DotNormal_Static_ReturnValue_CalculatesCorrectDotProduct()
        {
            var plane = new Plane(1f, 0f, 0f, 0f);
            var vector = new Vector3(3f, 4f, 0f);

            float result = Plane.DotNormal(plane, vector);

            Assert.AreEqual(3f, result);
        }

        [TestMethod]
        public void DotNormal_Static_Out_CalculatesCorrectDotProduct()
        {
            var plane = new Plane(1f, 0f, 0f, 0f);
            var vector = new Vector3(3f, 4f, 0f);

            Plane.DotNormal(ref plane, ref vector, out float result);

            Assert.AreEqual(3f, result);
        }

        #endregion

        #region Transform (Quaternion)

        [TestMethod]
        public void Transform_Quaternion_ReturnValue_RotatesPlane()
        {
            var plane = new Plane(1f, 0f, 0f, 0f); // XZ plane
            var rotation = Quaternion.Identity;

            var result = Plane.Transform(plane, rotation);

            Assert.AreEqual(1f, result.Normal.X, 0.0001f);
            Assert.AreEqual(0f, result.Normal.Y, 0.0001f);
            Assert.AreEqual(0f, result.Normal.Z, 0.0001f);
            Assert.AreEqual(0f, result.D, 0.0001f);
        }

        [TestMethod]
        public void Transform_Quaternion_Out_RotatesPlane()
        {
            var plane = new Plane(1f, 0f, 0f, 0f); // XZ plane
            var rotation = Quaternion.Identity;

            Plane.Transform(ref plane, ref rotation, out Plane result);

            Assert.AreEqual(1f, result.Normal.X, 0.0001f);
            Assert.AreEqual(0f, result.Normal.Y, 0.0001f);
            Assert.AreEqual(0f, result.Normal.Z, 0.0001f);
        }

        [TestMethod]
        public void Transform_Quaternion_Array_TransformsAllPlanes()
        {
            var planes = new[]
            {
                new Plane(1f, 0f, 0f, 0f),
                new Plane(0f, 1f, 0f, 0f)
            };
            var rotation = Quaternion.Identity;

            Plane.Transform(planes, ref rotation);

            Assert.AreEqual(1f, planes[0].Normal.X, 0.0001f);
            Assert.AreEqual(0f, planes[1].Normal.X, 0.0001f);
            Assert.AreEqual(1f, planes[1].Normal.Y, 0.0001f);
        }

        [TestMethod]
        public void Transform_Quaternion_Array_Null_ThrowsArgumentNullException()
        {
            var q = Quaternion.Identity;
            Assert.ThrowsExactly<ArgumentNullException>(() => Plane.Transform(null, ref q));
        }

        #endregion

        #region Transform (Matrix4x4)

        [TestMethod]
        public void Transform_Matrix_ReturnValue_TransformsPlane()
        {
            var plane = new Plane(0f, 0f, 1f, 0f);
            var identity = Matrix4x4.Identity;

            var result = Plane.Transform(plane, identity);

            Assert.AreEqual(0f, result.Normal.X, 0.0001f);
            Assert.AreEqual(0f, result.Normal.Y, 0.0001f);
            Assert.AreEqual(1f, result.Normal.Z, 0.0001f);
            Assert.AreEqual(0f, result.D, 0.0001f);
        }

        [TestMethod]
        public void Transform_Matrix_Out_TransformsPlane()
        {
            var plane = new Plane(0f, 0f, 1f, 0f);
            var identity = Matrix4x4.Identity;

            Plane.Transform(ref plane, ref identity, out Plane result);

            Assert.AreEqual(0f, result.Normal.X, 0.0001f);
            Assert.AreEqual(0f, result.Normal.Y, 0.0001f);
            Assert.AreEqual(1f, result.Normal.Z, 0.0001f);
        }

        [TestMethod]
        public void Transform_Matrix_Array_TransformsAllPlanes()
        {
            var planes = new[]
            {
                new Plane(0f, 0f, 1f, 0f),
                new Plane(1f, 0f, 0f, 0f)
            };
            var identity = Matrix4x4.Identity;

            Plane.Transform(planes, ref identity);

            Assert.AreEqual(0f, planes[0].Normal.X, 0.0001f);
            Assert.AreEqual(1f, planes[0].Normal.Z, 0.0001f);
            Assert.AreEqual(1f, planes[1].Normal.X, 0.0001f);
            Assert.AreEqual(0f, planes[1].Normal.Z, 0.0001f);
        }

        [TestMethod]
        public void Transform_Matrix_Array_Null_ThrowsArgumentNullException()
        {
            var m = Matrix4x4.Identity;
            Assert.ThrowsExactly<ArgumentNullException>(() => Plane.Transform(null, ref m));
        }

        #endregion

        #region Operators

        [TestMethod]
        public void Operator_Multiply_ScalePlane_ScalesAllComponents()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);
            var result = plane * 2f;

            Assert.AreEqual(2f, result.Normal.X);
            Assert.AreEqual(4f, result.Normal.Y);
            Assert.AreEqual(6f, result.Normal.Z);
            Assert.AreEqual(8f, result.D);
        }

        [TestMethod]
        public void Operator_Multiply_PlaneScale_ScalesAllComponents()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);
            var result = 2f * plane;

            Assert.AreEqual(2f, result.Normal.X);
            Assert.AreEqual(4f, result.Normal.Y);
            Assert.AreEqual(6f, result.Normal.Z);
            Assert.AreEqual(8f, result.D);
        }

        [TestMethod]
        public void Operator_Equality_ReturnsTrueForEqualPlanes()
        {
            var plane1 = new Plane(1f, 2f, 3f, 4f);
            var plane2 = new Plane(1f, 2f, 3f, 4f);

            Assert.IsTrue(plane1 == plane2);
        }

        [TestMethod]
        public void Operator_Equality_ReturnsFalseForDifferentPlanes()
        {
            var plane1 = new Plane(1f, 2f, 3f, 4f);
            var plane2 = new Plane(1f, 2f, 3f, 5f);

            Assert.IsTrue(plane1 != plane2);
        }

        [TestMethod]
        public void Operator_Inequality_ReturnsFalseForEqualPlanes()
        {
            var plane1 = new Plane(1f, 2f, 3f, 4f);
            var plane2 = new Plane(1f, 2f, 3f, 4f);

            Assert.IsFalse(plane1 != plane2);
        }

        #endregion

        #region Equals

        [TestMethod]
        public void Equals_Object_ReturnsTrueForEqualPlanes()
        {
            var plane1 = new Plane(1f, 2f, 3f, 4f);
            object plane2 = new Plane(1f, 2f, 3f, 4f);

            Assert.IsTrue(plane1.Equals(plane2));
        }

        [TestMethod]
        public void Equals_Object_ReturnsFalseForNonPlane()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);

            Assert.IsFalse(plane.Equals("not a plane"));
            Assert.IsFalse(plane.Equals(42));
            Assert.IsFalse(plane.Equals(null));
        }

        [TestMethod]
        public void Equals_Structure_ReturnsTrueForEqualPlanes()
        {
            var plane1 = new Plane(1f, 2f, 3f, 4f);
            var plane2 = new Plane(1f, 2f, 3f, 4f);

            Assert.IsTrue(plane1.Equals(plane2));
        }

        [TestMethod]
        public void Equals_Ref_ReturnsTrueForEqualPlanes()
        {
            var plane1 = new Plane(1f, 2f, 3f, 4f);
            var plane2 = new Plane(1f, 2f, 3f, 4f);

            Assert.IsTrue(plane1.Equals(ref plane2));
        }

        #endregion

        #region NearEqual

        [TestMethod]
        public void NearEqual_ReturnsTrueForNearlyEqualPlanes()
        {
            var plane1 = new Plane(1f, 2f, 3f, 4f);
            var plane2 = new Plane(1f + 0.00001f, 2f - 0.00001f, 3f + 0.00001f, 4f - 0.00001f);

            Assert.IsTrue(Plane.NearEqual(plane1, plane2, ZeroTolerance));
        }

        [TestMethod]
        public void NearEqual_ReturnsFalseForDifferentPlanes()
        {
            var plane1 = new Plane(1f, 2f, 3f, 4f);
            var plane2 = new Plane(1f, 2f, 3f, 10f);

            Assert.IsFalse(Plane.NearEqual(plane1, plane2));
        }

        [TestMethod]
        public void NearEqual_WithCustomEpsilon_ReturnsCorrectResult()
        {
            var plane1 = new Plane(1f, 2f, 3f, 4f);
            var plane2 = new Plane(1.1f, 2f, 3f, 4f);

            Assert.IsFalse(Plane.NearEqual(plane1, plane2, 0.001f));
            Assert.IsTrue(Plane.NearEqual(plane1, plane2, 0.2f));
        }

        #endregion

        #region GetHashCode

        [TestMethod]
        public void GetHashCode_ReturnsConsistentHash()
        {
            var plane1 = new Plane(1f, 2f, 3f, 4f);
            var plane2 = new Plane(1f, 2f, 3f, 4f);

            Assert.AreEqual(plane1.GetHashCode(), plane2.GetHashCode());
        }

        [TestMethod]
        public void GetHashCode_ReturnsDifferentHashForDifferentPlanes()
        {
            var plane1 = new Plane(1f, 2f, 3f, 4f);
            var plane2 = new Plane(5f, 6f, 7f, 8f);

            Assert.AreNotEqual(plane1.GetHashCode(), plane2.GetHashCode());
        }

        #endregion

        #region ToString

        [TestMethod]
        public void ToString_Default_ReturnsFormattedString()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);
            var result = plane.ToString();

            Assert.StartsWith("A:", result);
            Assert.Contains("B:", result);
            Assert.Contains("C:", result);
            Assert.Contains("D:", result);
        }

        [TestMethod]
        public void ToString_WithFormat_ReturnsFormattedString()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);
            var result = plane.ToString("F2");

            Assert.Contains($"{1f:F2}", result);
            Assert.Contains($"{2f:F2}", result);
            Assert.Contains($"{3f:F2}", result);
            Assert.Contains($"{4f:F2}", result);
        }

        [TestMethod]
        public void ToString_WithFormatProvider_ReturnsFormattedString()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);
            var result = plane.ToString(System.Globalization.CultureInfo.InvariantCulture);

            Assert.StartsWith("A:", result);
        }

        [TestMethod]
        public void ToString_WithFormatAndFormatProvider_ReturnsFormattedString()
        {
            var plane = new Plane(1f, 2f, 3f, 4f);
            var result = plane.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);

            Assert.Contains("1.00", result);
            Assert.Contains("2.00", result);
        }

        #endregion
    }
}
