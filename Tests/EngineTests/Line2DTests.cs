using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class Line2DTests
    {
        const float Tolerance = 1e-3f;

        static void AssertVec(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, $"X mismatch: expected {expected.X}, got {actual.X}");
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, $"Y mismatch: expected {expected.Y}, got {actual.Y}");
        }

        [TestMethod]
        public void Constructor_Coordinates_CreatesEndpoints()
        {
            var line = new Line2D(1f, 2f, 4f, 6f);

            AssertVec(new Vector2(1f, 2f), line.Point1);
            AssertVec(new Vector2(4f, 6f), line.Point2);
        }

        [TestMethod]
        public void Constructor_Points_KeepsReferences()
        {
            var start = new Vector2(3f, 4f);
            var end = new Vector2(7f, 8f);
            var line = new Line2D(start, end);

            AssertVec(start, line.Point1);
            AssertVec(end, line.Point2);
        }

        [TestMethod]
        public void Length_DifferentPoints_ReturnsDistance()
        {
            var line = new Line2D(0f, 0f, 3f, 4f);

            Assert.AreEqual(5f, line.Length, Tolerance);
        }

        [TestMethod]
        public void Length_SamePoints_IsZero()
        {
            var line = new Line2D(2f, 2f, 2f, 2f);

            Assert.AreEqual(0f, line.Length, Tolerance);
        }

        [TestMethod]
        public void Direction_ReturnsNormalizedVector()
        {
            var line = new Line2D(0f, 0f, 3f, 4f);

            AssertVec(new Vector2(0.6f, 0.8f), line.Direction);
            Assert.AreEqual(1f, line.Direction.Length(), Tolerance);
        }

        [TestMethod]
        public void Transform_SingleLine_AppliesMatrixToBothPoints()
        {
            var line = new Line2D(0f, 0f, 1f, 0f);

            var transformed = Line2D.Transform(line, Matrix4x4.Translation(10f, 20f, 0f));

            AssertVec(new Vector2(10f, 20f), transformed.Point1);
            AssertVec(new Vector2(11f, 20f), transformed.Point2);
        }

        [TestMethod]
        public void Transform_LineList_TransformsEveryLine()
        {
            var lines = new Line2D[]
            {
                new(0f, 0f, 1f, 1f),
                new(2f, 2f, 3f, 3f),
            };

            var transformed = Line2D.Transform(lines, Matrix4x4.Translation(5f, 5f, 0f));

            Assert.HasCount(2, transformed);
            AssertVec(new Vector2(5f, 5f), transformed[0].Point1);
            AssertVec(new Vector2(8f, 8f), transformed[1].Point2);
        }

        [TestMethod]
        public void Transform_EmptyList_ReturnsEmptyArray()
        {
            var transformed = Line2D.Transform([], Matrix4x4.Translation(1f, 1f, 0f));

            Assert.IsEmpty(transformed);
        }

        [TestMethod]
        public void SetPoints_UpdatesDerivedValues()
        {
            var line = new Line2D(0f, 0f, 0f, 10f)
            {
                Point2 = new Vector2(0f, 25f)
            };

            Assert.AreEqual(25f, line.Length, Tolerance);
            AssertVec(Vector2.UnitY, line.Direction);
        }

        [TestMethod]
        public void ToString_DescribesBothEndpoints()
        {
            var text = new Line2D(1f, 2f, 3f, 4f).ToString();

            Assert.StartsWith("P1(", text);
            Assert.EndsWith(");", text);
            Assert.Contains("->", text);
        }
    }
}