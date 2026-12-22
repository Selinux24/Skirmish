using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class Curve3DKeyTests
    {
        const float Tolerance = 1e-3f;

        static void AssertVec(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, $"X mismatch: expected {expected.X}, got {actual.X}");
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, $"Y mismatch: expected {expected.Y}, got {actual.Y}");
            Assert.AreEqual(expected.Z, actual.Z, Tolerance, $"Z mismatch: expected {expected.Z}, got {actual.Z}");
        }

        static Curve3DKey CreateKey(float position = 1f, CurveContinuity continuity = CurveContinuity.Smooth)
        {
            return new Curve3DKey(
                position,
                new Vector3(1f, 2f, 3f),
                new Vector3(4f, 5f, 6f),
                new Vector3(7f, 8f, 9f),
                continuity);
        }

        [TestMethod]
        public void Constructor_WithAllParameters_AssignsEveryProperty()
        {
            var key = CreateKey();

            Assert.AreEqual(1f, key.Position, Tolerance);
            AssertVec(new Vector3(1f, 2f, 3f), key.Value);
            AssertVec(new Vector3(4f, 5f, 6f), key.TangentIn);
            AssertVec(new Vector3(7f, 8f, 9f), key.TangentOut);
            Assert.AreEqual(CurveContinuity.Smooth, key.Continuity);
        }

        [TestMethod]
        public void Constructor_WithoutTangents_DefaultsToZeroTangentsAndSmoothContinuity()
        {
            var key = new Curve3DKey(2f, new Vector3(1f, 1f, 1f));

            Assert.AreEqual(2f, key.Position, Tolerance);
            AssertVec(Vector3.Zero, key.TangentIn);
            AssertVec(Vector3.Zero, key.TangentOut);
            Assert.AreEqual(CurveContinuity.Smooth, key.Continuity);
        }

        [TestMethod]
        public void Constructor_WithoutContinuity_DefaultsToSmooth()
        {
            var key = new Curve3DKey(0f, Vector3.One, Vector3.Left, Vector3.Right);

            Assert.AreEqual(CurveContinuity.Smooth, key.Continuity);
            AssertVec(Vector3.Left, key.TangentIn);
            AssertVec(Vector3.Right, key.TangentOut);
        }

        [TestMethod]
        public void SetValueAndTangents_AreMutable()
        {
            var key = CreateKey();
            key.Value = new Vector3(9f, 8f, 7f);
            key.TangentIn = new Vector3(-1f, 0f, 0f);
            key.TangentOut = new Vector3(0f, -1f, 0f);
            key.Continuity = CurveContinuity.Step;

            AssertVec(new Vector3(9f, 8f, 7f), key.Value);
            AssertVec(new Vector3(-1f, 0f, 0f), key.TangentIn);
            AssertVec(new Vector3(0f, -1f, 0f), key.TangentOut);
            Assert.AreEqual(CurveContinuity.Step, key.Continuity);
        }

        [TestMethod]
        public void EqualsOperator_IdenticalKeys_AreEqual()
        {
            Assert.IsTrue(CreateKey() == CreateKey());
            Assert.IsFalse(CreateKey() != CreateKey());
        }

        [TestMethod]
        public void EqualsOperator_DifferentPosition_AreNotEqual()
        {
            Assert.IsFalse(CreateKey(1f) == CreateKey(2f));
            Assert.IsTrue(CreateKey(1f) != CreateKey(2f));
        }

        [TestMethod]
        public void EqualsOperator_DifferentValue_AreNotEqual()
        {
            Assert.IsFalse(CreateKey() == CreateKeyWithValue(new Vector3(3f, 2f, 1f)));
        }

        [TestMethod]
        public void EqualsOperator_DifferentTangents_AreNotEqual()
        {
            var key = CreateKey();
            key.TangentIn = Vector3.One;

            Assert.IsFalse(CreateKey() == key);
        }

        [TestMethod]
        public void EqualsOperator_DifferentContinuity_AreNotEqual()
        {
            Assert.IsFalse(CreateKey() == CreateKey(1f, CurveContinuity.Step));
        }

        [TestMethod]
        public void EqualsOperator_NearEqualPositions_AreEqual()
        {
            Assert.IsTrue(CreateKey(1f) == CreateKey(1f + 1e-6f));
        }

        [TestMethod]
        public void EqualsOperator_BothNull_AreEqual()
        {
            Curve3DKey left = null;
            Curve3DKey right = null;

            Assert.IsTrue(left == right);
            Assert.IsFalse(left != right);
        }

        [TestMethod]
        public void EqualsOperator_LeftNullRightNotNull_AreNotEqual()
        {
            Curve3DKey left = null;

            Assert.IsFalse(left == CreateKey());
            Assert.IsTrue(left != CreateKey());
        }

        [TestMethod]
        public void EqualsOperator_LeftNotNullRightNull_AreNotEqual()
        {
            Curve3DKey right = null;

            Assert.IsFalse(CreateKey() == right);
            Assert.IsTrue(CreateKey() != right);
        }

        [TestMethod]
        public void ComparisonOperators_OrderByKeyPosition()
        {
            var first = CreateKey(1f);
            var second = CreateKey(2f);

            Assert.IsTrue(first < second);
            Assert.IsTrue(second > first);
            Assert.IsTrue(first <= second);
            Assert.IsTrue(second >= first);
            Assert.IsFalse(first > second);
            Assert.IsFalse(second < first);
        }

        [TestMethod]
        public void ComparisonOperators_SamePosition_AreBothWaysInclusive()
        {
            var key = CreateKey(3f);
            var same = CreateKey(3f);

            Assert.IsTrue(key <= same);
            Assert.IsTrue(key >= same);
        }

        [TestMethod]
        public void CompareTo_OtherKey_ComparedByPosition()
        {
            Assert.IsLessThan(0, CreateKey(1f).CompareTo(CreateKey(2f)));
            Assert.AreEqual(0, CreateKey(4f).CompareTo(CreateKey(4f)));
            Assert.IsGreaterThan(0, CreateKey(5f).CompareTo(CreateKey(2f)));
        }

        [TestMethod]
        public void Equals_TypedOverload_MatchesEqualityOperator()
        {
            Assert.IsTrue(CreateKey().Equals(CreateKey()));
            Assert.IsFalse(CreateKey(1f).Equals(CreateKey(2f)));
        }

        [TestMethod]
        public void Equals_ObjectOverload_HandlesNullAndForeignTypes()
        {
            Assert.IsTrue(CreateKey().Equals((object)CreateKey()));
            Assert.IsFalse(CreateKey().Equals(null));
            Assert.IsFalse(CreateKey().Equals("not a key"));
        }

        [TestMethod]
        public void GetHashCode_EqualKeys_ProduceSameHash()
        {
            Assert.AreEqual(CreateKey().GetHashCode(), CreateKey().GetHashCode());
        }

        static Curve3DKey CreateKeyWithValue(Vector3 value)
        {
            return new Curve3DKey(1f, value, new Vector3(4f, 5f, 6f), new Vector3(7f, 8f, 9f), CurveContinuity.Smooth);
        }
    }
}