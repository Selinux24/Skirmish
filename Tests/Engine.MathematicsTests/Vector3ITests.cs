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
    public class Vector3ITests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod]
        public void ConstructorSingleValue_ValidInput()
        {
            // Arrange & Act
            var vector = new Vector3I(5);

            // Assert
            Assert.AreEqual(5, vector.X);
            Assert.AreEqual(5, vector.Y);
            Assert.AreEqual(5, vector.Z);
        }

        [TestMethod]
        public void ConstructorSingleValue_NegativeInput()
        {
            // Arrange & Act
            var vector = new Vector3I(-10);

            // Assert
            Assert.AreEqual(-10, vector.X);
            Assert.AreEqual(-10, vector.Y);
            Assert.AreEqual(-10, vector.Z);
        }

        [TestMethod]
        public void ConstructorThreeValues_ValidInputs()
        {
            // Arrange & Act
            var x = 7;
            var y = -3;
            var z = 42;
            var vector = new Vector3I(x, y, z);

            // Assert
            Assert.AreEqual(7, vector.X);
            Assert.AreEqual(-3, vector.Y);
            Assert.AreEqual(42, vector.Z);
        }

        [TestMethod]
        public void ConstructorFromVector2I()
        {
            // Arrange & Act
            var vector2 = new Vector2I(10, 20);
            int zValue = 30;
            var vector = new Vector3I(vector2, zValue);

            // Assert
            Assert.AreEqual(10, vector.X);
            Assert.AreEqual(20, vector.Y);
            Assert.AreEqual(30, vector.Z);
        }

        [TestMethod]
        public void ConstructorFromArray_ValidInputs()
        {
            // Arrange & Act
            int[] values = [5, 10, 15];
            var vector = new Vector3I(values);

            // Assert
            Assert.AreEqual(5, vector.X);
            Assert.AreEqual(10, vector.Y);
            Assert.AreEqual(15, vector.Z);
        }

        [TestMethod]
        public void ConstructorFromArray_NullInput_ThrowsException()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new Vector3I(null));
        }

        [TestMethod]
        public void ConstructorFromArray_InvalidLength_OneElement_ThrowsException()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Vector3I([5]));
        }

        [TestMethod]
        public void ConstructorFromArray_InvalidLength_TwoElements_ThrowsException()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Vector3I([5, 10]));
        }

        [TestMethod]
        public void ConstructorFromArray_FourElements_ThrowsException()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Vector3I([5, 10, 15, 20]));
        }

        [TestMethod]
        public void StaticProperties_SizeInBytes_IsCorrect()
        {
            // Assert
            var size = Vector3I.SizeInBytes;
            Assert.IsGreaterThan(0, size);
        }

        [TestMethod]
        public void StaticProperties_Zero_VectorIsZeroComponents()
        {
            // Act
            var zero = Vector3I.Zero;

            // Assert
            Assert.AreEqual(0, zero.X);
            Assert.AreEqual(0, zero.Y);
            Assert.AreEqual(0, zero.Z);
            Assert.IsTrue(zero.IsZero);
        }

        [TestMethod]
        public void StaticProperties_One_VectorIsAllOnes()
        {
            // Act
            var one = Vector3I.One;

            // Assert
            Assert.AreEqual(1, one.X);
            Assert.AreEqual(1, one.Y);
            Assert.AreEqual(1, one.Z);
        }

        [TestMethod]
        public void StaticProperties_Up_CorrectComponents()
        {
            // Act
            var up = Vector3I.Up;

            // Assert
            Assert.AreEqual(0, up.X);
            Assert.AreEqual(1, up.Y);
            Assert.AreEqual(0, up.Z);
        }

        [TestMethod]
        public void StaticProperties_Down_CorrectComponents()
        {
            // Act
            var down = Vector3I.Down;

            // Assert
            Assert.AreEqual(0, down.X);
            Assert.AreEqual(-1, down.Y);
            Assert.AreEqual(0, down.Z);
        }

        [TestMethod]
        public void StaticProperties_Left_CorrectComponents()
        {
            // Act
            var left = Vector3I.Left;

            // Assert
            Assert.AreEqual(-1, left.X);
            Assert.AreEqual(0, left.Y);
            Assert.AreEqual(0, left.Z);
        }

        [TestMethod]
        public void StaticProperties_Right_CorrectComponents()
        {
            // Act
            var right = Vector3I.Right;

            // Assert
            Assert.AreEqual(1, right.X);
            Assert.AreEqual(0, right.Y);
            Assert.AreEqual(0, right.Z);
        }

        [TestMethod]
        public void StaticProperties_ForwardRH_CorrectComponents()
        {
            // Act
            var forwardRH = Vector3I.ForwardRH;

            // Assert
            Assert.AreEqual(0, forwardRH.X);
            Assert.AreEqual(0, forwardRH.Y);
            Assert.AreEqual(-1, forwardRH.Z);
        }

        [TestMethod]
        public void StaticProperties_BackwardRH_CorrectComponents()
        {
            // Act
            var backwardRH = Vector3I.BackwardRH;

            // Assert
            Assert.AreEqual(0, backwardRH.X);
            Assert.AreEqual(0, backwardRH.Y);
            Assert.AreEqual(1, backwardRH.Z);
        }

        [TestMethod]
        public void StaticProperties_ForwardLH_CorrectComponents()
        {
            // Act
            var forwardLH = Vector3I.ForwardLH;

            // Assert
            Assert.AreEqual(0, forwardLH.X);
            Assert.AreEqual(0, forwardLH.Y);
            Assert.AreEqual(1, forwardLH.Z);
        }

        [TestMethod]
        public void StaticProperties_BackwardLH_CorrectComponents()
        {
            // Act
            var backwardLH = Vector3I.BackwardLH;

            // Assert
            Assert.AreEqual(0, backwardLH.X);
            Assert.AreEqual(0, backwardLH.Y);
            Assert.AreEqual(-1, backwardLH.Z);
        }

        [TestMethod]
        public void StaticProperties_UnitX_CorrectComponents()
        {
            // Act
            var unitX = Vector3I.UnitX;

            // Assert
            Assert.AreEqual(1, unitX.X);
            Assert.AreEqual(0, unitX.Y);
            Assert.AreEqual(0, unitX.Z);
        }

        [TestMethod]
        public void StaticProperties_UnitY_CorrectComponents()
        {
            // Act
            var unitY = Vector3I.UnitY;

            // Assert
            Assert.AreEqual(0, unitY.X);
            Assert.AreEqual(1, unitY.Y);
            Assert.AreEqual(0, unitY.Z);
        }

        [TestMethod]
        public void StaticProperties_UnitZ_CorrectComponents()
        {
            // Act
            var unitZ = Vector3I.UnitZ;

            // Assert
            Assert.AreEqual(0, unitZ.X);
            Assert.AreEqual(0, unitZ.Y);
            Assert.AreEqual(1, unitZ.Z);
        }

        [TestMethod]
        public void IsZero_Property_ReturnsCorrectValue()
        {
            // Arrange & Act
            var zero = new Vector3I(0, 0, 0);
            var one = new Vector3I(1, 0, 0);
            var two = new Vector3I(0, 1, 0);

            // Assert
            Assert.IsTrue(zero.IsZero);
            Assert.IsFalse(one.IsZero);
            Assert.IsFalse(two.IsZero);
        }

        [TestMethod]
        public void IsZero_Property_WithNegativeComponents_ReturnsCorrectValue()
        {
            // Arrange & Act
            var zero = new Vector3I(-5, -3, -7);

            // Assert
            Assert.IsFalse(zero.IsZero);
        }

        [TestMethod]
        public void IsZero_Property_OneXOneY_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector = new Vector3I(0, 1, 2);

            // Assert
            Assert.IsFalse(vector.IsZero);
        }

        [TestMethod]
        public void IsZero_Property_TwoZonesReturnCorrectValue()
        {
            // Arrange & Act
            var zeroX = new Vector3I(5, 0, 0);

            // Assert
            Assert.IsFalse(zeroX.IsZero);
        }

        [TestMethod]
        public void IsZero_Property_AllNegative_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector = new Vector3I(-1, -2, -3);

            // Assert
            Assert.IsFalse(vector.IsZero);
        }

        [TestMethod]
        public void IndexProperty_GetXComponent_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector = new Vector3I(10, 20, 30);
            int xValue;

            // Assert - Verify access is valid
            xValue = vector[0];
            Assert.AreEqual(10, xValue);
        }

        [TestMethod]
        public void IndexProperty_GetYComponent_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector = new Vector3I(40, 50, 60);
            int yValue;

            // Assert - Verify access is valid
            yValue = vector[1];
            Assert.AreEqual(50, yValue);
        }

        [TestMethod]
        public void IndexProperty_GetZComponent_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector = new Vector3I(70, 80, 90);
            int zValue;

            // Assert - Verify access is valid
            zValue = vector[2];
            Assert.AreEqual(90, zValue);
        }

        [TestMethod]
        public void IndexProperty_GetInvalidIndex_ThrowsArgumentOutOfRangeException()
        {
            var vector = new Vector3I(1, 2, 3);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => vector[3]);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => vector[-1]);
        }

        [TestMethod]
        public void IndexProperty_SetXComponent_ModifiesCorrectly()
        {
            // Arrange & Act
            var vector = new Vector3I(0, 0, 0);
            int newValue = 42;
            vector[0] = newValue;

            // Assert
            Assert.AreEqual(newValue, vector.X);
        }

        [TestMethod]
        public void IndexProperty_SetYComponent_ModifiesCorrectly()
        {
            // Arrange & Act
            var vector = new Vector3I(0, 0, 0);
            int newValue = 17;
            vector[1] = newValue;

            // Assert
            Assert.AreEqual(newValue, vector.Y);
        }

        [TestMethod]
        public void IndexProperty_SetZComponent_ModifiesCorrectly()
        {
            // Arrange & Act
            var vector = new Vector3I(0, 0, 0);
            int newValue = 25;
            vector[2] = newValue;

            // Assert
            Assert.AreEqual(newValue, vector.Z);
        }

        [TestMethod]
        public void IndexProperty_SetInvalidIndex_ThrowsArgumentOutOfRangeException()
        {
            var vector = new Vector3I(1, 2, 3);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => vector[4] = 99);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => vector[-1] = -99);
        }

        [TestMethod]
        public void StaticAdd_TwoVectors_ReturnsCorrectSum()
        {
            // Arrange & Act
            var left = new Vector3I(2, 4, 6);
            var right = new Vector3I(1, 3, 5);
            var result = Vector3I.Add(left, right);

            // Assert
            Assert.AreEqual(3, result.X);
            Assert.AreEqual(7, result.Y);
            Assert.AreEqual(11, result.Z);
        }

        [TestMethod]
        public void StaticAdd_TwoVectors_NegativeValues_ReturnsCorrectSum()
        {
            // Arrange & Act
            var left = new Vector3I(-2, -4, -6);
            var right = new Vector3I(1, 3, 5);
            var result = Vector3I.Add(left, right);

            // Assert
            Assert.AreEqual(-1, result.X);
            Assert.AreEqual(-1, result.Y);
            Assert.AreEqual(-1, result.Z);
        }

        [TestMethod]
        public void StaticAdd_VectorAndScalar_ReturnsCorrectSum()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            int scalar = 7;
            var result = Vector3I.Add(vector, scalar);

            // Assert
            Assert.AreEqual(12, result.X);
            Assert.AreEqual(17, result.Y);
            Assert.AreEqual(22, result.Z);
        }

        [TestMethod]
        public void StaticAdd_RefTwoVectors_ReturnsCorrectSum()
        {
            // Arrange & Act
            var left = new Vector3I(2, 4, 6);
            var right = new Vector3I(1, 3, 5);

            Assert.AreEqual(2, left.X);
            Assert.AreEqual(4, left.Y);
            Assert.AreEqual(6, left.Z);
            Assert.AreEqual(1, right.X);
            Assert.AreEqual(3, right.Y);
            Assert.AreEqual(5, right.Z);

            Vector3I.Add(ref left, ref right, out Vector3I result);

            // Assert - Verify results
            Assert.AreEqual(3, result.X);
            Assert.AreEqual(7, result.Y);
            Assert.AreEqual(11, result.Z);
        }

        [TestMethod]
        public void StaticAdd_RefVectorAndScalar_ReturnsCorrectSum()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            int scalar = 7;

            Vector3I.Add(ref vector, scalar, out Vector3I result);

            // Assert - Verify results
            Assert.AreEqual(12, result.X);
            Assert.AreEqual(17, result.Y);
            Assert.AreEqual(22, result.Z);
        }

        [TestMethod]
        public void StaticSubtract_TwoVectors_ReturnsCorrectDifference()
        {
            // Arrange & Act
            var left = new Vector3I(5, 10, 15);
            var right = new Vector3I(2, 4, 6);
            var result = Vector3I.Subtract(left, right);

            // Assert
            Assert.AreEqual(3, result.X);
            Assert.AreEqual(6, result.Y);
            Assert.AreEqual(9, result.Z);
        }

        [TestMethod]
        public void StaticSubtract_TwoVectors_NegativeValues_ReturnsCorrectDifference()
        {
            // Arrange & Act
            var left = new Vector3I(-2, -4, -6);
            var right = new Vector3I(1, 3, 5);
            var result = Vector3I.Subtract(left, right);

            // Assert
            Assert.AreEqual(-3, result.X);
            Assert.AreEqual(-7, result.Y);
            Assert.AreEqual(-11, result.Z);
        }

        [TestMethod]
        public void StaticSubtract_VectorAndScalar_ReturnsCorrectDifference()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            int scalar = 7;
            var result = Vector3I.Subtract(vector, scalar);

            // Assert
            Assert.AreEqual(-2, result.X);
            Assert.AreEqual(3, result.Y);
            Assert.AreEqual(8, result.Z);
        }

        [TestMethod]
        public void StaticSubtract_ScalarAndVector_ReturnsCorrectDifference()
        {
            // Arrange & Act
            int scalar = 7;
            var vector = new Vector3I(5, 10, 15);
            var result = Vector3I.Subtract(scalar, vector);

            // Assert
            Assert.AreEqual(2, result.X);
            Assert.AreEqual(-3, result.Y);
            Assert.AreEqual(-8, result.Z);
        }

        [TestMethod]
        public void StaticSubtract_RefTwoVectors_ReturnsCorrectDifference()
        {
            // Arrange & Act
            var left = new Vector3I(5, 10, 15);
            var right = new Vector3I(2, 4, 6);

            Assert.AreEqual(5, left.X);
            Assert.AreEqual(10, left.Y);
            Assert.AreEqual(15, left.Z);
            Assert.AreEqual(2, right.X);
            Assert.AreEqual(4, right.Y);
            Assert.AreEqual(6, right.Z);

            Vector3I.Subtract(ref left, ref right, out Vector3I result);

            // Assert - Verify results
            Assert.AreEqual(3, result.X);
            Assert.AreEqual(6, result.Y);
            Assert.AreEqual(9, result.Z);
        }

        [TestMethod]
        public void StaticSubtract_RefVectorAndScalar_ReturnsCorrectDifference()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            int scalar = 7;

            Vector3I.Subtract(ref vector, scalar, out Vector3I result);

            // Assert - Verify results
            Assert.AreEqual(-2, result.X);
            Assert.AreEqual(3, result.Y);
            Assert.AreEqual(8, result.Z);
        }

        [TestMethod]
        public void StaticSubtract_RefScalarAndVector_ReturnsCorrectDifference()
        {
            // Arrange & Act
            int scalar = 7;
            var vector = new Vector3I(5, 10, 15);

            Vector3I.Subtract(scalar, ref vector, out Vector3I result);

            // Assert - Verify results
            Assert.AreEqual(2, result.X);
            Assert.AreEqual(-3, result.Y);
            Assert.AreEqual(-8, result.Z);
        }

        [TestMethod]
        public void StaticNegate_Vector_ReturnsCorrectNegation()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            var result = Vector3I.Negate(vector);

            // Assert
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-10, result.Y);
            Assert.AreEqual(-15, result.Z);
        }

        [TestMethod]
        public void StaticNegate_Vector_NegativeValues_ReturnsCorrectNegation()
        {
            // Arrange & Act
            var vector = new Vector3I(-2, -4, -6);
            var result = Vector3I.Negate(vector);

            // Assert
            Assert.AreEqual(2, result.X);
            Assert.AreEqual(4, result.Y);
            Assert.AreEqual(6, result.Z);
        }

        [TestMethod]
        public void StaticNegate_RefVector_ReturnsCorrectNegation()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);

            Assert.AreEqual(5, vector.X);
            Assert.AreEqual(10, vector.Y);
            Assert.AreEqual(15, vector.Z);

            Vector3I.Negate(ref vector, out Vector3I result);

            // Assert - Verify results
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-10, result.Y);
            Assert.AreEqual(-15, result.Z);
        }

        [TestMethod]
        public void StaticAbs_Vector_ReturnsCorrectAbsoluteValue()
        {
            // Arrange & Act
            var vector = new Vector3I(-5, 10, -15);
            var result = Vector3I.Abs(vector);

            // Assert
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(10, result.Y);
            Assert.AreEqual(15, result.Z);
        }

        [TestMethod]
        public void StaticAbs_Vector_MixedValues_ReturnsCorrectAbsoluteValue()
        {
            // Arrange & Act
            var vector = new Vector3I(-2, -4, 6);
            var result = Vector3I.Abs(vector);

            // Assert
            Assert.AreEqual(2, result.X);
            Assert.AreEqual(4, result.Y);
            Assert.AreEqual(6, result.Z);
        }

        [TestMethod]
        public void StaticAbs_RefVector_ReturnsCorrectAbsoluteValue()
        {
            // Arrange & Act
            var vector = new Vector3I(-5, 10, -15);

            Assert.AreEqual(-5, vector.X);
            Assert.AreEqual(10, vector.Y);
            Assert.AreEqual(-15, vector.Z);

            Vector3I.Abs(ref vector, out Vector3I result);

            // Assert - Verify results
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(10, result.Y);
            Assert.AreEqual(15, result.Z);
        }

        [TestMethod]
        public void StaticComponentMin_TwoVectors_ReturnsCorrectMinimum()
        {
            // Arrange & Act
            var a = new Vector3I(7, 8, 9);
            var b = new Vector3I(10, 5, 6);
            var result = Vector3I.ComponentMin(a, b);

            // Assert - Component-wise minimum
            Assert.AreEqual(7, result.X);   // min(7, 10)
            Assert.AreEqual(5, result.Y);   // min(8, 5)
            Assert.AreEqual(6, result.Z);   // min(9, 6)
        }

        [TestMethod]
        public void StaticComponentMax_TwoVectors_ReturnsCorrectMaximum()
        {
            // Arrange & Act
            var a = new Vector3I(7, 8, 9);
            var b = new Vector3I(10, 5, 6);
            var result = Vector3I.ComponentMax(a, b);

            // Assert - Component-wise maximum
            Assert.AreEqual(10, result.X);   // max(7, 10)
            Assert.AreEqual(8, result.Y);    // max(8, 5)
            Assert.AreEqual(9, result.Z);    // max(9, 6)
        }

        [TestMethod]
        public void StaticMax_TwoVectors_ReturnsCorrectMaximum()
        {
            // Arrange & Act
            var left = new Vector3I(5, 10, 15);
            var right = new Vector3I(2, 4, 6);

            Assert.AreEqual(5, left.X);
            Assert.AreEqual(10, left.Y);
            Assert.AreEqual(15, left.Z);
            Assert.AreEqual(2, right.X);
            Assert.AreEqual(4, right.Y);
            Assert.AreEqual(6, right.Z);

            // Assert - Verify results (component-wise max)
            Vector3I.Max(ref left, ref right, out Vector3I result);
            Assert.AreEqual(5, result.X);   // max(5, 2)
            Assert.AreEqual(10, result.Y);  // max(10, 4)
            Assert.AreEqual(15, result.Z);  // max(15, 6)

            result = Vector3I.Max(left, right);
            Assert.AreEqual(5, result.X);   // max(5, 2)
            Assert.AreEqual(10, result.Y);  // max(10, 4)
            Assert.AreEqual(15, result.Z);  // max(15, 6)
        }

        [TestMethod]
        public void StaticMin_TwoVectors_ReturnsCorrectMinimum()
        {
            // Arrange & Act
            var left = new Vector3I(20, 40, 60);
            var right = new Vector3I(10, 30, 50);

            Assert.AreEqual(20, left.X);
            Assert.AreEqual(40, left.Y);
            Assert.AreEqual(60, left.Z);
            Assert.AreEqual(10, right.X);
            Assert.AreEqual(30, right.Y);
            Assert.AreEqual(50, right.Z);

            // Assert - Verify results (component-wise min)
            Vector3I.Min(ref left, ref right, out Vector3I result);
            Assert.AreEqual(10, result.X);   // min(20, 10)
            Assert.AreEqual(30, result.Y);   // min(40, 30)
            Assert.AreEqual(50, result.Z);   // min(60, 50)

            result = Vector3I.Min(left, right);
            Assert.AreEqual(10, result.X);   // min(20, 10)
            Assert.AreEqual(30, result.Y);   // min(40, 30)
            Assert.AreEqual(50, result.Z);   // min(60, 50)
        }

        [TestMethod]
        public void OperatorPlus_TwoVectors_ReturnsCorrectSum()
        {
            // Arrange & Act
            var left = new Vector3I(2, 4, 6);
            var right = new Vector3I(1, 3, 5);
            var result = left + right;

            // Assert
            Assert.AreEqual(3, result.X);
            Assert.AreEqual(7, result.Y);
            Assert.AreEqual(11, result.Z);

            left += right;
            Assert.AreEqual(3, left.X);
            Assert.AreEqual(7, left.Y);
            Assert.AreEqual(11, left.Z);
        }

        [TestMethod]
        public void OperatorPlus_TwoVectors_NegativeValues_ReturnsCorrectSum()
        {
            // Arrange & Act
            var left = new Vector3I(-2, -4, -6);
            var right = new Vector3I(1, 3, 5);
            var result = left + right;

            // Assert
            Assert.AreEqual(-1, result.X);
            Assert.AreEqual(-1, result.Y);
            Assert.AreEqual(-1, result.Z);
        }

        [TestMethod]
        public void OperatorPlus_VectorAndScalar_ReturnsCorrectSum()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            int scalar = 7;
            var result = vector + scalar;

            // Assert
            Assert.AreEqual(12, result.X);
            Assert.AreEqual(17, result.Y);
            Assert.AreEqual(22, result.Z);
        }

        [TestMethod]
        public void OperatorPlus_ScalarAndVector_ReturnsCorrectSum()
        {
            // Arrange & Act
            int scalar = 3;
            var vector = new Vector3I(5, 10, 15);
            var result = scalar + vector;

            // Assert
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(13, result.Y);
            Assert.AreEqual(18, result.Z);
        }

        [TestMethod]
        public void OperatorPlus_Associative()
        {
            // Arrange & Act
            var a = new Vector3I(1, 2, 3);
            var b = new Vector3I(4, 5, 6);
            var c = new Vector3I(7, 8, 9);

            // Assert: (a + b) + c == a + (b + c)
            var leftResult = (a + b) + c;
            var rightResult = a + (b + c);

            Assert.AreEqual(leftResult.X, rightResult.X);
            Assert.AreEqual(leftResult.Y, rightResult.Y);
            Assert.AreEqual(leftResult.Z, rightResult.Z);
        }

        [TestMethod]
        public void OperatorMinus_TwoVectors_ReturnsCorrectDifference()
        {
            // Arrange & Act
            var left = new Vector3I(5, 10, 15);
            var right = new Vector3I(2, 4, 6);

            // Assert
            var result = left - right;
            Assert.AreEqual(3, result.X);
            Assert.AreEqual(6, result.Y);
            Assert.AreEqual(9, result.Z);

            left -= right;
            Assert.AreEqual(3, left.X);
            Assert.AreEqual(6, left.Y);
            Assert.AreEqual(9, left.Z);
        }

        [TestMethod]
        public void OperatorMinus_VectorAndScalar_ReturnsCorrectDifference()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            int scalar = 7;
            var result = vector - scalar;

            // Assert
            Assert.AreEqual(-2, result.X);
            Assert.AreEqual(3, result.Y);
            Assert.AreEqual(8, result.Z);
        }

        [TestMethod]
        public void OperatorMinus_ScalarAndVector_ReturnsCorrectDifference()
        {
            // Arrange & Act
            int scalar = 7;
            var vector = new Vector3I(5, 10, 15);
            var result = scalar - vector;

            // Assert
            Assert.AreEqual(2, result.X);
            Assert.AreEqual(-3, result.Y);
            Assert.AreEqual(-8, result.Z);
        }

        [TestMethod]
        public void OperatorMinus_Associative()
        {
            // Arrange & Act
            var a = new Vector3I(10, 20, 30);
            var b = new Vector3I(4, 5, 6);
            var c = new Vector3I(7, 8, 9);

            // Assert: (a - b) - c == a - (b + c)
            var leftResult = (a - b) - c;
            var rightResult = a - (b + c);

            Assert.AreEqual(leftResult.X, rightResult.X);
            Assert.AreEqual(leftResult.Y, rightResult.Y);
            Assert.AreEqual(leftResult.Z, rightResult.Z);
        }

        [TestMethod]
        public void OperatorUnaryPlus_Vector_ReturnsCorrectVector()
        {
            // Arrange & Act
            var vector = new Vector3I(-5, -10, -15);
            var result = +vector;

            // Assert
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-10, result.Y);
            Assert.AreEqual(-15, result.Z);
        }

        [TestMethod]
        public void OperatorNegate_Vector_ReturnsCorrectNegation()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            var result = -vector;

            // Assert
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-10, result.Y);
            Assert.AreEqual(-15, result.Z);
        }

        [TestMethod]
        public void OperatorNegate_NegativeVector_ReturnsCorrectNegation()
        {
            // Arrange & Act
            var vector = new Vector3I(-2, -4, -6);
            var result = -vector;

            // Assert
            Assert.AreEqual(2, result.X);
            Assert.AreEqual(4, result.Y);
            Assert.AreEqual(6, result.Z);
        }

        [TestMethod]
        public void OperatorNegate_ZeroVector_ReturnsZero()
        {
            // Arrange & Act
            var vector = Vector3I.Zero;
            var result = -vector;

            // Assert
            Assert.IsTrue(result.IsZero);
        }

        [TestMethod]
        public void ToString_Method_DefaultFormat_ReturnsCorrectString()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            string result = vector.ToString();

            // Assert
            Assert.AreEqual("X:5 Y:10 Z:15", result);
        }

        [TestMethod]
        public void ToString_Method_NegativeValues_ReturnsCorrectString()
        {
            // Arrange & Act
            var vector = new Vector3I(-5, -10, 15);
            string result = vector.ToString();

            // Assert
            Assert.AreEqual("X:-5 Y:-10 Z:15", result);
        }

        [TestMethod]
        public void ToString_Method_CustomFormat_ReturnsCorrectString()
        {
            // Arrange & Act
            int x = 5;
            int y = 10;
            int z = 15;
            var vector = new Vector3I(x, y, z);
            var culture = CultureInfo.InvariantCulture;

            // Assert
            string result = vector.ToString();
            Assert.AreEqual($"X:{x} Y:{y} Z:{z}", result);
            result = vector.ToString("F2");
            Assert.AreEqual($"X:{x:F2} Y:{y:F2} Z:{z:F2}", result);

            result = vector.ToString(culture);
            Assert.AreEqual($"X:{x.ToString(culture)} Y:{y.ToString(culture)} Z:{z.ToString(culture)}", result);
            result = vector.ToString("F2", culture);
            Assert.AreEqual($"X:{x.ToString("F2", culture)} Y:{y.ToString("F2", culture)} Z:{z.ToString("F2", culture)}", result);
        }

        [TestMethod]
        public void ToString_Method_CustomFormatWithNegative_ReturnsCorrectString()
        {
            // Arrange & Act
            int x = -5;
            int y = -10;
            int z = -15;
            var vector = new Vector3I(x, y, z);
            var culture = CultureInfo.InvariantCulture;

            // Assert
            string result = vector.ToString();
            Assert.AreEqual($"X:{x} Y:{y} Z:{z}", result);
            result = vector.ToString("F2");
            Assert.AreEqual($"X:{x:F2} Y:{y:F2} Z:{z:F2}", result);

            result = vector.ToString(culture);
            Assert.AreEqual($"X:{x.ToString(culture)} Y:{y.ToString(culture)} Z:{z.ToString(culture)}", result);
            result = vector.ToString("F2", culture);
            Assert.AreEqual($"X:{x.ToString("F2", culture)} Y:{y.ToString("F2", culture)} Z:{z.ToString("F2", culture)}", result);
        }

        [TestMethod]
        public void GetHashCode_ReturnsConsistentHash()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            int hash = vector.GetHashCode();

            // Assert: two identical vectors should have the same hash code
            var anotherVector = new Vector3I(5, 10, 15);
            Assert.AreEqual(hash, anotherVector.GetHashCode());
        }

        [TestMethod]
        public void Equals_RefComparison_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector1 = new Vector3I(5, 10, 15);
            var vector2 = new Vector3I(5, 10, 15);

            bool result = vector1.Equals(ref vector2);

            // Assert
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void Equals_DifferentVectors_ReturnsFalse()
        {
            // Arrange & Act
            var vector1 = new Vector3I(5, 10, 15);
            var vector2 = new Vector3I(7, 8, 9);

            bool result = vector1.Equals(ref vector2);

            // Assert
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void Equals_ObjectComparison_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector1 = new Vector3I(5, 10, 15);
            var vector2 = new Vector3I(5, 10, 15);

            // Assert
            Assert.IsTrue(vector1.Equals(vector2));
            Assert.IsTrue(vector1 == vector2);
            Assert.IsFalse(vector1 != vector2);
        }

        [TestMethod]
        public void Equals_DifferentVectors_ObjectComparison_ReturnsFalse()
        {
            // Arrange & Act
            var vector1 = new Vector3I(5, 10, 15);
            var vector2 = new Vector3I(7, 8, 9);

            // Assert
            Assert.IsFalse(vector1.Equals(vector2));
            Assert.IsFalse(vector1 == vector2);
            Assert.IsTrue(vector1 != vector2);
        }

        [TestMethod]
        public void Equals_NullObject_ReturnsFalse()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            bool result = vector.Equals(null);

            // Assert
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void Equals_NotVector_Type_ReturnsFalse()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            bool result = vector.Equals("not a vector");

            // Assert
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void GetDescription_Method_WithDifferentValues_ReturnsExpectedString()
        {
            // Arrange & Act
            var vector = new Vector3I(-10, -20, -30);

            // Assert: GetDescription uses semicolon separator with no decimals
            string description = vector.GetDescription();
            Assert.AreEqual("X:-10; Y:-20; Z:-30", description);
        }

        [TestMethod]
        public void GetDescription_Method_WithPositiveValues_ReturnsExpectedString()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);

            // Assert: GetDescription uses semicolon separator with no decimals
            string description = vector.GetDescription();
            Assert.AreEqual("X:5; Y:10; Z:15", description);
        }

        [TestMethod]
        public void ToArray_Method_ReturnsCorrectArray()
        {
            // Arrange & Act
            var vector = new Vector3I(5, 10, 15);
            int[] result = vector.ToArray();

            // Assert
            Assert.HasCount(3, result);
            Assert.AreEqual(5, result[0]);
            Assert.AreEqual(10, result[1]);
            Assert.AreEqual(15, result[2]);
        }

        [TestMethod]
        public void ToArray_Method_AllNegativeValues_ReturnsCorrectArray()
        {
            // Arrange & Act
            var vector = new Vector3I(-5, -10, -15);
            int[] result = vector.ToArray();

            // Assert
            Assert.HasCount(3, result);
            Assert.AreEqual(-5, result[0]);
            Assert.AreEqual(-10, result[1]);
            Assert.AreEqual(-15, result[2]);
        }
    }
}
