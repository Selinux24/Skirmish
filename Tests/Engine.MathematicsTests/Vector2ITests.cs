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
    public class Vector2ITests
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
            var vector1 = new Vector2I(5);
            var vector2 = new Vector2I(10);

            // Assert
            Assert.AreEqual(5, vector1.X);
            Assert.AreEqual(5, vector1.Y);
            Assert.AreEqual(10, vector2.X);
            Assert.AreEqual(10, vector2.Y);
        }

        [TestMethod]
        public void ConstructorTwoValues_ValidInputs()
        {
            // Arrange & Act
            var x = 7;
            var y = -3;
            var vector = new Vector2I(x, y);

            // Assert
            Assert.AreEqual(7, vector.X);
            Assert.AreEqual(-3, vector.Y);
        }

        [TestMethod]
        public void ConstructorArray_ValidInputs()
        {
            // Arrange & Act
            int[] values = [15, -8];
            var vector = new Vector2I(values);

            // Assert
            Assert.AreEqual(15, vector.X);
            Assert.AreEqual(-8, vector.Y);
        }

        [TestMethod]
        public void ConstructorArray_NullInput_ThrowsException()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new Vector2I(null));
        }

        [TestMethod]
        public void ConstructorArray_InvalidLength_OneElement_ThrowsException()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Vector2I([5]));
        }

        [TestMethod]
        public void ConstructorArray_InvalidLength_ThreeElements_ThrowsException()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Vector2I([5, 6, 7]));
        }

        [TestMethod]
        public void StaticProperties_SizeInBytes_IsCorrect()
        {
            // Assert
            Assert.AreEqual(8, Vector2I.SizeInBytes);
        }

        [TestMethod]
        public void StaticProperties_Zero_VectorIsZeroComponents()
        {
            // Act
            var zero = Vector2I.Zero;

            // Assert
            Assert.AreEqual(0, zero.X);
            Assert.AreEqual(0, zero.Y);
            Assert.IsTrue(zero.IsZero);
        }

        [TestMethod]
        public void StaticProperties_One_VectorIsAllOnes()
        {
            // Act
            var one = Vector2I.One;

            // Assert
            Assert.AreEqual(1, one.X);
            Assert.AreEqual(1, one.Y);
        }

        [TestMethod]
        public void StaticProperties_UnitX_CorrectComponents()
        {
            // Act
            var unitX = Vector2I.UnitX;

            // Assert
            Assert.AreEqual(1, unitX.X);
            Assert.AreEqual(0, unitX.Y);
        }

        [TestMethod]
        public void StaticProperties_UnitY_CorrectComponents()
        {
            // Act
            var unitY = Vector2I.UnitY;

            // Assert
            Assert.AreEqual(0, unitY.X);
            Assert.AreEqual(1, unitY.Y);
        }

        [TestMethod]
        public void IsZero_Property_ReturnsCorrectValue()
        {
            // Arrange & Act
            var zero = new Vector2I(0, 0);
            var one = new Vector2I(1, 0);
            var two = new Vector2I(0, 1);

            // Assert
            Assert.IsTrue(zero.IsZero);
            Assert.IsFalse(one.IsZero);
            Assert.IsFalse(two.IsZero);
        }

        [TestMethod]
        public void IsZero_Property_WithNegativeComponents_ReturnsCorrectValue()
        {
            // Arrange & Act
            var zero = new Vector2I(-5, -3);

            // Assert
            Assert.IsFalse(zero.IsZero);
        }

        [TestMethod]
        public void IsZero_Property_OneXOneY_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector = new Vector2I(0, 1);

            // Assert
            Assert.IsFalse(vector.IsZero);
        }

        [TestMethod]
        public void IsZero_Property_NonZeroComponents_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector = new Vector2I(-7, -42);

            // Assert
            Assert.IsFalse(vector.IsZero);
        }

        [TestMethod]
        public void IndexProperty_GetXComponent_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector = new Vector2I(10, 20);
            int xValue;

            // Assert - Verify access is valid
            xValue = vector[0];
            Assert.AreEqual(10, xValue);
        }

        [TestMethod]
        public void IndexProperty_GetYComponent_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector = new Vector2I(30, 40);
            int yValue;

            // Assert - Verify access is valid
            yValue = vector[1];
            Assert.AreEqual(40, yValue);
        }

        [TestMethod]
        public void IndexProperty_GetInvalidIndex_ThrowsArgumentOutOfRangeException()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 6);
            try
            {
                _ = vector[-1];
                Assert.Fail("Should have thrown ArgumentOutOfRangeException");
            }
            catch (ArgumentOutOfRangeException)
            {
                // Expected
            }

            try
            {
                _ = vector[2];
                Assert.Fail("Should have thrown ArgumentOutOfRangeException");
            }
            catch (ArgumentOutOfRangeException)
            {
                // Expected
            }
        }

        [TestMethod]
        public void SetXComponent_ValidInput()
        {
            // Arrange & Act
            var vector = new Vector2I(10, 20);
            int newValue = 99;

            // Assert - Verify initial values
            Assert.AreEqual(10, vector.X);
            Assert.AreEqual(20, vector.Y);

            // Modify X component
            vector[0] = newValue;

            // Assert - Verify new value
            Assert.AreEqual(newValue, vector.X);
            Assert.AreEqual(20, vector.Y);
        }

        [TestMethod]
        public void SetYComponent_ValidInput()
        {
            // Arrange & Act
            var vector = new Vector2I(10, 20);
            int newValue = -5;

            // Assert - Verify initial values
            Assert.AreEqual(10, vector.X);
            Assert.AreEqual(20, vector.Y);

            // Modify Y component
            vector[1] = newValue;

            // Assert - Verify new value
            Assert.AreEqual(10, vector.X);
            Assert.AreEqual(newValue, vector.Y);
        }

        [TestMethod]
        public void SetXComponent_InvalidIndex_ThrowsArgumentOutOfRangeException()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 6);
            try
            {
                vector[-1] = 99;
                Assert.Fail("Should have thrown ArgumentOutOfRangeException");
            }
            catch (ArgumentOutOfRangeException)
            {
                // Expected
            }

            try
            {
                vector[2] = 99;
                Assert.Fail("Should have thrown ArgumentOutOfRangeException");
            }
            catch (ArgumentOutOfRangeException)
            {
                // Expected
            }
        }

        [TestMethod]
        public void SetYComponent_InvalidIndex_ThrowsArgumentOutOfRangeException()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 6);
            try
            {
                vector[10] = 99;
                Assert.Fail("Should have thrown ArgumentOutOfRangeException");
            }
            catch (ArgumentOutOfRangeException)
            {
                // Expected
            }

            try
            {
                vector[-2] = 99;
                Assert.Fail("Should have thrown ArgumentOutOfRangeException");
            }
            catch (ArgumentOutOfRangeException)
            {
                // Expected
            }
        }

        [TestMethod]
        public void IndexProperty_GetNegativeValue_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector = new Vector2I(-10, -20);
            int xValue;

            // Assert - Verify access is valid with negative values
            xValue = vector[0];
            Assert.AreEqual(-10, xValue);
        }

        [TestMethod]
        public void IndexProperty_SetNegativeXComponent_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 6);
            int newValue = -99;

            // Assert - Verify initial values
            Assert.AreEqual(5, vector.X);
            Assert.AreEqual(6, vector.Y);

            // Modify X component with negative value
            vector[0] = newValue;

            // Assert - Verify new value
            Assert.AreEqual(newValue, vector.X);
            Assert.AreEqual(6, vector.Y);
        }

        [TestMethod]
        public void IndexProperty_SetNegativeYComponent_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector = new Vector2I(-5, 6);
            int newValue = -99;

            // Assert - Verify initial values
            Assert.AreEqual(-5, vector.X);
            Assert.AreEqual(6, vector.Y);

            // Modify Y component with negative value
            vector[1] = newValue;

            // Assert - Verify new value
            Assert.AreEqual(-5, vector.X);
            Assert.AreEqual(newValue, vector.Y);
        }

        [TestMethod]
        public void ConstructorSingleValue_WithNegativeNumber_ValidInput()
        {
            // Arrange & Act
            var vector = new Vector2I(-42);

            // Assert
            Assert.AreEqual(-42, vector.X);
            Assert.AreEqual(-42, vector.Y);
        }

        [TestMethod]
        public void ToArray_ReturnsCorrectComponents()
        {
            // Arrange & Act
            var vector = new Vector2I(15, -8);
            int[] result = vector.ToArray();

            // Assert
            Assert.HasCount(2, result);
            Assert.AreEqual(15, result[0]);
            Assert.AreEqual(-8, result[1]);
        }

        [TestMethod]
        public void ToArray_ReturnsCorrectComponents_ZeroVector()
        {
            // Arrange & Act
            var vector = Vector2I.Zero;
            int[] result = vector.ToArray();

            // Assert
            Assert.HasCount(2, result);
            Assert.AreEqual(0, result[0]);
            Assert.AreEqual(0, result[1]);
        }

        [TestMethod]
        public void StaticAdd_TwoVectors_ReturnsCorrectSum()
        {
            // Arrange & Act
            var left = new Vector2I(3, 4);
            var right = new Vector2I(5, -6);

            // Assert
            var result = left + right;
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(-2, result.Y);

            result = Vector2I.Add(left, right);
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(-2, result.Y);

            Vector2I.Add(ref left, ref right, out result);
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(-2, result.Y);
        }

        [TestMethod]
        public void StaticAdd_VectorAndScalar_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 10);
            int scalar = 3;

            var result = vector + scalar;
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(13, result.Y);

            result = Vector2I.Add(vector, scalar);
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(13, result.Y);

            Vector2I.Add(ref vector, scalar, out result);
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(13, result.Y);
        }

        [TestMethod]
        public void StaticAdd_ScalarAndVector_ReturnsCorrectResult()
        {
            // Arrange & Act
            int scalar = 2;
            var vector = new Vector2I(7, -4);

            // Assert
            var result = scalar + vector;
            Assert.AreEqual(9, result.X);
            Assert.AreEqual(-2, result.Y);
        }

        [TestMethod]
        public void StaticSubtract_TwoVectors_ReturnsCorrectDifference()
        {
            // Arrange & Act
            var left = new Vector2I(10, -5);
            var right = new Vector2I(3, 7);

            var result = left - right;
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(-12, result.Y);

            result = Vector2I.Subtract(left, right);
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(-12, result.Y);

            Vector2I.Subtract(ref left, ref right, out result);
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(-12, result.Y);
        }

        [TestMethod]
        public void StaticSubtract_VectorAndScalar_ReturnsCorrectDifference()
        {
            // Arrange & Act
            var vector = new Vector2I(8, 4);
            int scalar = 3;

            var result = vector - scalar;
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(1, result.Y);

            result = Vector2I.Subtract(vector, scalar);
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(1, result.Y);

            Vector2I.Subtract(ref vector, scalar, out result);
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(1, result.Y);
        }

        [TestMethod]
        public void StaticSubtract_ScalarAndVector_ReturnsCorrectDifference()
        {
            // Arrange & Act
            int scalar = 2;
            var vector = new Vector2I(-5, -3);

            // Assert: scalar (2) - vector (-5, -3) = [7, 5]
            var result = scalar - vector;
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(5, result.Y);

            result = Vector2I.Subtract(scalar, vector);
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(5, result.Y);

            Vector2I.Subtract(scalar, ref vector, out result);
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(5, result.Y);
        }

        [TestMethod]
        public void StaticNegate_Vector_ReturnsCorrectNegative()
        {
            // Arrange & Act
            var vector = new Vector2I(-8, 3);

            // Assert: -(-8, 3) = (8, -3)
            var result = Vector2I.Negate(vector);
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(-3, result.Y);

            Vector2I.Negate(ref vector, out result);
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(-3, result.Y);
        }

        [TestMethod]
        public void StaticNegate_ZeroVector_ReturnsZero()
        {
            // Arrange & Act
            var vector = Vector2I.Zero;

            // Assert: -0 = 0
            var result = Vector2I.Negate(vector);
            Assert.AreEqual(0, result.X);
            Assert.AreEqual(0, result.Y);

            Vector2I.Negate(ref vector, out result);
            Assert.AreEqual(0, result.X);
            Assert.AreEqual(0, result.Y);
        }

        [TestMethod]
        public void StaticAbs_Vector_ReturnsAbsoluteValues()
        {
            // Arrange & Act
            var vector = new Vector2I(-5, -8);

            // Assert: abs(-5) = 5, abs(-8) = 8
            var result = Vector2I.Abs(vector);
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(8, result.Y);

            Vector2I.Abs(ref vector, out result);
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(8, result.Y);
        }

        [TestMethod]
        public void StaticAbs_VectorWithPositiveValues_ReturnsUnchanged()
        {
            // Arrange & Act
            var vector = new Vector2I(3, 7);

            // Assert: abs(3) = 3, abs(7) = 7 (unchanged)
            var result = Vector2I.Abs(vector);
            Assert.AreEqual(3, result.X);
            Assert.AreEqual(7, result.Y);

            Vector2I.Abs(ref vector, out result);
            Assert.AreEqual(3, result.X);
            Assert.AreEqual(7, result.Y);
        }

        [TestMethod]
        public void StaticAbs_ZeroVector_ReturnsZero()
        {
            // Arrange & Act
            var vector = Vector2I.Zero;

            // Assert: abs(0) = 0
            var result = Vector2I.Abs(vector);
            Assert.AreEqual(0, result.X);
            Assert.AreEqual(0, result.Y);

            Vector2I.Abs(ref vector, out result);
            Assert.AreEqual(0, result.X);
            Assert.AreEqual(0, result.Y);
        }

        [TestMethod]
        public void StaticMax_TwoVectors_ReturnsComponentWiseMaximum()
        {
            // Arrange & Act
            var left = new Vector2I(-3, 5);
            var right = new Vector2I(7, -2);

            // Assert: max(-3, 7) = 7, max(5, -2) = 5
            var result = Vector2I.Max(left, right);
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(5, result.Y);

            Vector2I.Max(ref left, ref right, out result);
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(5, result.Y);
        }

        [TestMethod]
        public void StaticMax_WhenVectorsAreEqual_ReturnsSameVector()
        {
            // Arrange & Act
            var left = new Vector2I(3, 4);
            var right = new Vector2I(3, 4);

            // Assert: max(3, 3) = 3, max(4, 4) = 4
            var result = Vector2I.Max(left, right);
            Assert.AreEqual(3, result.X);
            Assert.AreEqual(4, result.Y);

            Vector2I.Max(ref left, ref right, out result);
            Assert.AreEqual(3, result.X);
            Assert.AreEqual(4, result.Y);
        }

        [TestMethod]
        public void StaticMax_WhenLeftHasZeroComponents_ReturnsCorrectResult()
        {
            // Arrange & Act
            var left = Vector2I.Zero;
            var right = new Vector2I(-5, -3);

            // Assert: max(0, -5) = 0 (positive), max(0, -3) = 0 (positive)
            var result = Vector2I.Max(left, right);
            Assert.AreEqual(0, result.X);
            Assert.AreEqual(0, result.Y);

            Vector2I.Max(ref left, ref right, out result);
            Assert.AreEqual(0, result.X);
            Assert.AreEqual(0, result.Y);
        }

        [TestMethod]
        public void StaticMin_WhenVectorsAreEqual_ReturnsSameVector()
        {
            // Arrange & Act
            var left = new Vector2I(-3, 4);
            var right = new Vector2I(-3, 4);

            // Assert: min(-3, -3) = -3, min(4, 4) = 4
            var result = Vector2I.Min(left, right);
            Assert.AreEqual(-3, result.X);
            Assert.AreEqual(4, result.Y);

            Vector2I.Min(ref left, ref right, out result);
            Assert.AreEqual(-3, result.X);
            Assert.AreEqual(4, result.Y);
        }

        [TestMethod]
        public void StaticMin_WhenRightHasZeroComponents_ReturnsCorrectResult()
        {
            // Arrange & Act
            var left = new Vector2I(-5, -3);
            var right = Vector2I.Zero;

            // Assert: min(-5, 0) = -5 (negative), min(-3, 0) = -3 (negative)
            var result = Vector2I.Min(left, right);
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-3, result.Y);

            Vector2I.Min(ref left, ref right, out result);
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-3, result.Y);
        }

        [TestMethod]
        public void StaticSubtract_WithMaxAndMinValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var left = new Vector2I(int.MaxValue, int.MinValue);
            var right = new Vector2I(10, -5);

            // Assert: (maxValue-10, minValue+5)
            var result = left - right;
            Assert.AreEqual(int.MaxValue - 10, result.X);
            Assert.AreEqual(int.MinValue + 5, result.Y);

            result = Vector2I.Subtract(left, right);
            Assert.AreEqual(int.MaxValue - 10, result.X);
            Assert.AreEqual(int.MinValue + 5, result.Y);

            Vector2I.Subtract(ref left, ref right, out result);
            Assert.AreEqual(int.MaxValue - 10, result.X);
            Assert.AreEqual(int.MinValue + 5, result.Y);
        }

        [TestMethod]
        public void StaticSubtract_VectorAndMaxScalar_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(100, 200);
            int scalar = int.MaxValue;

            // Assert: (100-maxValue, 200-maxValue)
            var result = vector - scalar;
            Assert.AreEqual(100 - scalar, result.X);
            Assert.AreEqual(200 - scalar, result.Y);

            result = Vector2I.Subtract(vector, scalar);
            Assert.AreEqual(100 - scalar, result.X);
            Assert.AreEqual(200 - scalar, result.Y);

            Vector2I.Subtract(ref vector, scalar, out result);
            Assert.AreEqual(100 - scalar, result.X);
            Assert.AreEqual(200 - scalar, result.Y);
        }

        [TestMethod]
        public void StaticMin_TwoVectors_ReturnsComponentWiseMinimum()
        {
            // Arrange & Act
            var left = new Vector2I(-3, 8);
            var right = new Vector2I(1, -4);

            // Assert: min(-3, 1) = -3, min(8, -4) = -4
            var result = Vector2I.Min(left, right);
            Assert.AreEqual(-3, result.X);
            Assert.AreEqual(-4, result.Y);

            Vector2I.Min(ref left, ref right, out result);
            Assert.AreEqual(-3, result.X);
            Assert.AreEqual(-4, result.Y);
        }

        [TestMethod]
        public void UnaryPlusOperator_ReturnsUnchangedVector()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 10);
            var result = +vector;

            // Assert: +v = v (identity operation)
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(10, result.Y);
        }

        [TestMethod]
        public void UnaryMinusOperator_ReturnsNegatedVector()
        {
            // Arrange & Act
            var vector = new Vector2I(-3, 7);
            var result = -vector;

            // Assert: -v = (-5, -10)
            Assert.AreEqual(3, result.X);
            Assert.AreEqual(-7, result.Y);
        }

        [TestMethod]
        public void UnaryMinusOperator_WithNegativeComponents_ReturnsCorrectNegation()
        {
            // Arrange & Act
            var vector = new Vector2I(-5, -10);
            var result = -vector;

            // Assert: negation of (-5, -10) is (5, 10)
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(10, result.Y);
        }

        [TestMethod]
        public void BinaryPlusOperator_TwoVectors_ReturnsCorrectSum()
        {
            // Arrange & Act
            var left = new Vector2I(5, 10);
            var right = new Vector2I(3, -4);

            // Assert: (5+3, 10-4) = (8, 6)
            var result = left + right;
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(6, result.Y);

            result = Vector2I.Add(left, right);
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(6, result.Y);

            Vector2I.Add(ref left, ref right, out result);
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(6, result.Y);
        }

        [TestMethod]
        public void BinaryPlusOperator_VectorAndScalar_WithLargeValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(100, -500);
            int scalar = 5;

            // Assert: (100+5, -500+5)
            var result = vector + scalar;
            Assert.AreEqual(105, result.X);
            Assert.AreEqual(-495, result.Y);

            result = Vector2I.Add(vector, scalar);
            Assert.AreEqual(105, result.X);
            Assert.AreEqual(-495, result.Y);

            Vector2I.Add(ref vector, scalar, out result);
            Assert.AreEqual(105, result.X);
            Assert.AreEqual(-495, result.Y);
        }

        [TestMethod]
        public void BinaryPlusOperator_VectorAndScalar_MixedSigns_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(100, -500);
            int scalar = 7;

            // Assert: (100+7, -500+7)
            var result = vector + scalar;
            Assert.AreEqual(107, result.X);
            Assert.AreEqual(-493, result.Y);

            result = Vector2I.Add(vector, scalar);
            Assert.AreEqual(107, result.X);
            Assert.AreEqual(-493, result.Y);

            Vector2I.Add(ref vector, scalar, out result);
            Assert.AreEqual(107, result.X);
            Assert.AreEqual(-493, result.Y);
        }

        [TestMethod]
        public void BinaryPlusOperator_VectorAndScalar_NegativeValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(-100, -500);
            int scalar = 7;

            // Assert: (-100+7, -500+7)
            var result = vector + scalar;
            Assert.AreEqual(-93, result.X);
            Assert.AreEqual(-493, result.Y);

            result = Vector2I.Add(vector, scalar);
            Assert.AreEqual(-93, result.X);
            Assert.AreEqual(-493, result.Y);

            Vector2I.Add(ref vector, scalar, out result);
            Assert.AreEqual(-93, result.X);
            Assert.AreEqual(-493, result.Y);
        }

        [TestMethod]
        public void BinaryPlusOperator_VectorAndScalar_AllNegativeValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(-10, -20);
            int scalar = 5;

            // Assert: (-10+5, -20+5) = (-5, -15)
            var result = vector + scalar;
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-15, result.Y);

            result = Vector2I.Add(vector, scalar);
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-15, result.Y);

            Vector2I.Add(ref vector, scalar, out result);
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-15, result.Y);
        }

        [TestMethod]
        public void BinaryPlusOperator_VectorAndScalar_AllPositiveValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(10, 20);
            int scalar = 5;

            // Assert: (10+5, 20+5) = (15, 25)
            var result = vector + scalar;
            Assert.AreEqual(15, result.X);
            Assert.AreEqual(25, result.Y);

            result = Vector2I.Add(vector, scalar);
            Assert.AreEqual(15, result.X);
            Assert.AreEqual(25, result.Y);

            Vector2I.Add(ref vector, scalar, out result);
            Assert.AreEqual(15, result.X);
            Assert.AreEqual(25, result.Y);
        }

        [TestMethod]
        public void BinaryPlusOperator_VectorAndScalar_WithZeroValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(0, 0);
            int scalar = 7;

            // Assert: (0+7, 0+7) = (7, 7)
            var result = vector + scalar;
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(7, result.Y);

            result = Vector2I.Add(vector, scalar);
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(7, result.Y);

            Vector2I.Add(ref vector, scalar, out result);
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(7, result.Y);
        }

        [TestMethod]
        public void BinaryPlusOperator_VectorAndScalar_WithMaxMinValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(int.MaxValue / 2, int.MinValue / 2);
            int scalar = 1;

            // Assert: (maxValue/2+1, minValue/2+1)
            var result = vector + scalar;
            Assert.AreEqual(int.MaxValue / 2 + 1, result.X);
            Assert.AreEqual(int.MinValue / 2 + 1, result.Y);

            result = Vector2I.Add(vector, scalar);
            Assert.AreEqual(int.MaxValue / 2 + 1, result.X);
            Assert.AreEqual(int.MinValue / 2 + 1, result.Y);

            Vector2I.Add(ref vector, scalar, out result);
            Assert.AreEqual(int.MaxValue / 2 + 1, result.X);
            Assert.AreEqual(int.MinValue / 2 + 1, result.Y);
        }

        [TestMethod]
        public void BinaryPlusOperator_VectorAndScalar_AllMaxValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(5000, 6000);
            int scalar = 10;

            // Assert: (5000+10, 6000+10) = (5010, 6010)
            var result = vector + scalar;
            Assert.AreEqual(5010, result.X);
            Assert.AreEqual(6010, result.Y);

            result = Vector2I.Add(vector, scalar);
            Assert.AreEqual(5010, result.X);
            Assert.AreEqual(6010, result.Y);

            Vector2I.Add(ref vector, scalar, out result);
            Assert.AreEqual(5010, result.X);
            Assert.AreEqual(6010, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_VectorAndScalar_AllMaxValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(5000, 6000);
            int scalar = -10;

            // Assert: (5000-(-10), 6000-(-10)) = (5010, 6010)
            var result = vector - scalar;
            Assert.AreEqual(5010, result.X);
            Assert.AreEqual(6010, result.Y);

            result = Vector2I.Subtract(vector, scalar);
            Assert.AreEqual(5010, result.X);
            Assert.AreEqual(6010, result.Y);

            Vector2I.Subtract(ref vector, scalar, out result);
            Assert.AreEqual(5010, result.X);
            Assert.AreEqual(6010, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_TwoVectors_ReturnsCorrectDifference()
        {
            // Arrange & Act
            var left = new Vector2I(10, -5);
            var right = new Vector2I(3, 7);

            // Assert: (10-3, -5-7) = (7, -12)
            var result = left - right;
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(-12, result.Y);

            result = Vector2I.Subtract(left, right);
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(-12, result.Y);

            Vector2I.Subtract(ref left, ref right, out result);
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(-12, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_ScalarAndVector_ReturnsCorrectDifference()
        {
            // Arrange & Act
            var vector = new Vector2I(8, 4);
            int scalar = 3;

            // Assert: (8-3, 4-3) = (5, 1)
            var result = vector - scalar;
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(1, result.Y);

            result = Vector2I.Subtract(vector, scalar);
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(1, result.Y);

            Vector2I.Subtract(ref vector, scalar, out result);
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(1, result.Y);
        }

        [TestMethod]
        public void EqualityOperator_TwoSameVectors_ReturnsTrue()
        {
            // Arrange & Act
            var vector1 = new Vector2I(5, 10);
            var vector2 = new Vector2I(5, 10);

            // Assert: two identical vectors should be equal
            Assert.IsTrue(vector1 == vector2);
        }

        [TestMethod]
        public void EqualityOperator_TwoDifferentVectors_ReturnsFalse()
        {
            // Arrange & Act
            var vector1 = new Vector2I(5, 10);
            var vector2 = new Vector2I(3, 7);

            // Assert: two different vectors should not be equal
            Assert.IsFalse(vector1 == vector2);
        }

        [TestMethod]
        public void EqualityOperator_NotEqualOperator_TwoSameVectors_ReturnsFalse()
        {
            // Arrange & Act
            var vector1 = new Vector2I(5, 10);
            var vector2 = new Vector2I(5, 10);

            // Assert: two identical vectors should not be unequal
            Assert.IsFalse(vector1 != vector2);
        }

        [TestMethod]
        public void EqualityOperator_NotEqualOperator_TwoDifferentVectors_ReturnsTrue()
        {
            // Arrange & Act
            var vector1 = new Vector2I(5, 10);
            var vector2 = new Vector2I(3, 7);

            // Assert: two different vectors should be unequal
            Assert.IsTrue(vector1 != vector2);
        }

        [TestMethod]
        public void BinaryPlusOperator_VectorAndScalar_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 10);
            int scalar = 3;

            // Assert: (5+3, 10+3) = (8, 13)
            var result = vector + scalar;
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(13, result.Y);

            result = Vector2I.Add(vector, scalar);
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(13, result.Y);

            Vector2I.Add(ref vector, scalar, out result);
            Assert.AreEqual(8, result.X);
            Assert.AreEqual(13, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_VectorAndScalar_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 10);
            int scalar = 3;

            // Assert: (5-3, 10-3) = (2, 7)
            var result = vector - scalar;
            Assert.AreEqual(2, result.X);
            Assert.AreEqual(7, result.Y);

            result = Vector2I.Subtract(vector, scalar);
            Assert.AreEqual(2, result.X);
            Assert.AreEqual(7, result.Y);

            Vector2I.Subtract(ref vector, scalar, out result);
            Assert.AreEqual(2, result.X);
            Assert.AreEqual(7, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_VectorAndScalar_NegativeValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(-5, -10);
            int scalar = 3;

            // Assert: (-5-3, -10-3) = (-8, -13)
            var result = vector - scalar;
            Assert.AreEqual(-8, result.X);
            Assert.AreEqual(-13, result.Y);

            result = Vector2I.Subtract(vector, scalar);
            Assert.AreEqual(-8, result.X);
            Assert.AreEqual(-13, result.Y);

            Vector2I.Subtract(ref vector, scalar, out result);
            Assert.AreEqual(-8, result.X);
            Assert.AreEqual(-13, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_RefVectorAndScalar_NegativeValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(-5, -10);
            int scalar = 3;

            // Assert: (-5-3, -10-3) = (-8, -13)
            Vector2I.Subtract(ref vector, scalar, out var resultRef);
            Assert.AreEqual(-8, resultRef.X);
            Assert.AreEqual(-13, resultRef.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_RefVectorAndScalar_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 10);
            int scalar = 7;

            // Assert: (5-7, 10-7) = (-2, 3)
            Vector2I.Subtract(ref vector, scalar, out var resultRef);
            Assert.AreEqual(-2, resultRef.X);
            Assert.AreEqual(3, resultRef.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_ScalarAndVector_NegativeValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            int scalar = -5;
            var vector = new Vector2I(10, 20);

            // Assert: (-5-10, -5-20) = (-15, -25)
            var result = scalar - vector;
            Assert.AreEqual(-15, result.X);
            Assert.AreEqual(-25, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_RefScalarAndVector_NegativeValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            int scalar = 7;
            var vectorRef = new Vector2I(3, -8);

            // Assert: (7-3, 7-(-8)) = (4, 15)
            Vector2I.Subtract(scalar, ref vectorRef, out var resultRef);
            Assert.AreEqual(4, resultRef.X);
            Assert.AreEqual(15, resultRef.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_RefScalarAndVector_ReturnsCorrectResult()
        {
            // Arrange & Act
            int scalar = 7;
            var vectorRef = new Vector2I(3, 8);

            // Assert: (7-3, 7-8) = (4, -1)
            Vector2I.Subtract(scalar, ref vectorRef, out var resultRef);
            Assert.AreEqual(4, resultRef.X);
            Assert.AreEqual(-1, resultRef.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_VectorAndScalar_WithZeroValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(0, 0);
            int scalar = 7;

            // Assert: (0-7, 0-7) = (-7, -7)
            var result = vector - scalar;
            Assert.AreEqual(-7, result.X);
            Assert.AreEqual(-7, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_VectorAndScalar_WithNegativeValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(0, 0);
            int scalar = -7;

            // Assert: (0-(-7), 0-(-7)) = (7, 7)
            var result = vector - scalar;
            Assert.AreEqual(7, result.X);
            Assert.AreEqual(7, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_RefVectorAndScalar_WithZeroValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector = new Vector2I(0, 0);
            int scalar = 5;

            // Assert: (0-5, 0-5) = (-5, -5)
            Vector2I.Subtract(ref vector, scalar, out var resultRef);
            Assert.AreEqual(-5, resultRef.X);
            Assert.AreEqual(-5, resultRef.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_ScalarAndVector_PositiveValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            int scalar = 10;
            var vector = new Vector2I(5, 15);

            // Assert: (10-5, 10-15) = (5, -5)
            var result = scalar - vector;
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(-5, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_TwoVectors_WithExtremeValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var left = new Vector2I(int.MaxValue, int.MinValue);
            var right = new Vector2I(100, -50);

            // Assert: (maxValue-100, minValue+50)
            var result = left - right;
            Assert.AreEqual(int.MaxValue - 100, result.X);
            Assert.AreEqual(int.MinValue + 50, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_TwoVectors_Equal_ReturnsZeroVector()
        {
            // Arrange & Act
            var left = new Vector2I(5, 10);
            var right = new Vector2I(5, 10);

            // Assert: (5-5, 10-10) = (0, 0)
            var result = left - right;
            Assert.AreEqual(0, result.X);
            Assert.AreEqual(0, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_TwoVectors_NegativeValues_ReturnsCorrectResult()
        {
            // Arrange & Act
            var left = new Vector2I(-10, -20);
            var right = new Vector2I(-5, -8);

            // Assert: (-10-(-5), -20-(-8)) = (-5, -12)
            var result = left - right;
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-12, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_TwoVectors_MixedSigns_ReturnsCorrectResult()
        {
            // Arrange & Act
            var left = new Vector2I(10, -5);
            var right = new Vector2I(-8, 3);

            // Assert: (10-(-8), -5-3) = (18, -8)
            var result = left - right;
            Assert.AreEqual(18, result.X);
            Assert.AreEqual(-8, result.Y);
        }

        [TestMethod]
        public void BinaryMinusOperator_TwoVectors_WithZeroComponents_ReturnsCorrectResult()
        {
            // Arrange & Act
            var left = new Vector2I(0, 5);
            var right = new Vector2I(-3, 0);

            // Assert: (0-(-3), 5-0) = (3, 5)
            var result = left - right;
            Assert.AreEqual(3, result.X);
            Assert.AreEqual(5, result.Y);
        }

        [TestMethod]
        public void EqualsMethod_CompareTwoVectors_ReturnsCorrectValue()
        {
            // Arrange & Act
            var vector1 = new Vector2I(5, 10);
            var vector2 = new Vector2I(3, 7);

            // Assert: two different vectors should not be equal via Equals method
            Assert.IsFalse(vector1.Equals(ref vector2));
            Assert.IsFalse(vector1.Equals(vector2));
        }

        [TestMethod]
        public void EqualsMethod_CompareVectorToObject_ReturnsFalseForNonVector()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 10);

            // Assert: comparing Vector2I to string should return false
            Assert.IsFalse(vector.Equals("not a Vector2I"));
        }

        [TestMethod]
        public void EqualsMethod_CompareVectorToObject_ReturnsFalseForNull()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 10);

            // Assert: comparing Vector2I to null should return false
            Assert.IsFalse(vector.Equals((object)null));
        }

        [TestMethod]
        public void ToString_Method_DefaultFormat_ReturnsExpectedString()
        {
            // Arrange & Act
            var vector = new Vector2I(15, -8);

            // Assert
            string result = vector.ToString();
            Assert.Contains("X:", result);
            Assert.Contains("Y:", result);
            Assert.AreEqual(15, int.Parse(result.Split(' ')[0].Split(':')[1]));
            Assert.AreEqual(-8, int.Parse(result.Split(' ')[1].Split(':')[1]));
        }

        [TestMethod]
        public void ToString_Method_CustomFormat_ReturnsExpectedString()
        {
            // Arrange & Act
            var vector = new Vector2I(3, -7);

            // Assert: Use integer values with custom format (F1 adds one decimal place)
            string result = vector.ToString("F1");
            Assert.AreEqual($"X:{3f:F1} Y:{-7f:F1}", result);
            result = vector.ToString("F1", CultureInfo.CurrentCulture);
            Assert.AreEqual($"X:{3f:F1} Y:{-7f:F1}", result);
        }

        [TestMethod]
        public void ToString_Method_WithFormatProvider_ReturnsExpectedString()
        {
            // Arrange & Act
            var vector = new Vector2I(10, 20);
            CultureInfo invariantCulture = CultureInfo.InvariantCulture;

            // Assert
            string result = vector.ToString(invariantCulture);
            Assert.AreEqual("X:10 Y:20", result);
        }

        [TestMethod]
        public void GetDescription_Method_ReturnsExpectedString()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 3);

            // Assert: GetDescription uses semicolon separator with no decimals
            string description = vector.GetDescription();
            Assert.AreEqual("X:5; Y:3", description);
        }

        [TestMethod]
        public void GetDescription_Method_WithDifferentValues_ReturnsExpectedString()
        {
            // Arrange & Act
            var vector = new Vector2I(-10, -20);

            // Assert: GetDescription uses semicolon separator with no decimals
            string description = vector.GetDescription();
            Assert.AreEqual("X:-10; Y:-20", description);
        }

        [TestMethod]
        public void GetHashCode_ReturnsConsistentHash()
        {
            // Arrange & Act
            var vector = new Vector2I(5, 10);

            // Assert: two identical vectors should have the same hash code
            int hash = vector.GetHashCode();
            var anotherVector = new Vector2I(5, 10);
            Assert.AreEqual(hash, anotherVector.GetHashCode());
        }
    }
}
