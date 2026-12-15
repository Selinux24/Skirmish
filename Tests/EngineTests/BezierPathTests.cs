using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace EngineTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class BezierPathTests
    {
        const float Tolerance = 1e-3f;

        static void AssertVec(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, $"X mismatch: expected {expected.X}, got {actual.X}");
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, $"Y mismatch: expected {expected.Y}, got {actual.Y}");
            Assert.AreEqual(expected.Z, actual.Z, Tolerance, $"Z mismatch: expected {expected.Z}, got {actual.Z}");
        }

        [TestMethod]
        public void NewBezierPath_IsEmpty()
        {
            var path = new BezierPath();

            Assert.AreEqual(0, path.PositionCount);
            Assert.AreEqual(0f, path.Length, Tolerance);
            Assert.AreEqual(0, path.NormalCount);
            Assert.IsEmpty(path.GetPoints());
        }

        [TestMethod]
        public void SetControlPoints_EmptyArray_StaysEmpty()
        {
            var path = new BezierPath();
            path.SetControlPoints([]);

            Assert.AreEqual(0, path.PositionCount);
            Assert.IsEmpty(path.GetPoints());
        }

        [TestMethod]
        public void SetControlPoints_SinglePoint_DoesNotBuildCurve()
        {
            var path = new BezierPath();
            path.SetControlPoints([new Vector3(1f, 2f, 3f)]);

            // Fewer than two points: no curve built
            Assert.AreEqual(0, path.PositionCount);
            Assert.IsEmpty(path.GetPoints());
        }

        [TestMethod]
        public void SetControlPoints_TwoPoints_BuildsOneSegment()
        {
            var path = new BezierPath();
            var points = new[] { new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f) };
            path.SetControlPoints(points);

            Assert.AreEqual(1, path.PositionCount);
            AssertVec(points[0], path.First);
            AssertVec(points[1], path.Last);
            AssertVec(points[0], path.GetPoints()[0]);
            AssertVec(points[1], path.GetPoints()[^1]);
            Assert.HasCount(2, path.GetPoints());
        }

        [TestMethod]
        public void SetControlPoints_MultiplePoints_GetPointsMatchesInput()
        {
            var path = new BezierPath();
            var points = new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(2f, 1f, 0f),
                new Vector3(5f, 0f, 0f),
                new Vector3(8f, 2f, 0f),
            };
            path.SetControlPoints(points);

            // The endpoint samples are exactly the input points
            Assert.AreEqual(3, path.PositionCount);
            Assert.HasCount(4, path.GetPoints());
            for (int i = 0; i < points.Length; i++)
            {
                AssertVec(points[i], path.GetPoints()[i]);
            }
            AssertVec(points[0], path.First);
            AssertVec(points[3], path.Last);
        }

        [TestMethod]
        public void SetControlPoints_ComputesPositiveLength()
        {
            var path = new BezierPath();
            path.SetControlPoints([new Vector3(0f, 0f, 0f), new Vector3(5f, 0f, 0f), new Vector3(10f, 0f, 0f)]);

            Assert.IsGreaterThan(0f, path.Length);
        }

        [TestMethod]
        public void SetControlPoints_Twice_RecomputesConsistently()
        {
            var path = new BezierPath();
            path.SetControlPoints([new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f)]);
            float firstLength = path.Length;

            path.SetControlPoints([new Vector3(0f, 0f, 0f), new Vector3(8f, 0f, 0f)]);

            Assert.AreEqual(1, path.PositionCount);
            AssertVec(new Vector3(8f, 0f, 0f), path.Last);
            Assert.IsGreaterThan(firstLength, path.Length);
        }

        [TestMethod]
        public void GetPosition_AtZero_ReturnsFirst()
        {
            var path = new BezierPath();
            var points = new[] { new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f), new Vector3(7f, 8f, 9f) };
            path.SetControlPoints(points);

            AssertVec(path.First, path.GetPosition(0f));
        }

        [TestMethod]
        public void FindCurve_AtZero_ReturnsFirstCurve()
        {
            var path = new BezierPath();
            path.SetControlPoints([new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f), new Vector3(8f, 0f, 0f)]);

            path.FindCurve(0f, out int curve, out float segmentTime);

            Assert.AreEqual(0, curve);
            Assert.AreEqual(0f, segmentTime, Tolerance);
        }

        [TestMethod]
        public void GetNextControlPoint_AtZero_ReturnsFirst()
        {
            var path = new BezierPath();
            path.SetControlPoints([new Vector3(1f, 1f, 1f), new Vector3(4f, 4f, 4f)]);

            AssertVec(path.First, path.GetNextControlPoint(0f));
        }

        [TestMethod]
        public void GetNormal_AlwaysUp_NormalCountZero()
        {
            var path = new BezierPath();
            path.SetControlPoints([new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f)]);

            AssertVec(Vector3.Up, path.GetNormal(0f));
            AssertVec(Vector3.Up, path.GetNormal(1f));
            Assert.AreEqual(0, path.NormalCount);
        }

        [TestMethod]
        public void AddPoint_AppendsPointAndGrowsCurve()
        {
            var path = new BezierPath();
            path.SetControlPoints([new Vector3(0f, 0f, 0f), new Vector3(2f, 0f, 0f), new Vector3(4f, 0f, 0f)]);
            int before = path.PositionCount;

            path.AddPoint(new Vector3(6f, 0f, 0f));

            Assert.IsGreaterThan(before, path.PositionCount);
            AssertVec(new Vector3(6f, 0f, 0f), path.Last);
        }

        [TestMethod]
        public void SamplePath_StartsAtFirst()
        {
            var path = new BezierPath();
            path.SetControlPoints([new Vector3(0f, 0f, 0f), new Vector3(5f, 0f, 0f), new Vector3(10f, 0f, 0f)]);

            var samples = path.SamplePath(0.5f).ToList();

            Assert.IsNotEmpty(samples);
            AssertVec(path.First, samples[0]);
        }

        [TestMethod]
        public void SetControlPoints_Sampled_BuildsCurve()
        {
            var path = new BezierPath();
            var points = new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(1f, 0f, 0f),
                new Vector3(3f, 0f, 0f),
                new Vector3(6f, 0f, 0f),
                new Vector3(10f, 0f, 0f),
            };
            path.SetControlPoints(points, 0.25f, 4f, 1f);

            Assert.IsGreaterThan(0, path.PositionCount);
            Assert.IsGreaterThan(0f, path.Length);
            Assert.HasCount(path.PositionCount + 1, path.GetPoints());
            AssertVec(path.First, path.GetPosition(0f));
        }

        [TestMethod]
        public void SetControlPoints_Sampled_FewerThanTwo_ReturnsEarly()
        {
            var path = new BezierPath();
            path.SetControlPoints([new Vector3(0f, 0f, 0f)], 0.25f, 4f, 1f);

            Assert.AreEqual(0, path.PositionCount);
            Assert.IsEmpty(path.GetPoints());
        }

        [TestMethod]
        public void Scale_AffectsControlPoints()
        {
            var low = new BezierPath();
            low.SetControlPoints([new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f), new Vector3(8f, 0f, 0f)], 0.5f);

            var high = new BezierPath();
            high.SetControlPoints([new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f), new Vector3(8f, 0f, 0f)], 2f);

            // Same endpoints, different curvature -> different length
            Assert.AreEqual(low.PositionCount, high.PositionCount);
            AssertVec(low.First, high.First);
            AssertVec(low.Last, high.Last);
            Assert.AreNotEqual(low.Length, high.Length);
        }
    }
}