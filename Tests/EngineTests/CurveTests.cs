using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests
{
    /// <summary>
    /// Tests for the Curve class and its key collection
    /// </summary>
    /// <remarks>
    /// The curve evaluates Hermite interpolation between keys and applies the pre-loop
    /// policy (constant, linear, cycle, cycle offset and oscillate) for out-of-range positions
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class CurveTests
    {
        public TestContext TestContext { get; set; }

        const float Tolerance = 1e-2f;

        /// <summary>
        /// Builds a curve with the given keys
        /// </summary>
        static Curve BuildCurve(params CurveKey[] keys)
        {
            var curve = new Curve();
            foreach (var key in keys)
            {
                curve.Keys.Add(key);
            }
            return curve;
        }

        /// <summary>
        /// A curve without keys is constant and evaluates to zero
        /// </summary>
        [TestMethod()]
        public void Evaluate_NoKeys_ShouldReturnZero()
        {
            // Arrange
            var curve = new Curve();

            // Act && Assert
            Assert.IsTrue(curve.IsConstant, "An empty curve must be constant");
            Assert.AreEqual(0f, curve.Evaluate(5f), Tolerance, "An empty curve must evaluate to zero");
        }

        /// <summary>
        /// A single key curve is constant and evaluates to its value
        /// </summary>
        [TestMethod()]
        public void Evaluate_SingleKey_ShouldReturnKeyValue()
        {
            // Arrange
            var curve = BuildCurve(new CurveKey(3f, 7f));

            // Act && Assert
            Assert.IsTrue(curve.IsConstant, "A single key curve must be constant");
            Assert.AreEqual(7f, curve.Evaluate(-1f), Tolerance, "A single key curve must return its value anywhere");
        }

        /// <summary>
        /// Two keys make the curve non constant and interpolate between them
        /// </summary>
        [TestMethod()]
        public void Evaluate_TwoKeys_ShouldInterpolate()
        {
            // Arrange
            var curve = BuildCurve(new CurveKey(0f, 0f), new CurveKey(5f, 10f));

            // Act && Assert
            Assert.IsFalse(curve.IsConstant, "Two keys must make the curve non constant");
            Assert.AreEqual(0f, curve.Evaluate(0f), Tolerance, "The curve must start at the first value");
            Assert.AreEqual(10f, curve.Evaluate(5f), Tolerance, "The curve must end at the last value");
            Assert.AreEqual(5f, curve.Evaluate(2.5f), Tolerance, "The midpoint of a symmetric Hermite must be half");
        }

        /// <summary>
        /// The constant loop must clamp positions before and after the curve
        /// </summary>
        [TestMethod()]
        public void EvaluateConstant_ShouldClampBeforeAndAfter()
        {
            // Arrange
            var curve = BuildCurve(new CurveKey(0f, 2f), new CurveKey(5f, 8f));
            curve.PreLoop = CurveLoopType.Constant;

            // Act && Assert
            Assert.AreEqual(2f, curve.Evaluate(-3f), Tolerance, "Before the curve must clamp to the first value");
            Assert.AreEqual(8f, curve.Evaluate(9f), Tolerance, "After the curve must clamp to the last value");
        }

        /// <summary>
        /// The linear loop must extend using the first key tangents
        /// </summary>
        [TestMethod()]
        public void EvaluateLinear_ShouldExtendUsingFirstTangents()
        {
            // Arrange
            var curve = BuildCurve(
                new CurveKey(0f, 0f, 2f, 3f),
                new CurveKey(5f, 10f));
            curve.PreLoop = CurveLoopType.Linear;

            // Act && Assert
            Assert.AreEqual(-2f, curve.Evaluate(-1f), Tolerance, "Before the curve must extend with the first tangent in");
            Assert.AreEqual(13f, curve.Evaluate(6f), Tolerance, "After the curve must extend with the first tangent out");
        }

        /// <summary>
        /// The cycle loop must wrap positions around the curve
        /// </summary>
        [TestMethod()]
        public void EvaluateCycle_ShouldWrapPosition()
        {
            // Arrange
            var keys = new CurveKey(0f, 0f);
            var keys2 = new CurveKey(5f, 10f);

            var cycle = BuildCurve(keys, keys2);
            cycle.PreLoop = CurveLoopType.Cycle;

            var constant = BuildCurve(keys, keys2);
            constant.PreLoop = CurveLoopType.Constant;

            // Act
            float wrapped = cycle.Evaluate(7f);
            float reference = constant.Evaluate(2f);

            // Assert
            Assert.AreEqual(reference, wrapped, Tolerance, "The cycle must wrap position 7 to position 2");
        }

        /// <summary>
        /// The cycle offset loop must add the value difference per cycle
        /// </summary>
        [TestMethod()]
        public void EvaluateCycleOffset_ShouldAddValuePerCycle()
        {
            // Arrange
            var keys = new CurveKey(0f, 0f);
            var keys2 = new CurveKey(5f, 10f);

            var offset = BuildCurve(keys, keys2);
            offset.PreLoop = CurveLoopType.CycleOffset;

            var constant = BuildCurve(keys, keys2);
            constant.PreLoop = CurveLoopType.Constant;

            // Act
            float wrapped = offset.Evaluate(7f);
            float reference = constant.Evaluate(2f) + 1f * (10f - 0f);

            // Assert
            Assert.AreEqual(reference, wrapped, Tolerance, "The cycle offset must add one full value range");
        }

        /// <summary>
        /// The oscillate loop must reflect positions back across the curve
        /// </summary>
        [TestMethod()]
        public void EvaluateOscillate_ShouldReflectPosition()
        {
            // Arrange
            var curve = BuildCurve(new CurveKey(0f, 0f), new CurveKey(5f, 10f));
            curve.PreLoop = CurveLoopType.Oscillate;

            var constant = BuildCurve(new CurveKey(0f, 0f), new CurveKey(5f, 10f));
            constant.PreLoop = CurveLoopType.Constant;

            // Act - odd cycle reflects position 7 to position 3
            float oscillated = curve.Evaluate(7f);
            float reference = constant.Evaluate(3f);

            // Assert
            Assert.AreEqual(reference, oscillated, Tolerance, "The oscillate must reflect position 7 to position 3");
        }

        /// <summary>
        /// An unrecognized loop type must throw an engine exception
        /// </summary>
        [TestMethod()]
        public void Evaluate_BadLoopType_ShouldThrow()
        {
            // Arrange
            var curve = BuildCurve(new CurveKey(0f, 0f), new CurveKey(5f, 10f));
            curve.PreLoop = (CurveLoopType)100;

            // Act && Assert
            Assert.Throws<EngineException>(() => curve.Evaluate(2f));
        }

        /// <summary>
        /// A step continuity key must return a neighbor based on the position threshold
        /// </summary>
        [TestMethod()]
        public void StepContinuity_ShouldReturnNeighborByPosition()
        {
            // Arrange
            var curve = BuildCurve(
                new CurveKey(0f, 1f, 0f, 0f, CurveContinuity.Step),
                new CurveKey(5f, 9f));

            // Act && Assert
            Assert.AreEqual(1f, curve.Evaluate(0.5f), Tolerance, "Below the threshold the step must return the previous value");
            Assert.AreEqual(9f, curve.Evaluate(2f), Tolerance, "At or above the threshold the step must return the next value");
        }

        /// <summary>
        /// Flat tangents must zero every tangent in the collection
        /// </summary>
        [TestMethod()]
        public void ComputeTangents_Flat_ShouldZeroAll()
        {
            // Arrange
            var curve = BuildCurve(new CurveKey(0f, 0f), new CurveKey(5f, 10f), new CurveKey(10f, 0f));

            // Act
            curve.ComputeTangents(CurveTangent.Flat);

            // Assert
            foreach (var key in curve.Keys)
            {
                Assert.AreEqual(0f, key.TangentIn, Tolerance, "Flat tangents must zero the tangent in");
                Assert.AreEqual(0f, key.TangentOut, Tolerance, "Flat tangents must zero the tangent out");
            }
        }

        /// <summary>
        /// Linear tangents must use the neighbor differences
        /// </summary>
        [TestMethod()]
        public void ComputeTangents_Linear_ShouldUseNeighborDifferences()
        {
            // Arrange
            var curve = BuildCurve(new CurveKey(0f, 0f), new CurveKey(5f, 10f), new CurveKey(10f, 0f));

            // Act
            curve.ComputeTangents(CurveTangent.Linear);

            // Assert
            Assert.AreEqual(0f, curve.Keys[0].TangentIn, Tolerance, "The first key in tangent must be its own difference");
            Assert.AreEqual(10f, curve.Keys[0].TangentOut, Tolerance, "The first key out tangent must reach the next value");
            Assert.AreEqual(10f, curve.Keys[1].TangentIn, Tolerance, "The middle key in tangent must reach the previous value");
            Assert.AreEqual(-10f, curve.Keys[1].TangentOut, Tolerance, "The middle key out tangent must drop to the next value");
        }

        /// <summary>
        /// Smooth tangents must use the inflection between neighbors
        /// </summary>
        [TestMethod()]
        public void ComputeTangents_Smooth_ShouldInflectNeighbors()
        {
            // Arrange
            var curve = BuildCurve(new CurveKey(0f, 0f), new CurveKey(5f, 10f), new CurveKey(10f, 0f));

            // Act
            curve.ComputeTangents(CurveTangent.Smooth);

            // Assert
            Assert.AreEqual(0f, curve.Keys[1].TangentIn, Tolerance, "The symmetric middle key must have a zero in tangent");
            Assert.AreEqual(0f, curve.Keys[1].TangentOut, Tolerance, "The symmetric middle key must have a zero out tangent");
            Assert.AreEqual(10f, curve.Keys[0].TangentOut, Tolerance, "The first key out tangent must inflect toward the next value");
        }

        /// <summary>
        /// Computing a single tangent must apply only to that key
        /// </summary>
        [TestMethod()]
        public void ComputeTangent_SingleKey_ShouldApplyOnlyToThatKey()
        {
            // Arrange
            var curve = BuildCurve(new CurveKey(0f, 0f), new CurveKey(5f, 10f));

            // Act
            curve.ComputeTangent(1, CurveTangent.Flat);

            // Assert
            Assert.AreEqual(0f, curve.Keys[1].TangentIn, Tolerance, "The targeted key in tangent must be zero");
            Assert.AreEqual(0f, curve.Keys[1].TangentOut, Tolerance, "The targeted key out tangent must be zero");
            Assert.AreEqual(0f, curve.Keys[0].TangentIn, Tolerance, "The untouched key must keep its default tangent");
        }

        /// <summary>
        /// The key collection must insert keys sorted by position and reject null keys
        /// </summary>
        [TestMethod()]
        public void KeyCollection_Add_ShouldSortAndRejectNull()
        {
            // Arrange
            var collection = new CurveKeyCollection
            {
                // Act
                new CurveKey(5f, 1f),
                new CurveKey(0f, 2f),
                { 10f, 3f }
            };

            // Assert
            Assert.HasCount(3, collection, "All keys must be added");
            Assert.AreEqual(0f, collection[0].Position, Tolerance, "Keys must be sorted by position");
            Assert.AreEqual(5f, collection[1].Position, Tolerance, "Keys must be sorted by position");
            Assert.AreEqual(10f, collection[2].Position, Tolerance, "Keys must be sorted by position");

            // Act && Assert
            Assert.Throws<ArgumentNullException>(() => collection.Add((CurveKey)null));
        }

        #region Key equality and ordering

        /// <summary>
        /// Two keys with the same fields must be equal and share a hash code
        /// </summary>
        [TestMethod()]
        public void CurveKey_Equality_ShouldMatchAllFields()
        {
            // Arrange
            var a = new CurveKey(1f, 2f, 3f, 4f, CurveContinuity.Smooth);
            var b = new CurveKey(1f, 2f, 3f, 4f, CurveContinuity.Smooth);
            var c = new CurveKey(1f, 2f, 3f, 4f, CurveContinuity.Step);

            // Act && Assert
            Assert.IsTrue(a == b, "Keys with equal fields must be equal");
            Assert.IsTrue(a.Equals(b), "Equals must compare all fields");
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode(), "Equal keys must share a hash code");
            Assert.IsTrue(a != c, "Keys with different continuity must differ");
        }

        /// <summary>
        /// A key must not equal null or an unrelated object
        /// </summary>
        [TestMethod()]
        public void CurveKey_Equality_ShouldHandleNullAndOtherTypes()
        {
            // Arrange
            var key = new CurveKey(1f, 2f);

            // Act && Assert
            Assert.IsFalse(key.Equals((object)"text"), "Equals must reject non key objects");
            Assert.IsFalse(key.Equals(null), "Equals must reject null");
        }

        /// <summary>
        /// Keys must order by position through the comparison operators
        /// </summary>
        [TestMethod()]
        public void CurveKey_Ordering_ShouldCompareByPosition()
        {
            // Arrange
            var low = new CurveKey(1f, 0f);
            var high = new CurveKey(5f, 0f);

            // Act && Assert
            Assert.IsTrue(low < high, "A lower position key must be less");
            Assert.IsTrue(high > low, "A higher position key must be greater");
            Assert.IsTrue(low <= high, "Less than or equal must hold");
            Assert.IsTrue(high >= low, "Greater than or equal must hold");
            Assert.IsLessThan(0, low.CompareTo(high), "A lower key must compare before a higher one");
            Assert.IsGreaterThan(0, high.CompareTo(low), "A higher key must compare after a lower one");
        }

        #endregion

        #region Curve3D

        /// <summary>
        /// An empty 3D curve must be constant with no positions
        /// </summary>
        [TestMethod()]
        public void Curve3D_Empty_ShouldBeConstant()
        {
            // Arrange
            var curve = new Curve3D();

            // Act && Assert
            Assert.IsTrue(curve.IsConstant, "An empty 3D curve must be constant");
            Assert.AreEqual(0, curve.PositionCount, "An empty curve must have no positions");
            Assert.AreEqual(Vector3.Up, curve.GetNormal(0f), "The normal must always be up");
        }

        /// <summary>
        /// Adding positions must expose them through the keys, points and endpoints
        /// </summary>
        [TestMethod()]
        public void Curve3D_AddPosition_ShouldExposeKeysAndEndpoints()
        {
            // Arrange
            var curve = new Curve3D();

            // Act
            curve.AddPosition(0f, new Vector3(1f, 2f, 3f));
            curve.AddPosition(10f, new Vector3(4f, 5f, 6f));

            // Assert
            Assert.IsFalse(curve.IsConstant, "Two positions must make the curve non constant");
            Assert.AreEqual(2, curve.PositionCount, "Both positions must be counted");
            Assert.AreEqual(10f, curve.Length, Tolerance, "The length must be the last position");
            Assert.AreEqual(new Vector3(1f, 2f, 3f), curve.First, "The first point must match the start");
            Assert.AreEqual(new Vector3(4f, 5f, 6f), curve.Last, "The last point must match the end");
            Assert.HasCount(2, curve.Keys, "Both keys must be exposed");
            Assert.HasCount(2, curve.Points, "Both points must be exposed");
        }

        /// <summary>
        /// Evaluating a position must interpolate each axis independently
        /// </summary>
        [TestMethod()]
        public void Curve3D_GetPosition_ShouldInterpolateAxes()
        {
            // Arrange
            var curve = new Curve3D();
            curve.AddPosition(0f, new Vector3(0f, 0f, 0f));
            curve.AddPosition(10f, new Vector3(10f, 20f, 30f));

            // Act
            var start = curve.GetPosition(0f);
            var end = curve.GetPosition(10f);
            var mid = curve.GetPosition(5f);

            // Assert
            Assert.AreEqual(new Vector3(0f, 0f, 0f), start, "The start must evaluate to the first point");
            Assert.AreEqual(new Vector3(10f, 20f, 30f), end, "The end must evaluate to the last point");
            Assert.AreEqual(5f, mid.X, Tolerance, "The X axis must interpolate independently");
            Assert.AreEqual(10f, mid.Y, Tolerance, "The Y axis must interpolate independently");
            Assert.AreEqual(15f, mid.Z, Tolerance, "The Z axis must interpolate independently");
        }

        /// <summary>
        /// Setting tangents must compute tangents across all axes
        /// </summary>
        [TestMethod()]
        public void Curve3D_SetTangents_ShouldComputeAcrossAxes()
        {
            // Arrange
            var curve = new Curve3D();
            curve.AddPosition(0f, new Vector3(0f, 0f, 0f));
            curve.AddPosition(10f, new Vector3(10f, 20f, 30f));

            // Act
            curve.SetTangents();

            // Assert
            var key = curve.GetKey(0);
            Assert.AreNotEqual(Vector3.Zero, key.TangentOut, "The first key must receive a computed out tangent");
        }

        /// <summary>
        /// Sampling the path must return positions across the whole length
        /// </summary>
        [TestMethod()]
        public void Curve3D_SamplePath_ShouldReturnPositions()
        {
            // Arrange
            var curve = new Curve3D();
            curve.AddPosition(0f, new Vector3(0f, 0f, 0f));
            curve.AddPosition(10f, new Vector3(10f, 10f, 10f));

            // Act
            var samples = new System.Collections.Generic.List<Vector3>(curve.SamplePath(5f));

            // Assert
            Assert.HasCount(2, samples, "Sampling in steps of five must return two samples");
            Assert.AreEqual(new Vector3(0f, 0f, 0f), samples[0], "The first sample must be at the start");
        }

        /// <summary>
        /// The loop properties must forward to every axis curve
        /// </summary>
        [TestMethod()]
        public void Curve3D_Loop_ShouldForwardToAxes()
        {
            // Arrange
            var curve = new Curve3D
            {
                // Act
                PreLoop = CurveLoopType.Constant,
                PostLoop = CurveLoopType.Cycle
            };

            // Assert
            Assert.AreEqual(CurveLoopType.Constant, curve.PreLoop, "The pre loop must forward to the axes");
            Assert.AreEqual(CurveLoopType.Cycle, curve.PostLoop, "The post loop must forward to the axes");
        }

        #endregion
    }
}