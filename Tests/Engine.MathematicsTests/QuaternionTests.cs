using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Engine.MathematicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class QuaternionTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        const float ZeroTolerance = MathUtils.ZeroTolerance;

        #region Static Fields

        [TestMethod]
        public void StaticFields_SizeInBytes_Zero_One_Identity_WorkAsExpected()
        {
            Assert.AreEqual(Marshal.SizeOf<Quaternion>(), Quaternion.SizeInBytes);
            Assert.AreEqual(new Quaternion(0f, 0f, 0f, 0f), Quaternion.Zero);
            Assert.AreEqual(new Quaternion(1f, 1f, 1f, 1f), Quaternion.One);
            Assert.AreEqual(new Quaternion(0f, 0f, 0f, 1f), Quaternion.Identity);
        }

        #endregion

        #region Constructors

        [TestMethod]
        public void Constructor_Scalar_SetsAllComponents()
        {
            var q = new Quaternion(2f);
            Assert.AreEqual(2f, q.X);
            Assert.AreEqual(2f, q.Y);
            Assert.AreEqual(2f, q.Z);
            Assert.AreEqual(2f, q.W);
        }

        [TestMethod]
        public void Constructor_Vector4_SetsComponents()
        {
            var v = new Vector4(1f, 2f, 3f, 4f);
            var q = new Quaternion(v);
            Assert.AreEqual(1f, q.X);
            Assert.AreEqual(2f, q.Y);
            Assert.AreEqual(3f, q.Z);
            Assert.AreEqual(4f, q.W);
        }

        [TestMethod]
        public void Constructor_Vector3AndW_SetsComponents()
        {
            var v = new Vector3(1f, 2f, 3f);
            var q = new Quaternion(v, 4f);
            Assert.AreEqual(1f, q.X);
            Assert.AreEqual(2f, q.Y);
            Assert.AreEqual(3f, q.Z);
            Assert.AreEqual(4f, q.W);
        }

        [TestMethod]
        public void Constructor_Vector2AndTwoFloats_SetsComponents()
        {
            var v = new Vector2(1f, 2f);
            var q = new Quaternion(v, 3f, 4f);
            Assert.AreEqual(1f, q.X);
            Assert.AreEqual(2f, q.Y);
            Assert.AreEqual(3f, q.Z);
            Assert.AreEqual(4f, q.W);
        }

        [TestMethod]
        public void Constructor_FourFloats_SetsComponents()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            Assert.AreEqual(1f, q.X);
            Assert.AreEqual(2f, q.Y);
            Assert.AreEqual(3f, q.Z);
            Assert.AreEqual(4f, q.W);
        }

        [TestMethod]
        public void Constructor_Array_SetsComponents()
        {
            var q = new Quaternion([1f, 2f, 3f, 4f]);
            Assert.AreEqual(1f, q.X);
            Assert.AreEqual(2f, q.Y);
            Assert.AreEqual(3f, q.Z);
            Assert.AreEqual(4f, q.W);
        }

        [TestMethod]
        public void Constructor_NullArray_ThrowsArgumentNullException()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new Quaternion(null));
        }

        [TestMethod]
        public void Constructor_ArrayWrongLength_ThrowsArgumentOutOfRangeException()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Quaternion([1f, 2f, 3f]));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Quaternion([1f, 2f, 3f, 4f, 5f]));
        }

        #endregion

        #region Properties

        [TestMethod]
        public void Properties_XYZW_AccessAndModify()
        {
            var q = new Quaternion(0f, 0f, 0f, 0f);
            Assert.AreEqual(0f, q.X);
            Assert.AreEqual(0f, q.Y);
            Assert.AreEqual(0f, q.Z);
            Assert.AreEqual(0f, q.W);

            q.X = 1f; 
            q.Y = 2f; 
            q.Z = 3f; 
            q.W = 4f;
            Assert.AreEqual(1f, q.X);
            Assert.AreEqual(2f, q.Y);
            Assert.AreEqual(3f, q.Z);
            Assert.AreEqual(4f, q.W);
        }

        [TestMethod]
        public void Property_IsIdentity_ReturnsCorrectValue()
        {
            Assert.IsTrue(Quaternion.Identity.IsIdentity);
            Assert.IsFalse(Quaternion.Zero.IsIdentity);
            Assert.IsFalse(new Quaternion(1f, 0f, 0f, 0f).IsIdentity);
        }

        [TestMethod]
        public void Property_IsNormalized_ReturnsCorrectValue()
        {
            Assert.IsTrue(Quaternion.Identity.IsNormalized);
            var normalized = new Quaternion(1f, 2f, 2f, 4f);
            normalized.Normalize();
            Assert.IsTrue(normalized.IsNormalized);
            Assert.IsFalse(new Quaternion(1f, 1f, 1f, 1f).IsNormalized);
        }

        [TestMethod]
        public void Property_Angle_ReturnsCorrectValue()
        {
            var q = Quaternion.Identity;
            Assert.AreEqual(0f, q.Angle, ZeroTolerance);

            var q90 = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI / 2);
            Assert.AreEqual(MathF.PI / 2, q90.Angle, ZeroTolerance);

            var q180 = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI);
            Assert.AreEqual(MathF.PI, q180.Angle, ZeroTolerance);
        }

        [TestMethod]
        public void Property_Axis_ReturnsCorrectValue()
        {
            var q = Quaternion.RotationAxis(Vector3.UnitY, MathF.PI / 4);
            var axis = q.Axis;
            Assert.AreEqual(0f, axis.X, ZeroTolerance);
            Assert.AreEqual(1f, axis.Y, ZeroTolerance);
            Assert.AreEqual(0f, axis.Z, ZeroTolerance);

            var identity = Quaternion.Identity;
            var identityAxis = identity.Axis;
            Assert.AreEqual(1f, identityAxis.X, ZeroTolerance);
            Assert.AreEqual(0f, identityAxis.Y, ZeroTolerance);
            Assert.AreEqual(0f, identityAxis.Z, ZeroTolerance);
        }

        [TestMethod]
        public void Indexer_GetAndSet_ValidIndices()
        {
            var q = new Quaternion(0f, 0f, 0f, 0f);
            q[0] = 1f; q[1] = 2f; q[2] = 3f; q[3] = 4f;
            Assert.AreEqual(1f, q[0]);
            Assert.AreEqual(2f, q[1]);
            Assert.AreEqual(3f, q[2]);
            Assert.AreEqual(4f, q[3]);
            Assert.AreEqual(1f, q.X);
            Assert.AreEqual(2f, q.Y);
            Assert.AreEqual(3f, q.Z);
            Assert.AreEqual(4f, q.W);
        }

        [TestMethod]
        public void Indexer_InvalidIndex_ThrowsArgumentOutOfRangeException()
        {
            var q = new Quaternion(0f, 0f, 0f, 0f);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => q[-1]);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => q[4]);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => q[-1] = 1f);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => q[4] = 1f);
        }

        #endregion

        #region Instance Methods - Conjugate, Invert, Normalize, Length, LengthSquared

        [TestMethod]
        public void InstanceMethod_Conjugate_NegatesXYZ()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            q.Conjugate();
            Assert.AreEqual(-1f, q.X);
            Assert.AreEqual(-2f, q.Y);
            Assert.AreEqual(-3f, q.Z);
            Assert.AreEqual(4f, q.W);
        }

        [TestMethod]
        public void InstanceMethod_Invert_ConjugateAndRenormalize()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            q.Normalize();
            var original = new Quaternion(q.X, q.Y, q.Z, q.W);
            q.Invert();
            var product = q * original;
            Assert.IsTrue(Quaternion.NearEqual(product, Quaternion.Identity));
        }

        [TestMethod]
        public void InstanceMethod_LengthAndLengthSquared_ReturnCorrectValues()
        {
            var q = new Quaternion(1f, 2f, 2f, 4f);
            Assert.AreEqual(25f, q.LengthSquared());
            Assert.AreEqual(5f, q.Length(), ZeroTolerance);

            var zero = Quaternion.Zero;
            Assert.AreEqual(0f, zero.LengthSquared());
            Assert.AreEqual(0f, zero.Length(), ZeroTolerance);
        }

        [TestMethod]
        public void InstanceMethod_Normalize_MakesUnitQuaternion()
        {
            var q = new Quaternion(3f, 0f, 0f, 0f);
            q.Normalize();
            Assert.IsTrue(q.IsNormalized);
            Assert.AreEqual(1f, q.X, ZeroTolerance);
            Assert.AreEqual(0f, q.Y, ZeroTolerance);
            Assert.AreEqual(0f, q.Z, ZeroTolerance);
            Assert.AreEqual(0f, q.W, ZeroTolerance);

            var zero = Quaternion.Zero;
            zero.Normalize();
            Assert.AreEqual(Quaternion.Zero, zero);
        }

        [TestMethod]
        public void InstanceMethod_ToArray_ReturnsComponents()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var arr = q.ToArray();
            Assert.HasCount(4, arr);
            Assert.AreEqual(1f, arr[0]);
            Assert.AreEqual(2f, arr[1]);
            Assert.AreEqual(3f, arr[2]);
            Assert.AreEqual(4f, arr[3]);
        }

        [TestMethod]
        public void InstanceMethod_ClampToAxis_X_ClearsYZ()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            q.ClampToAxis(Axis.X);
            Assert.AreEqual(0f, q.Y, ZeroTolerance);
            Assert.AreEqual(0f, q.Z, ZeroTolerance);
            Assert.IsTrue(q.IsNormalized);
        }

        [TestMethod]
        public void InstanceMethod_ClampToAxis_Y_ClearsXZ()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            q.ClampToAxis(Axis.Y);
            Assert.AreEqual(0f, q.X, ZeroTolerance);
            Assert.AreEqual(0f, q.Z, ZeroTolerance);
            Assert.IsTrue(q.IsNormalized);
        }

        [TestMethod]
        public void InstanceMethod_ClampToAxis_Z_ClearsXY()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            q.ClampToAxis(Axis.Z);
            Assert.AreEqual(0f, q.X, ZeroTolerance);
            Assert.AreEqual(0f, q.Y, ZeroTolerance);
            Assert.IsTrue(q.IsNormalized);
        }

        #endregion

        #region Static Methods - Add, Subtract, Multiply, Negate

        [TestMethod]
        public void StaticMethod_Add_ReturnsComponentWiseSum()
        {
            var left = new Quaternion(1f, 2f, 3f, 4f);
            var right = new Quaternion(5f, 6f, 7f, 8f);
            var result = Quaternion.Add(left, right);
            Assert.AreEqual(6f, result.X);
            Assert.AreEqual(8f, result.Y);
            Assert.AreEqual(10f, result.Z);
            Assert.AreEqual(12f, result.W);
        }

        [TestMethod]
        public void StaticMethod_Add_RefOut_ReturnsSameResult()
        {
            var left = new Quaternion(1f, 2f, 3f, 4f);
            var right = new Quaternion(5f, 6f, 7f, 8f);
            Quaternion.Add(ref left, ref right, out var result);
            Assert.AreEqual(Quaternion.Add(left, right), result);
        }

        [TestMethod]
        public void StaticMethod_Subtract_ReturnsComponentWiseDifference()
        {
            var left = new Quaternion(5f, 6f, 7f, 8f);
            var right = new Quaternion(1f, 2f, 3f, 4f);
            var result = Quaternion.Subtract(left, right);
            Assert.AreEqual(4f, result.X);
            Assert.AreEqual(4f, result.Y);
            Assert.AreEqual(4f, result.Z);
            Assert.AreEqual(4f, result.W);
        }

        [TestMethod]
        public void StaticMethod_Subtract_RefOut_ReturnsSameResult()
        {
            var left = new Quaternion(5f, 6f, 7f, 8f);
            var right = new Quaternion(1f, 2f, 3f, 4f);
            Quaternion.Subtract(ref left, ref right, out var result);
            Assert.AreEqual(Quaternion.Subtract(left, right), result);
        }

        [TestMethod]
        public void StaticMethod_MultiplyScalar_ScalesComponents()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var result = Quaternion.Multiply(q, 2f);
            Assert.AreEqual(2f, result.X);
            Assert.AreEqual(4f, result.Y);
            Assert.AreEqual(6f, result.Z);
            Assert.AreEqual(8f, result.W);
        }

        [TestMethod]
        public void StaticMethod_MultiplyScalar_RefOut_ReturnsSameResult()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            Quaternion.Multiply(ref q, 3f, out var result);
            Assert.AreEqual(Quaternion.Multiply(q, 3f), result);
        }

        [TestMethod]
        public void StaticMethod_MultiplyQuaternion_ComposesRotations()
        {
            var identity = Quaternion.Identity;
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var result = Quaternion.Multiply(identity, q);
            Assert.IsTrue(Quaternion.NearEqual(ref result, ref q, 0.001f));

            result = Quaternion.Multiply(q, identity);
            Assert.IsTrue(Quaternion.NearEqual(ref result, ref q, 0.001f));
        }

        [TestMethod]
        public void StaticMethod_MultiplyQuaternion_RefOut_ReturnsSameResult()
        {
            var left = new Quaternion(1f, 2f, 3f, 4f);
            var right = new Quaternion(5f, 6f, 7f, 8f);
            Quaternion.Multiply(ref left, ref right, out var result);
            Assert.AreEqual(Quaternion.Multiply(left, right), result);
        }

        [TestMethod]
        public void StaticMethod_Negate_ReversesAllComponents()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var result = Quaternion.Negate(q);
            Assert.AreEqual(-1f, result.X);
            Assert.AreEqual(-2f, result.Y);
            Assert.AreEqual(-3f, result.Z);
            Assert.AreEqual(-4f, result.W);
        }

        [TestMethod]
        public void StaticMethod_Negate_RefOut_ReturnsSameResult()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            Quaternion.Negate(ref q, out var result);
            Assert.AreEqual(Quaternion.Negate(q), result);
        }

        #endregion

        #region Static Methods - Conjugate, Invert, Dot, Normalize

        [TestMethod]
        public void StaticMethod_Conjugate_NegatesXYZ()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var result = Quaternion.Conjugate(q);
            Assert.AreEqual(-1f, result.X);
            Assert.AreEqual(-2f, result.Y);
            Assert.AreEqual(-3f, result.Z);
            Assert.AreEqual(4f, result.W);
        }

        [TestMethod]
        public void StaticMethod_Conjugate_RefOut_ReturnsSameResult()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            Quaternion.Conjugate(ref q, out var result);
            Assert.AreEqual(Quaternion.Conjugate(q), result);
        }

        [TestMethod]
        public void StaticMethod_Invert_ConjugateAndRenormalize()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            q.Normalize();
            var inverted = Quaternion.Invert(q);
            var product = inverted * q;
            Assert.IsTrue(Quaternion.NearEqual(product, Quaternion.Identity));
        }

        [TestMethod]
        public void StaticMethod_Invert_RefOut_ReturnsSameResult()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            Quaternion.Invert(ref q, out var result);
            Assert.AreEqual(Quaternion.Invert(q), result);
        }

        [TestMethod]
        public void StaticMethod_Dot_ReturnsCorrectValue()
        {
            var q1 = new Quaternion(1f, 2f, 3f, 4f);
            var q2 = new Quaternion(5f, 6f, 7f, 8f);
            var dot = Quaternion.Dot(q1, q2);
            Assert.AreEqual(1*5 + 2*6 + 3*7 + 4*8, dot, ZeroTolerance);
        }

        [TestMethod]
        public void StaticMethod_Dot_RefOut_ReturnsSameResult()
        {
            var q1 = new Quaternion(1f, 2f, 3f, 4f);
            var q2 = new Quaternion(5f, 6f, 7f, 8f);
            Quaternion.Dot(ref q1, ref q2, out var result);
            Assert.AreEqual(Quaternion.Dot(q1, q2), result, ZeroTolerance);
        }

        [TestMethod]
        public void StaticMethod_Normalize_ReturnsUnitQuaternion()
        {
            var q = new Quaternion(3f, 0f, 0f, 0f);
            var result = Quaternion.Normalize(q);
            Assert.IsTrue(result.IsNormalized);
            Assert.AreEqual(1f, result.X, ZeroTolerance);
        }

        [TestMethod]
        public void StaticMethod_Normalize_RefOut_ReturnsSameResult()
        {
            var q = new Quaternion(3f, 0f, 0f, 0f);
            Quaternion.Normalize(ref q, out var result);
            Assert.AreEqual(Quaternion.Normalize(q), result);
        }

        #endregion

        #region Static Methods - Lerp, Slerp, Squad, Barycentric, GetAngle

        [TestMethod]
        public void StaticMethod_Lerp_InterpolatesCorrectly()
        {
            var start = Quaternion.Identity;
            var end = new Quaternion(1f, 0f, 0f, 0f);
            end.Normalize();

            Assert.IsTrue(Quaternion.NearEqual(Quaternion.Lerp(start, end, 0f), start, 0.01f));
            Assert.IsTrue(Quaternion.NearEqual(Quaternion.Lerp(start, end, 1f), end, 0.01f));

            var mid = Quaternion.Lerp(start, end, 0.5f);
            Assert.IsTrue(mid.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_Lerp_RefOut_ReturnsSameResult()
        {
            var start = Quaternion.Identity;
            var end = new Quaternion(1f, 0f, 0f, 0f);
            end.Normalize();
            Quaternion.Lerp(ref start, ref end, 0.5f, out var result);
            Assert.AreEqual(Quaternion.Lerp(start, end, 0.5f), result);
        }

        [TestMethod]
        public void StaticMethod_Slerp_InterpolatesCorrectly()
        {
            var start = Quaternion.Identity;
            var end = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI);

            var s0 = Quaternion.Slerp(start, end, 0f);
            var s1 = Quaternion.Slerp(start, end, 1f);
            var mid = Quaternion.Slerp(start, end, 0.5f);

            Assert.IsTrue(Quaternion.NearEqual(s0, start));
            Assert.IsTrue(s0.IsNormalized);

            Assert.IsTrue(Quaternion.NearEqual(s1, end));
            Assert.IsTrue(s1.IsNormalized);

            Assert.AreEqual(0f, mid.X, ZeroTolerance);
            Assert.AreEqual(0f, mid.Y, ZeroTolerance);
            Assert.AreEqual(0.7071067f, mid.Z, ZeroTolerance);
            Assert.AreEqual(0.7071067f, mid.W, ZeroTolerance);
            Assert.IsTrue(mid.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_Slerp_RefOut_ReturnsSameResult()
        {
            var start = Quaternion.Identity;
            var end = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI);

            Quaternion.Slerp(ref start, ref end, 0f, out var s0);
            Quaternion.Slerp(ref start, ref end, 1f, out var s1);
            Quaternion.Slerp(ref start, ref end, 0.5f, out var mid);

            Assert.IsTrue(Quaternion.NearEqual(s0, start));
            Assert.IsTrue(s0.IsNormalized);

            Assert.IsTrue(Quaternion.NearEqual(s1, end));
            Assert.IsTrue(s1.IsNormalized);

            Assert.AreEqual(0f, mid.X, ZeroTolerance);
            Assert.AreEqual(0f, mid.Y, ZeroTolerance);
            Assert.AreEqual(0.7071067f, mid.Z, ZeroTolerance);
            Assert.AreEqual(0.7071067f, mid.W, ZeroTolerance);
            Assert.IsTrue(mid.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_Slerp_SmallAngle_InterpolatesCorrectly()
        {
            var start = Quaternion.Identity;
            var end = Quaternion.RotationAxis(Vector3.UnitX, MathF.PI / 6); // 30°

            var mid = Quaternion.Slerp(start, end, 0.5f);
            Assert.IsTrue(mid.IsNormalized);
            Assert.AreEqual(MathF.Sin(MathF.PI / 24), mid.X, ZeroTolerance); // 7.5°
            Assert.AreEqual(0f, mid.Y, ZeroTolerance);
            Assert.AreEqual(0f, mid.Z, ZeroTolerance);
            Assert.AreEqual(MathF.Cos(MathF.PI / 24), mid.W, ZeroTolerance);
        }

        [TestMethod]
        public void StaticMethod_Slerp_OrthogonalQuaternions_InterpolatesCorrectly()
        {
            var start = Quaternion.Identity;
            var end = Quaternion.RotationAxis(Vector3.UnitX, MathF.PI / 2); // 90° → dot = 0 exact

            var mid = Quaternion.Slerp(start, end, 0.5f);
            Assert.IsTrue(mid.IsNormalized);
            Assert.AreEqual(MathF.Sin(MathF.PI / 8), mid.X, ZeroTolerance); // 45°
            Assert.AreEqual(0f, mid.Y, ZeroTolerance);
            Assert.AreEqual(0f, mid.Z, ZeroTolerance);
            Assert.AreEqual(MathF.Cos(MathF.PI / 8), mid.W, ZeroTolerance);
        }

        [TestMethod]
        public void StaticMethod_Slerp_AntiParallelQuaternions_UsesShortestPath()
        {
            var start = new Quaternion(0f, 0f, 0f, 1f);
            var end = new Quaternion(0f, 0f, 0f, -0.9999999f);
            end.Normalize(); // near anti-paralell, dot ≈ -1

            var mid = Quaternion.Slerp(start, end, 0.5f);
            Assert.IsTrue(mid.IsNormalized);
            // It must interpolate along the short arc, rather than producing an unexpected quaternion.
            Assert.IsGreaterThan(0.7f, MathF.Abs(mid.W));
        }

        [TestMethod]
        public void StaticMethod_Slerp_NonStandardAxis_InterpolatesCorrectly()
        {
            var start = Quaternion.Identity;
            var end = Quaternion.RotationAxis(new Vector3(1f, 1f, 0f), MathF.PI / 2);

            var mid = Quaternion.Slerp(start, end, 0.5f);
            Assert.IsTrue(mid.IsNormalized);
            // The axis of rotation must be kept in the XY plane (Z = 0).
            Assert.AreEqual(0f, mid.Z, ZeroTolerance);
        }

        [TestMethod]
        public void StaticMethod_Slerp_BoundaryAmounts_ReturnsExpectedResults()
        {
            var start = Quaternion.Identity;
            var end = Quaternion.RotationAxis(Vector3.UnitY, MathF.PI / 3); // 60°

            var s025 = Quaternion.Slerp(start, end, 0.25f);
            var s075 = Quaternion.Slerp(start, end, 0.75f);

            Assert.IsTrue(s025.IsNormalized);
            Assert.IsTrue(s075.IsNormalized);
            Assert.IsLessThan(s025.W, s075.W); // 0.75 is closer to the end (smaller W)
        }

        [TestMethod]
        public void StaticMethod_Squad_InterpolatesCorrectly()
        {
            var q1 = Quaternion.Identity;
            var q2 = Quaternion.RotationAxis(Vector3.UnitX, MathF.PI / 2);
            var q3 = Quaternion.RotationAxis(Vector3.UnitY, MathF.PI / 2);
            var q4 = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI / 2);

            var result = Quaternion.Squad(q1, q2, q3, q4, 0.5f);
            Assert.IsTrue(result.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_Squad_RefOut_ReturnsSameResult()
        {
            var q1 = Quaternion.Identity;
            var q2 = Quaternion.RotationAxis(Vector3.UnitX, MathF.PI / 2);
            var q3 = Quaternion.RotationAxis(Vector3.UnitY, MathF.PI / 2);
            var q4 = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI / 2);
            Quaternion.Squad(ref q1, ref q2, ref q3, ref q4, 0.5f, out var result);
            Assert.AreEqual(Quaternion.Squad(q1, q2, q3, q4, 0.5f), result);
        }

        [TestMethod]
        public void StaticMethod_SquadSetup_ReturnsThreeControlPoints()
        {
            var q1 = Quaternion.Identity;
            var q2 = Quaternion.RotationAxis(Vector3.UnitX, MathF.PI / 4);
            var q3 = Quaternion.RotationAxis(Vector3.UnitY, MathF.PI / 4);
            var q4 = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI / 4);

            var controlPoints = Quaternion.SquadSetup(q1, q2, q3, q4);
            Assert.HasCount(3, controlPoints);
            Assert.IsTrue(controlPoints[0].IsNormalized);
            Assert.IsTrue(controlPoints[1].IsNormalized);
            Assert.IsTrue(controlPoints[2].IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_Barycentric_InterpolatesCorrectly()
        {
            var q1 = Quaternion.Identity;
            var q2 = Quaternion.RotationAxis(Vector3.UnitX, MathF.PI / 2);
            var q3 = Quaternion.RotationAxis(Vector3.UnitY, MathF.PI / 2);

            var result = Quaternion.Barycentric(q1, q2, q3, 1f, 0f);
            Assert.IsTrue(Quaternion.NearEqual(result, q2, 0.01f));

            result = Quaternion.Barycentric(q1, q2, q3, 0f, 1f);
            Assert.IsTrue(Quaternion.NearEqual(result, q3, 0.01f));
        }

        [TestMethod]
        public void StaticMethod_Barycentric_RefOut_ReturnsSameResult()
        {
            var q1 = Quaternion.Identity;
            var q2 = Quaternion.RotationAxis(Vector3.UnitX, MathF.PI / 2);
            var q3 = Quaternion.RotationAxis(Vector3.UnitY, MathF.PI / 2);
            Quaternion.Barycentric(ref q1, ref q2, ref q3, 0.5f, 0.25f, out var result);
            Assert.AreEqual(Quaternion.Barycentric(q1, q2, q3, 0.5f, 0.25f), result);
        }

        [TestMethod]
        public void StaticMethod_GetAngle_ReturnsCorrectAngle()
        {
            var q1 = Quaternion.Identity;
            var q2 = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI / 2);
            var angle = Quaternion.GetAngle(q1, q2);
            Assert.AreEqual(MathF.PI / 2, angle, ZeroTolerance);

            var same = Quaternion.RotationAxis(Vector3.UnitX, MathF.PI / 4);
            angle = Quaternion.GetAngle(q1, same);
            Assert.AreEqual(MathF.PI / 4, angle, ZeroTolerance);
        }

        [TestMethod]
        public void StaticMethod_GetAngle_RefOut_ReturnsSameResult()
        {
            var q1 = Quaternion.Identity;
            var q2 = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI / 3);
            Quaternion.GetAngle(ref q1, ref q2, out var result);
            Assert.AreEqual(Quaternion.GetAngle(q1, q2), result, ZeroTolerance);
        }

        #endregion

        #region Static Methods - Exponential, Logarithm

        [TestMethod]
        public void StaticMethod_Exponential_IdentityGivesZeroVector()
        {
            var zeroVec = new Quaternion(0f, 0f, 0f, 1f);
            var result = Quaternion.Exponential(zeroVec);
            Assert.IsTrue(Quaternion.NearEqual(result, Quaternion.Identity));
        }

        [TestMethod]
        public void StaticMethod_Exponential_RefOut_ReturnsSameResult()
        {
            var q = new Quaternion(0.1f, 0.2f, 0.3f, 0.9f);
            Quaternion.Exponential(ref q, out var result);
            Assert.AreEqual(Quaternion.Exponential(q), result);
        }

        [TestMethod]
        public void StaticMethod_Logarithm_IdentityGivesZero()
        {
            var result = Quaternion.Logarithm(Quaternion.Identity);
            Assert.IsTrue(Quaternion.NearEqual(result, new Quaternion(0f, 0f, 0f, 0f)));
        }

        [TestMethod]
        public void StaticMethod_Logarithm_RefOut_ReturnsSameResult()
        {
            var q = new Quaternion(0.1f, 0.2f, 0.3f, 0.9f);
            Quaternion.Logarithm(ref q, out var result);
            Assert.AreEqual(Quaternion.Logarithm(q), result);
        }

        #endregion

        #region Static Methods - RotationAxis, RotationYawPitchRoll

        [TestMethod]
        public void StaticMethod_RotationAxis_CreatesCorrectQuaternion()
        {
            var q = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI / 2);
            Assert.IsTrue(q.IsNormalized);
            Assert.AreEqual(MathF.Cos(MathF.PI / 4), q.W, ZeroTolerance);
            Assert.AreEqual(0f, q.X, ZeroTolerance);
            Assert.AreEqual(0f, q.Y, ZeroTolerance);
            Assert.AreEqual(MathF.Sin(MathF.PI / 4), q.Z, ZeroTolerance);
        }

        [TestMethod]
        public void StaticMethod_RotationAxis_RefOut_ReturnsSameResult()
        {
            var axis = Vector3.UnitX;
            Quaternion.RotationAxis(ref axis, MathF.PI / 3, out var result);
            Assert.AreEqual(Quaternion.RotationAxis(axis, MathF.PI / 3), result);
        }

        [TestMethod]
        public void StaticMethod_RotationYawPitchRoll_CreatesCorrectQuaternion()
        {
            var q = Quaternion.RotationYawPitchRoll(0f, 0f, 0f);
            Assert.IsTrue(Quaternion.NearEqual(q, Quaternion.Identity));

            q = Quaternion.RotationYawPitchRoll(MathF.PI / 2, 0f, 0f);
            Assert.IsTrue(q.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_RotationYawPitchRoll_OutOverload_ReturnsSameResult()
        {
            Quaternion.RotationYawPitchRoll(MathF.PI / 4, MathF.PI / 6, MathF.PI / 3, out var result);
            Assert.AreEqual(Quaternion.RotationYawPitchRoll(MathF.PI / 4, MathF.PI / 6, MathF.PI / 3), result);
        }

        #endregion

        #region Static Methods - RotationMatrix

        [TestMethod]
        public void StaticMethod_RotationMatrix_FromMatrix4x4_CreatesEquivalentQuaternion()
        {
            var angle = MathF.PI / 4;
            var axis = Vector3.UnitZ;
            var q = Quaternion.RotationAxis(axis, angle);
            var mat = Matrix4x4.Transformation(Vector3.Zero, q, Vector3.One);
            var qFromMat = Quaternion.RotationMatrix(mat);
            Assert.IsTrue(qFromMat.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_RotationMatrix_FromMatrix3x3_CreatesEquivalentQuaternion()
        {
            var mat = Matrix3x3.Identity;
            var qFromMat = Quaternion.RotationMatrix(mat);
            Assert.IsTrue(qFromMat.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_RotationMatrix_RefOutMatrix4x4_ReturnsSameResult()
        {
            var mat = Matrix4x4.Identity;
            Quaternion.RotationMatrix(ref mat, out var result);
            Assert.AreEqual(Quaternion.RotationMatrix(mat), result);
        }

        [TestMethod]
        public void StaticMethod_RotationMatrix_RefOutMatrix3x3_ReturnsSameResult()
        {
            var mat = Matrix3x3.Identity;
            Quaternion.RotationMatrix(ref mat, out var result);
            Assert.AreEqual(Quaternion.RotationMatrix(mat), result);
        }

        #endregion

        #region Static Methods - LookAt, Billboard, RotateFromDirection, RotateTowards

        [TestMethod]
        public void StaticMethod_LookAtLH_CreatesValidQuaternion()
        {
            var eye = new Vector3(0f, 0f, 5f);
            var target = Vector3.Zero;
            var up = Vector3.UnitY;
            var q = Quaternion.LookAtLH(eye, target, up);
            Assert.IsTrue(q.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_LookAtLH_WithAxis_CleansRotation()
        {
            var eye = new Vector3(0f, 0f, 5f);
            var target = Vector3.Zero;
            var up = Vector3.UnitY;
            var q = Quaternion.LookAtLH(eye, target, up, Axis.Z);
            Assert.IsTrue(q.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_LookAtLH_RefOut_ReturnsSameResult()
        {
            var eye = new Vector3(0f, 0f, 5f);
            var target = Vector3.Zero;
            var up = Vector3.UnitY;
            Quaternion.LookAtLH(ref eye, ref target, ref up, out var result);
            Assert.AreEqual(Quaternion.LookAtLH(eye, target, up), result);
        }

        [TestMethod]
        public void StaticMethod_LookAtRH_CreatesValidQuaternion()
        {
            var eye = new Vector3(0f, 0f, -5f);
            var target = Vector3.Zero;
            var up = Vector3.UnitY;
            var q = Quaternion.LookAtRH(eye, target, up);
            Assert.IsTrue(q.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_LookAtRH_RefOut_ReturnsSameResult()
        {
            var eye = new Vector3(0f, 0f, -5f);
            var target = Vector3.Zero;
            var up = Vector3.UnitY;
            Quaternion.LookAtRH(ref eye, ref target, ref up, out var result);
            Assert.AreEqual(Quaternion.LookAtRH(eye, target, up), result);
        }

        [TestMethod]
        public void StaticMethod_RotationLookAtLH_CreatesValidQuaternion()
        {
            var forward = Vector3.UnitZ;
            var up = Vector3.UnitY;
            var q = Quaternion.RotationLookAtLH(forward, up);
            Assert.IsTrue(q.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_RotationLookAtLH_RefOut_ReturnsSameResult()
        {
            var forward = Vector3.UnitZ;
            var up = Vector3.UnitY;
            Quaternion.RotationLookAtLH(ref forward, ref up, out var result);
            Assert.AreEqual(Quaternion.RotationLookAtLH(forward, up), result);
        }

        [TestMethod]
        public void StaticMethod_RotationLookAtRH_CreatesValidQuaternion()
        {
            var forward = Vector3.UnitZ;
            var up = Vector3.UnitY;
            var q = Quaternion.RotationLookAtRH(forward, up);
            Assert.IsTrue(q.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_RotationLookAtRH_RefOut_ReturnsSameResult()
        {
            var forward = Vector3.UnitZ;
            var up = Vector3.UnitY;
            Quaternion.RotationLookAtRH(ref forward, ref up, out var result);
            Assert.AreEqual(Quaternion.RotationLookAtRH(forward, up), result);
        }

        [TestMethod]
        public void StaticMethod_BillboardLH_CreatesValidQuaternion()
        {
            var objPos = Vector3.Zero;
            var camPos = new Vector3(0f, 0f, 5f);
            var camUp = Vector3.UnitY;
            var camForward = Vector3.UnitZ;
            var q = Quaternion.BillboardLH(objPos, camPos, camUp, camForward);
            Assert.IsTrue(q.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_BillboardLH_RefOut_ReturnsSameResult()
        {
            var objPos = Vector3.Zero;
            var camPos = new Vector3(0f, 0f, 5f);
            var camUp = Vector3.UnitY;
            var camForward = Vector3.UnitZ;
            Quaternion.BillboardLH(ref objPos, ref camPos, ref camUp, ref camForward, out var result);
            Assert.AreEqual(Quaternion.BillboardLH(objPos, camPos, camUp, camForward), result);
        }

        [TestMethod]
        public void StaticMethod_BillboardRH_CreatesValidQuaternion()
        {
            var objPos = Vector3.Zero;
            var camPos = new Vector3(0f, 0f, -5f);
            var camUp = Vector3.UnitY;
            var camForward = Vector3.UnitZ;
            var q = Quaternion.BillboardRH(objPos, camPos, camUp, camForward);
            Assert.IsTrue(q.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_BillboardRH_RefOut_ReturnsSameResult()
        {
            var objPos = Vector3.Zero;
            var camPos = new Vector3(0f, 0f, -5f);
            var camUp = Vector3.UnitY;
            var camForward = Vector3.UnitZ;
            Quaternion.BillboardRH(ref objPos, ref camPos, ref camUp, ref camForward, out var result);
            Assert.AreEqual(Quaternion.BillboardRH(objPos, camPos, camUp, camForward), result);
        }

        [TestMethod]
        public void StaticMethod_RotateFromDirection_CreatesValidQuaternion()
        {
            var direction = Vector3.UnitZ;
            var up = Vector3.UnitY;
            var q = Quaternion.RotateFromDirection(direction, up);
            Assert.IsTrue(q.IsNormalized);
        }

        [TestMethod]
        public void StaticMethod_RotateFromDirection_RefOut_ReturnsSameResult()
        {
            var direction = Vector3.UnitZ;
            var up = Vector3.UnitY;
            Quaternion.RotateFromDirection(ref direction, ref up, out var result);
            Assert.AreEqual(Quaternion.RotateFromDirection(direction, up), result);
        }

        [TestMethod]
        public void StaticMethod_RotateTowards_ReturnsCorrectQuaternion()
        {
            var from = Quaternion.Identity;
            var to = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI / 2);
            var result = Quaternion.RotateTowards(from, to, MathF.PI);
            Assert.IsTrue(Quaternion.NearEqual(result, to));

            result = Quaternion.RotateTowards(from, to, 0f);
            Assert.IsTrue(Quaternion.NearEqual(result, from));
        }

        [TestMethod]
        public void StaticMethod_RotateTowards_RefOut_ReturnsSameResult()
        {
            var from = Quaternion.Identity;
            var to = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI / 4);
            Quaternion.RotateTowards(ref from, ref to, MathF.PI / 2, out var result);
            Assert.AreEqual(Quaternion.RotateTowards(from, to, MathF.PI / 2), result);
        }

        #endregion

        #region Operators

        [TestMethod]
        public void Operator_Addition_SumsQuaternions()
        {
            var left = new Quaternion(1f, 2f, 3f, 4f);
            var right = new Quaternion(5f, 6f, 7f, 8f);
            var result = left + right;
            Assert.AreEqual(6f, result.X);
            Assert.AreEqual(8f, result.Y);
            Assert.AreEqual(10f, result.Z);
            Assert.AreEqual(12f, result.W);
        }

        [TestMethod]
        public void Operator_Subtraction_DiffersQuaternions()
        {
            var left = new Quaternion(5f, 6f, 7f, 8f);
            var right = new Quaternion(1f, 2f, 3f, 4f);
            var result = left - right;
            Assert.AreEqual(4f, result.X);
            Assert.AreEqual(4f, result.Y);
            Assert.AreEqual(4f, result.Z);
            Assert.AreEqual(4f, result.W);
        }

        [TestMethod]
        public void Operator_Negation_ReversesQuaternion()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var result = -q;
            Assert.AreEqual(-1f, result.X);
            Assert.AreEqual(-2f, result.Y);
            Assert.AreEqual(-3f, result.Z);
            Assert.AreEqual(-4f, result.W);
        }

        [TestMethod]
        public void Operator_MultiplyScalar_ScalesQuaternion()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var result = q * 2f;
            Assert.AreEqual(2f, result.X);
            Assert.AreEqual(4f, result.Y);
            Assert.AreEqual(6f, result.Z);
            Assert.AreEqual(8f, result.W);
        }

        [TestMethod]
        public void Operator_MultiplyScalar_LeftSide_ScalesQuaternion()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var result = 2f * q;
            Assert.AreEqual(2f, result.X);
            Assert.AreEqual(4f, result.Y);
            Assert.AreEqual(6f, result.Z);
            Assert.AreEqual(8f, result.W);
        }

        [TestMethod]
        public void Operator_MultiplyQuaternion_ComposesRotations()
        {
            var identity = Quaternion.Identity;
            var q = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI / 2);
            var result = identity * q;
            Assert.IsTrue(Quaternion.NearEqual(result, q));

            result = q * identity;
            Assert.IsTrue(Quaternion.NearEqual(result, q));
        }

        [TestMethod]
        public void Operator_Equality_ReturnsTrueForEqualQuaternions()
        {
            var q1 = new Quaternion(1f, 2f, 3f, 4f);
            var q2 = new Quaternion(1f, 2f, 3f, 4f);
            Assert.IsTrue(q1 == q2);
        }

        [TestMethod]
        public void Operator_Inequality_ReturnsTrueForDifferentQuaternions()
        {
            var q1 = new Quaternion(1f, 2f, 3f, 4f);
            var q2 = new Quaternion(5f, 6f, 7f, 8f);
            Assert.IsTrue(q1 != q2);
        }

        [TestMethod]
        public void Operator_Equality_ReturnsFalseForDifferentQuaternions()
        {
            var q1 = new Quaternion(1f, 2f, 3f, 4f);
            var q2 = new Quaternion(5f, 6f, 7f, 8f);
            Assert.IsFalse(q1 == q2);
        }

        [TestMethod]
        public void Operator_Inequality_ReturnsFalseForEqualQuaternions()
        {
            var q1 = new Quaternion(1f, 2f, 3f, 4f);
            var q2 = new Quaternion(1f, 2f, 3f, 4f);
            Assert.IsFalse(q1 != q2);
        }

        #endregion

        #region Conversions

        [TestMethod]
        public void Conversion_ToSystemNumericsQuaternion_ConvertsCorrectly()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            System.Numerics.Quaternion sys = (System.Numerics.Quaternion)q;
            Assert.AreEqual(1f, sys.X);
            Assert.AreEqual(2f, sys.Y);
            Assert.AreEqual(3f, sys.Z);
            Assert.AreEqual(4f, sys.W);
        }

        [TestMethod]
        public void Conversion_FromSystemNumericsQuaternion_ConvertsCorrectly()
        {
            System.Numerics.Quaternion sys = new(1f, 2f, 3f, 4f);
            var q = (Quaternion)sys;
            Assert.AreEqual(1f, q.X);
            Assert.AreEqual(2f, q.Y);
            Assert.AreEqual(3f, q.Z);
            Assert.AreEqual(4f, q.W);
        }

        #endregion

        #region Equals, GetHashCode, ToString, NearEqual

        [TestMethod]
        public void Method_Equals_Object_ReturnsCorrectValue()
        {
            var q1 = new Quaternion(1f, 2f, 3f, 4f);
            Assert.IsTrue(q1.Equals((object)new Quaternion(1f, 2f, 3f, 4f)));
            Assert.IsFalse(q1.Equals((object)new Quaternion(5f, 6f, 7f, 8f)));
            Assert.IsFalse(q1.Equals((object)"not a quaternion"));
            Assert.IsFalse(q1.Equals((object)null));
        }

        [TestMethod]
        public void Method_Equals_Quaternion_ReturnsCorrectValue()
        {
            var q1 = new Quaternion(1f, 2f, 3f, 4f);
            var q2 = new Quaternion(1f, 2f, 3f, 4f);
            var q3 = new Quaternion(5f, 6f, 7f, 8f);
            Assert.IsTrue(q1.Equals(q2));
            Assert.IsFalse(q1.Equals(q3));
        }

        [TestMethod]
        public void Method_Equals_Ref_ReturnsCorrectValue()
        {
            var q1 = new Quaternion(1f, 2f, 3f, 4f);
            var q2 = new Quaternion(1f, 2f, 3f, 4f);
            Assert.IsTrue(q1.Equals(ref q2));
        }

        [TestMethod]
        public void Method_GetHashCode_ReturnsConsistentValue()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var hash1 = q.GetHashCode();
            var hash2 = q.GetHashCode();
            Assert.AreEqual(hash1, hash2);
        }

        [TestMethod]
        public void Method_GetHashCode_DifferentQuaternionsHaveDifferentHash()
        {
            var q1 = new Quaternion(1f, 2f, 3f, 4f);
            var q2 = new Quaternion(5f, 6f, 7f, 8f);
            Assert.AreNotEqual(q1.GetHashCode(), q2.GetHashCode());
        }

        [TestMethod]
        public void Method_ToString_ReturnsFormattedString()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var str = q.ToString();
            Assert.Contains("X:", str);
            Assert.Contains("Y:", str);
            Assert.Contains("Z:", str);
            Assert.Contains("W:", str);
        }

        [TestMethod]
        public void Method_ToString_WithFormat_ReturnsFormattedString()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var str = q.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            Assert.Contains("1.00", str);
            Assert.Contains("2.00", str);
            Assert.Contains("3.00", str);
            Assert.Contains("4.00", str);
        }

        [TestMethod]
        public void Method_ToString_WithFormatProvider_ReturnsFormattedString()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var str = q.ToString((IFormatProvider)System.Globalization.CultureInfo.InvariantCulture);
            Assert.Contains("X:", str);
            Assert.Contains("W:", str);
        }

        [TestMethod]
        public void Method_ToString_WithFormatAndProvider_ReturnsFormattedString()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var str = q.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            Assert.Contains("1.00", str);
            Assert.Contains("4.00", str);
        }

        [TestMethod]
        public void Method_ToString_NullFormat_DelegatesToOverload()
        {
            var q = new Quaternion(1f, 2f, 3f, 4f);
            var str1 = q.ToString((string)null);
            var str2 = q.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Assert.IsNotNull(str1);
            Assert.IsNotNull(str2);
        }

        [TestMethod]
        public void Method_GetDescription_ReturnsDescriptionString()
        {
            var q = Quaternion.RotationAxis(Vector3.UnitZ, MathF.PI / 2);
            var desc = q.GetDescription();
            Assert.Contains("Angle:", desc);
            Assert.Contains("axis", desc);
        }

        [TestMethod]
        public void StaticMethod_NearEqual_ReturnsCorrectValue()
        {
            var q1 = new Quaternion(1f, 2f, 3f, 4f);
            var q2 = new Quaternion(1f + 0.00001f, 2f, 3f, 4f);
            var q3 = new Quaternion(5f, 6f, 7f, 8f);
            Assert.IsTrue(Quaternion.NearEqual(q1, q2, 0.001f));
            Assert.IsFalse(Quaternion.NearEqual(q1, q3));
        }

        [TestMethod]
        public void StaticMethod_NearEqual_WithCustomEpsilon_ReturnsCorrectValue()
        {
            var q1 = new Quaternion(1f, 2f, 3f, 4f);
            var q2 = new Quaternion(1.01f, 2f, 3f, 4f);
            Assert.IsFalse(Quaternion.NearEqual(q1, q2, 0.0001f));
            Assert.IsTrue(Quaternion.NearEqual(q1, q2, 0.02f));
        }

        #endregion
    }
}
