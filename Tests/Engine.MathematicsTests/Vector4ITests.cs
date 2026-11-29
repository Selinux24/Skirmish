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
    public class Vector4ITests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        #region Constructors

        [TestMethod]
        public void ConstructorSingleValue_ValidInput()
        {
            // Arrange & Act
            var vector = new Vector4I(5);

            // Assert
            Assert.AreEqual(5, vector.X);
            Assert.AreEqual(5, vector.Y);
            Assert.AreEqual(5, vector.Z);
            Assert.AreEqual(5, vector.W);
        }

        [TestMethod]
        public void ConstructorSingleValue_NegativeInput()
        {
            // Arrange & Act
            var vector = new Vector4I(-10);

            // Assert
            Assert.AreEqual(-10, vector.X);
            Assert.AreEqual(-10, vector.Y);
            Assert.AreEqual(-10, vector.Z);
            Assert.AreEqual(-10, vector.W);
        }

        [TestMethod]
        public void ConstructorSingleValue_ZeroInput()
        {
            // Arrange & Act
            var vector = new Vector4I(0);

            // Assert
            Assert.AreEqual(0, vector.X);
            Assert.AreEqual(0, vector.Y);
            Assert.AreEqual(0, vector.Z);
            Assert.AreEqual(0, vector.W);
        }

        [TestMethod]
        public void ConstructorThreeValues_ValidInputs()
        {
            // Arrange & Act
            var x = 7;
            var y = -3;
            var z = 42;
            var vector = new Vector4I(x, y, z, 5);

            // Assert
            Assert.AreEqual(7, vector.X);
            Assert.AreEqual(-3, vector.Y);
            Assert.AreEqual(42, vector.Z);
            Assert.AreEqual(5, vector.W);
        }

        [TestMethod]
        public void ConstructorFromVector2I()
        {
            // Arrange & Act
            var vector2 = new Vector2I(10, 20);
            int zValue = 30;
            int wValue = 40;
            var vector = new Vector4I(vector2, zValue, wValue);

            // Assert
            Assert.AreEqual(10, vector.X);
            Assert.AreEqual(20, vector.Y);
            Assert.AreEqual(30, vector.Z);
            Assert.AreEqual(40, vector.W);
        }

        [TestMethod]
        public void ConstructorFromVector3I()
        {
            // Arrange & Act
            var vector3 = new Vector3I(10, 20, 30);
            int wValue = 40;
            var vector = new Vector4I(vector3, wValue);

            // Assert
            Assert.AreEqual(10, vector.X);
            Assert.AreEqual(20, vector.Y);
            Assert.AreEqual(30, vector.Z);
            Assert.AreEqual(40, vector.W);
        }

        [TestMethod]
        public void ConstructorFromArray_ValidInputs()
        {
            // Arrange & Act
            int[] values = [5, 10, 15, 20];
            var vector = new Vector4I(values);

            // Assert
            Assert.AreEqual(5, vector.X);
            Assert.AreEqual(10, vector.Y);
            Assert.AreEqual(15, vector.Z);
            Assert.AreEqual(20, vector.W);
        }

        [TestMethod]
        public void ConstructorFromArray_NullInput_ThrowsException()
        {
            // Act & Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new Vector4I(null));
        }

        [TestMethod]
        public void ConstructorFromArray_InvalidLength_OneElement_ThrowsException()
        {
            // Act & Assert
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Vector4I([5]));
        }

        [TestMethod]
        public void ConstructorFromArray_InvalidLength_TwoElements_ThrowsException()
        {
            // Act & Assert
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Vector4I([1, 2]));
        }

        [TestMethod]
        public void ConstructorFromArray_InvalidLength_FiveElements_ThrowsException()
        {
            // Act & Assert
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Vector4I([1, 2, 3, 4, 5]));
        }

        #endregion Constructors

        #region Properties

        [TestMethod]
        public void IsZero_True_WhenAllComponentsAreZero()
        {
            // Arrange & Act
            var vector = new Vector4I(0, 0, 0, 0);

            // Assert
            Assert.IsTrue(vector.IsZero);
        }

        [TestMethod]
        public void IsZero_False_WhenAnyComponentIsNonZero()
        {
            // Arrange & Act
            var vectorX = new Vector4I(1, 0, 0, 0);
            var vectorY = new Vector4I(0, 1, 0, 0);
            var vectorZ = new Vector4I(0, 0, 1, 0);
            var vectorW = new Vector4I(0, 0, 0, 1);

            // Assert
            Assert.IsFalse(vectorX.IsZero);
            Assert.IsFalse(vectorY.IsZero);
            Assert.IsFalse(vectorZ.IsZero);
            Assert.IsFalse(vectorW.IsZero);
        }

        [TestMethod]
        public void IsZero_False_WhenAllComponentsAreNegative()
        {
            // Arrange & Act
            var vector = new Vector4I(-1, -2, -3, -4);

            // Assert
            Assert.IsFalse(vector.IsZero);
        }

        [TestMethod]
        public void IndexGetter_ReturnsX_WhenIndexIsZero()
        {
            // Arrange & Act
            var vector = new Vector4I(10, 20, 30, 40);

            // Assert
            Assert.AreEqual(10, vector[0]);
        }

        [TestMethod]
        public void IndexGetter_ReturnsY_WhenIndexIsOne()
        {
            // Arrange & Act
            var vector = new Vector4I(10, 20, 30, 40);

            // Assert
            Assert.AreEqual(20, vector[1]);
        }

        [TestMethod]
        public void IndexGetter_ReturnsZ_WhenIndexIsTwo()
        {
            // Arrange & Act
            var vector = new Vector4I(10, 20, 30, 40);

            // Assert
            Assert.AreEqual(30, vector[2]);
        }

        [TestMethod]
        public void IndexGetter_ReturnsW_WhenIndexIsThree()
        {
            // Arrange & Act
            var vector = new Vector4I(10, 20, 30, 40);

            // Assert
            Assert.AreEqual(40, vector[3]);
        }

        [TestMethod]
        public void IndexGetter_ThrowsArgumentOutOfRangeException_WhenIndexIsNegative()
        {
            // Act & Assert
            var vector = new Vector4I(10, 20, 30, 40);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => vector[-1]);
        }

        [TestMethod]
        public void IndexGetter_ThrowsArgumentOutOfRangeException_WhenIndexIsFour()
        {
            // Act & Assert
            var vector = new Vector4I(10, 20, 30, 40);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => vector[4]);
        }

        [TestMethod]
        public void IndexSetter_X_WhenIndexIsZero()
        {
            // Arrange & Act
            var vector = new Vector4I(10, 20, 30, 40);
            vector[0] = 99;

            // Assert
            Assert.AreEqual(99, vector.X);
            Assert.AreEqual(20, vector.Y);
            Assert.AreEqual(30, vector.Z);
            Assert.AreEqual(40, vector.W);
        }

        [TestMethod]
        public void IndexSetter_Y_WhenIndexIsOne()
        {
            // Arrange & Act
            var vector = new Vector4I(10, 20, 30, 40);
            vector[1] = 99;

            // Assert
            Assert.AreEqual(10, vector.X);
            Assert.AreEqual(99, vector.Y);
            Assert.AreEqual(30, vector.Z);
            Assert.AreEqual(40, vector.W);
        }

        [TestMethod]
        public void IndexSetter_Z_WhenIndexIsTwo()
        {
            // Arrange & Act
            var vector = new Vector4I(10, 20, 30, 40);
            vector[2] = 99;

            // Assert
            Assert.AreEqual(10, vector.X);
            Assert.AreEqual(20, vector.Y);
            Assert.AreEqual(99, vector.Z);
            Assert.AreEqual(40, vector.W);
        }

        [TestMethod]
        public void IndexSetter_W_WhenIndexIsThree()
        {
            // Arrange & Act
            var vector = new Vector4I(10, 20, 30, 40);
            vector[3] = 99;

            // Assert
            Assert.AreEqual(10, vector.X);
            Assert.AreEqual(20, vector.Y);
            Assert.AreEqual(30, vector.Z);
            Assert.AreEqual(99, vector.W);
        }

        [TestMethod]
        public void IndexSetter_ThrowsArgumentOutOfRangeException_WhenIndexIsNegative()
        {
            // Act & Assert
            var vector = new Vector4I(10, 20, 30, 40);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => vector[-1] = 5);
        }

        #endregion Properties

        #region Static Methods and Operators

        [TestMethod]
        public void Negate_ReturnsNegatedVector()
        {
            // Arrange & Act
            var vector = new Vector4I(1, 2, 3, 4);

            // Assert
            var result = Vector4I.Negate(vector);
            Assert.AreEqual(-1, result.X);
            Assert.AreEqual(-2, result.Y);
            Assert.AreEqual(-3, result.Z);
            Assert.AreEqual(-4, result.W);

            Vector4I.Negate(ref vector, out result);
            Assert.AreEqual(-1, result.X);
            Assert.AreEqual(-2, result.Y);
            Assert.AreEqual(-3, result.Z);
            Assert.AreEqual(-4, result.W);
        }

        [TestMethod]
        public void Negate_ZeroVector()
        {
            // Arrange & Act
            var vector = Vector4I.Zero;

            // Assert
            var result = Vector4I.Negate(vector);
            Assert.AreEqual(0, result.X);
            Assert.AreEqual(0, result.Y);
            Assert.AreEqual(0, result.Z);
            Assert.AreEqual(0, result.W);

            Vector4I.Negate(ref vector, out result);
            Assert.AreEqual(0, result.X);
            Assert.AreEqual(0, result.Y);
            Assert.AreEqual(0, result.Z);
            Assert.AreEqual(0, result.W);
        }

        [TestMethod]
        public void Add_TwoVectors_ReturnsSum()
        {
            // Arrange & Act
            var left = new Vector4I(1, 2, 3, 4);
            var right = new Vector4I(5, 6, 7, 8);

            // Assert
            var result = Vector4I.Add(left, right);
            Assert.AreEqual(6, result.X);
            Assert.AreEqual(8, result.Y);
            Assert.AreEqual(10, result.Z);
            Assert.AreEqual(12, result.W);

            Vector4I.Add(ref left, ref right, out result);
            Assert.AreEqual(6, result.X);
            Assert.AreEqual(8, result.Y);
            Assert.AreEqual(10, result.Z);
            Assert.AreEqual(12, result.W);
        }

        [TestMethod]
        public void Add_VectorAndScalar_ReturnsSum()
        {
            // Arrange & Act
            var vector = new Vector4I(1, 2, 3, 4);

            // Assert
            var result = Vector4I.Add(vector, 5);
            Assert.AreEqual(6, result.X);
            Assert.AreEqual(7, result.Y);
            Assert.AreEqual(8, result.Z);
            Assert.AreEqual(9, result.W);

            Vector4I.Add(ref vector, 5, out result);
            Assert.AreEqual(6, result.X);
            Assert.AreEqual(7, result.Y);
            Assert.AreEqual(8, result.Z);
            Assert.AreEqual(9, result.W);
        }

        [TestMethod]
        public void Subtract_TwoVectors_ReturnsDifference()
        {
            // Arrange & Act
            var left = new Vector4I(10, 20, 30, 40);
            var right = new Vector4I(5, 5, 5, 5);

            // Assert
            var result = Vector4I.Subtract(left, right);
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(15, result.Y);
            Assert.AreEqual(25, result.Z);
            Assert.AreEqual(35, result.W);

            Vector4I.Subtract(ref left, ref right, out result);
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(15, result.Y);
            Assert.AreEqual(25, result.Z);
            Assert.AreEqual(35, result.W);
        }

        [TestMethod]
        public void Subtract_VectorAndScalar_ReturnsDifference()
        {
            // Arrange & Act
            var vector = new Vector4I(10, 20, 30, 40);

            // Assert
            var result = Vector4I.Subtract(vector, 5);
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(15, result.Y);
            Assert.AreEqual(25, result.Z);
            Assert.AreEqual(35, result.W);

            Vector4I.Subtract(ref vector, 5, out result);
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(15, result.Y);
            Assert.AreEqual(25, result.Z);
            Assert.AreEqual(35, result.W);
        }

        [TestMethod]
        public void Subtract_ScalarAndVector_ReturnsDifference()
        {
            // Arrange & Act
            var vector = new Vector4I(10, 20, 30, 40);

            // Assert
            var result = Vector4I.Subtract(5, vector);
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-15, result.Y);
            Assert.AreEqual(-25, result.Z);
            Assert.AreEqual(-35, result.W);

            Vector4I.Subtract(5, ref vector, out result);
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-15, result.Y);
            Assert.AreEqual(-25, result.Z);
            Assert.AreEqual(-35, result.W);
        }

        [TestMethod]
        public void Max_TwoVectors_ReturnsMaxComponents()
        {
            // Arrange & Act
            var left = new Vector4I(1, 9, 7, 2);
            var right = new Vector4I(8, 3, 5, 6);

            // Assert
            var result = Vector4I.Max(left, right);
            Assert.AreEqual(8, result.X);  // max(1, 8)
            Assert.AreEqual(9, result.Y);  // max(9, 3)
            Assert.AreEqual(7, result.Z);  // max(7, 5)
            Assert.AreEqual(6, result.W);  // max(2, 6)

            Vector4I.Max(ref left, ref right, out result);
            Assert.AreEqual(8, result.X);  // max(1, 8)
            Assert.AreEqual(9, result.Y);  // max(9, 3)
            Assert.AreEqual(7, result.Z);  // max(7, 5)
            Assert.AreEqual(6, result.W);  // max(2, 6)
        }

        [TestMethod]
        public void Min_TwoVectors_ReturnsMinComponents()
        {
            // Arrange & Act
            var left = new Vector4I(1, 9, 7, 2);
            var right = new Vector4I(8, 3, 5, 6);

            // Assert
            var result = Vector4I.Min(left, right);
            Assert.AreEqual(1, result.X);  // min(1, 8)
            Assert.AreEqual(3, result.Y);  // min(9, 3)
            Assert.AreEqual(5, result.Z);  // min(7, 5)
            Assert.AreEqual(2, result.W);  // min(2, 6)

            Vector4I.Min(ref left, ref right, out result);
            Assert.AreEqual(1, result.X);  // min(1, 8)
            Assert.AreEqual(3, result.Y);  // min(9, 3)
            Assert.AreEqual(5, result.Z);  // min(7, 5)
            Assert.AreEqual(2, result.W);  // min(2, 6)
        }

        [TestMethod]
        public void OperatorPlus_TwoVectors_ReturnsSum()
        {
            // Arrange & Act
            var left = new Vector4I(1, 2, 3, 4);
            var right = new Vector4I(5, 6, 7, 8);
            var result = left + right;

            // Assert
            Assert.AreEqual(6, result.X);
            Assert.AreEqual(8, result.Y);
            Assert.AreEqual(10, result.Z);
            Assert.AreEqual(12, result.W);
        }

        [TestMethod]
        public void OperatorUnaryPlus_Vector_ReturnsSame()
        {
            // Arrange & Act
            var left = new Vector4I(1, 2, 3, 4);
            var result = +left;

            // Assert
            Assert.AreEqual(1, result.X);
            Assert.AreEqual(2, result.Y);
            Assert.AreEqual(3, result.Z);
            Assert.AreEqual(4, result.W);
        }

        [TestMethod]
        public void OperatorPlus_VectorAndScalar_ReturnsSum()
        {
            // Arrange & Act
            var vector = new Vector4I(1, 2, 3, 4);
            var result = vector + 5;

            // Assert
            Assert.AreEqual(6, result.X);
            Assert.AreEqual(7, result.Y);
            Assert.AreEqual(8, result.Z);
            Assert.AreEqual(9, result.W);
        }

        [TestMethod]
        public void OperatorPlus_ScalarAndVector_ReturnsSum()
        {
            // Arrange & Act
            var vector = new Vector4I(1, 2, 3, 4);
            var result = 5 + vector;

            // Assert
            Assert.AreEqual(6, result.X);
            Assert.AreEqual(7, result.Y);
            Assert.AreEqual(8, result.Z);
            Assert.AreEqual(9, result.W);
        }

        [TestMethod]
        public void OperatorMinus_TwoVectors_ReturnsDifference()
        {
            // Arrange & Act
            var left = new Vector4I(10, 20, 30, 40);
            var right = new Vector4I(5, 5, 5, 5);
            var result = left - right;

            // Assert
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(15, result.Y);
            Assert.AreEqual(25, result.Z);
            Assert.AreEqual(35, result.W);
        }

        [TestMethod]
        public void OperatorNegate_Vector_ReturnsNegate()
        {
            // Arrange & Act
            var left = new Vector4I(10, 20, 30, 40);
            var result = -left;

            // Assert
            Assert.AreEqual(-10, result.X);
            Assert.AreEqual(-20, result.Y);
            Assert.AreEqual(-30, result.Z);
            Assert.AreEqual(-40, result.W);
        }

        [TestMethod]
        public void OperatorMinus_VectorAndScalar_ReturnsDifference()
        {
            // Arrange & Act
            var vector = new Vector4I(10, 20, 30, 40);
            var result = vector - 5;

            // Assert
            Assert.AreEqual(5, result.X);
            Assert.AreEqual(15, result.Y);
            Assert.AreEqual(25, result.Z);
            Assert.AreEqual(35, result.W);
        }

        [TestMethod]
        public void OperatorMinus_ScalarAndVector_ReturnsDifference()
        {
            // Arrange & Act
            var vector = new Vector4I(10, 20, 30, 40);
            var result = 5 - vector;

            // Assert
            Assert.AreEqual(-5, result.X);
            Assert.AreEqual(-15, result.Y);
            Assert.AreEqual(-25, result.Z);
            Assert.AreEqual(-35, result.W);
        }

        [TestMethod]
        public void OperatorEquals_TwoEqualVectors_ReturnsTrue()
        {
            // Arrange & Act
            var left = new Vector4I(1, 2, 3, 4);
            var right = new Vector4I(1, 2, 3, 4);
            var result = (left == right);

            // Assert
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void OperatorEquals_TwoDifferentVectors_ReturnsFalse()
        {
            // Arrange & Act
            var left = new Vector4I(1, 2, 3, 4);
            var right = new Vector4I(5, 6, 7, 8);
            var result = (left == right);

            // Assert
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void OperatorNotEquals_TwoDifferentVectors_ReturnsTrue()
        {
            // Arrange & Act
            var left = new Vector4I(1, 2, 3, 4);
            var right = new Vector4I(5, 6, 7, 8);
            var result = (left != right);

            // Assert
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void OperatorNotEquals_TwoEqualVectors_ReturnsFalse()
        {
            // Arrange & Act
            var left = new Vector4I(1, 2, 3, 4);
            var right = new Vector4I(1, 2, 3, 4);
            var result = (left != right);

            // Assert
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void ToString_ReturnsExpectedFormat()
        {
            // Arrange & Act
            int x = 10;
            int y = 20;
            int z = 30;
            int w = 40;
            var vector = new Vector4I(x, y, z, w);
            var culture = CultureInfo.InvariantCulture;

            // Assert - format is "X:{0} Y:{1} Z:{2} W:{3}"
            var result = vector.ToString();
            Assert.AreEqual($"X:{x} Y:{y} Z:{z} W:{w}", result);
            result = vector.ToString("F2");
            Assert.AreEqual($"X:{x:F2} Y:{y:F2} Z:{z:F2} W:{w:F2}", result);
            result = vector.ToString(culture);
            Assert.AreEqual($"X:{x.ToString(culture)} Y:{y.ToString(culture)} Z:{z.ToString(culture)} W:{w.ToString(culture)}", result);
            result = vector.ToString("F2", culture);
            Assert.AreEqual($"X:{x.ToString("F2", culture)} Y:{y.ToString("F2", culture)} Z:{z.ToString("F2", culture)} W:{w.ToString("F2", culture)}", result);
        }

        [TestMethod]
        public void GetHashCode_ReturnsConsistentHash()
        {
            // Arrange & Act
            var vector = new Vector4I(5, 10, 15, 20);
            int hash = vector.GetHashCode();

            // Assert: two identical vectors should have the same hash code
            var anotherVector = new Vector4I(5, 10, 15, 20);
            Assert.AreEqual(hash, anotherVector.GetHashCode());
        }

        [TestMethod]
        public void Equals_RefComparison_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector1 = new Vector4I(5, 10, 15, 20);
            var vector2 = new Vector4I(5, 10, 15, 20);

            bool result = vector1.Equals(ref vector2);

            // Assert
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void Equals_DifferentVectors_ReturnsFalse()
        {
            // Arrange & Act
            var vector1 = new Vector4I(5, 10, 15, 20);
            var vector2 = new Vector4I(7, 8, 9, 10);

            bool result = vector1.Equals(ref vector2);

            // Assert
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void Equals_ObjectComparison_ReturnsCorrectResult()
        {
            // Arrange & Act
            var vector1 = new Vector4I(5, 10, 15, 20);
            var vector2 = new Vector4I(5, 10, 15, 20);

            // Assert
            Assert.IsTrue(vector1.Equals(vector2));
            Assert.IsTrue(vector1 == vector2);
            Assert.IsFalse(vector1 != vector2);
        }

        [TestMethod]
        public void Equals_DifferentVectors_ObjectComparison_ReturnsFalse()
        {
            // Arrange & Act
            var vector1 = new Vector4I(5, 10, 15, 20);
            var vector2 = new Vector4I(7, 8, 9, 10);

            // Assert
            Assert.IsFalse(vector1.Equals(vector2));
            Assert.IsFalse(vector1 == vector2);
            Assert.IsTrue(vector1 != vector2);
        }

        [TestMethod]
        public void Equals_NullObject_ReturnsFalse()
        {
            // Arrange & Act
            var vector = new Vector4I(5, 10, 15, 20);
            bool result = vector.Equals(null);

            // Assert
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void Equals_NotVector_Type_ReturnsFalse()
        {
            // Arrange & Act
            var vector = new Vector4I(5, 10, 15, 20);
            bool result = vector.Equals("not a vector");

            // Assert
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void GetDescription_ReturnsExpectedFormat()
        {
            // Arrange & Act
            var vector = new Vector4I(1, 2, 3, 4);
            var result = vector.GetDescription();

            // Assert - format is "X:1; Y:2; Z:3; W:4"
            Assert.AreEqual("X:1; Y:2; Z:3; W:4", result);
        }

        [TestMethod]
        public void ToArray_Method_ReturnsCorrectArray()
        {
            // Arrange & Act
            var vector = new Vector4I(5, 10, 15, 20);
            int[] result = vector.ToArray();

            // Assert
            Assert.HasCount(4, result);
            Assert.AreEqual(5, result[0]);
            Assert.AreEqual(10, result[1]);
            Assert.AreEqual(15, result[2]);
            Assert.AreEqual(20, result[3]);
        }

        [TestMethod]
        public void ToArray_Method_AllNegativeValues_ReturnsCorrectArray()
        {
            // Arrange & Act
            var vector = new Vector4I(-5, -10, -15, -20);
            int[] result = vector.ToArray();

            // Assert
            Assert.HasCount(4, result);
            Assert.AreEqual(-5, result[0]);
            Assert.AreEqual(-10, result[1]);
            Assert.AreEqual(-15, result[2]);
            Assert.AreEqual(-20, result[3]);
        }

        #endregion Static Methods and Operators
    }
}