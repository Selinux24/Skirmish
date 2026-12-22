using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class SegmentPathTests
    {
        const float Tolerance = 1e-3f;

        static void AssertVec(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, $"X mismatch: expected {expected.X}, got {actual.X}");
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, $"Y mismatch: expected {expected.Y}, got {actual.Y}");
            Assert.AreEqual(expected.Z, actual.Z, Tolerance, $"Z mismatch: expected {expected.Z}, got {actual.Z}");
        }

        [TestMethod]
        public void Constructor_OriginAndDestination_CreatesTwoPointPath()
        {
            var path = new SegmentPath(Vector3.Zero, new Vector3(0f, 10f, 0f));

            Assert.AreEqual(2, path.PositionCount);
            Assert.AreEqual(0, path.NormalCount);
            Assert.AreEqual(10f, path.Length, Tolerance);
            AssertVec(Vector3.Zero, path.First);
            AssertVec(new Vector3(0f, 10f, 0f), path.Last);
        }

        [TestMethod]
        public void Constructor_OriginPathDestination_AppendsInnerPoints()
        {
            var path = new SegmentPath(
                Vector3.Zero,
                [new Vector3(0f, 10f, 0f), new Vector3(0f, 20f, 0f)],
                new Vector3(0f, 30f, 0f));

            Assert.AreEqual(4, path.PositionCount);
            Assert.AreEqual(30f, path.Length, Tolerance);
            AssertVec(Vector3.Zero, path.First);
            AssertVec(new Vector3(0f, 30f, 0f), path.Last);
        }

        [TestMethod]
        public void Constructor_OriginAndPath_NoDestinationAppendsInnerPoints()
        {
            var path = new SegmentPath(Vector3.Zero, [new Vector3(0f, 10f, 0f)]);

            Assert.AreEqual(2, path.PositionCount);
            Assert.AreEqual(10f, path.Length, Tolerance);
            AssertVec(new Vector3(0f, 10f, 0f), path.Last);
        }

        [TestMethod]
        public void Constructor_PathArrayAndDestination_AppendsDestination()
        {
            var path = new SegmentPath([Vector3.Zero, new Vector3(0f, 10f, 0f)], new Vector3(0f, 20f, 0f));

            Assert.AreEqual(3, path.PositionCount);
            Assert.AreEqual(20f, path.Length, Tolerance);
            AssertVec(new Vector3(0f, 20f, 0f), path.Last);
        }

        [TestMethod]
        public void Constructor_PathArray_KeepsPointsAsIs()
        {
            var path = new SegmentPath([new Vector3(1f, 0f, 0f), new Vector3(1f, 5f, 0f)]);

            Assert.AreEqual(2, path.PositionCount);
            Assert.AreEqual(5f, path.Length, Tolerance);
            AssertVec(new Vector3(1f, 0f, 0f), path.First);
        }

        [TestMethod]
        public void Constructor_EmptyPath_ExposesZeroCounts()
        {
            var path = new SegmentPath([]);

            Assert.AreEqual(0, path.PositionCount);
            Assert.AreEqual(0, path.NormalCount);
            Assert.AreEqual(0f, path.Length, Tolerance);
        }

        [TestMethod]
        public void GetPosition_NoPoints_ReturnsZero()
        {
            var path = new SegmentPath([]);

            AssertVec(Vector3.Zero, path.GetPosition(0f));
            AssertVec(Vector3.Zero, path.GetPosition(5f));
        }

        [TestMethod]
        public void GetPosition_ZeroTime_ReturnsFirstPoint()
        {
            var path = new SegmentPath(Vector3.Zero, new Vector3(0f, 10f, 0f));

            AssertVec(Vector3.Zero, path.GetPosition(0f));
        }

        [TestMethod]
        public void GetPosition_PastLength_ReturnsLastPoint()
        {
            var path = new SegmentPath(Vector3.Zero, new Vector3(0f, 10f, 0f));

            AssertVec(new Vector3(0f, 10f, 0f), path.GetPosition(path.Length));
            AssertVec(new Vector3(0f, 10f, 0f), path.GetPosition(path.Length + 25f));
        }

        [TestMethod]
        public void GetPosition_InsideSegment_MovesAlongSegmentDirection()
        {
            var path = new SegmentPath(Vector3.Zero, new Vector3(0f, 10f, 0f));

            AssertVec(new Vector3(0f, 4f, 0f), path.GetPosition(4f));
        }

        [TestMethod]
        public void GetPosition_MultipleSegments_WalksAlongRemainingLength()
        {
            var path = new SegmentPath([Vector3.Zero, new Vector3(0f, 10f, 0f), new Vector3(0f, 20f, 0f)]);

            AssertVec(new Vector3(0f, 5f, 0f), path.GetPosition(5f));
            AssertVec(new Vector3(0f, 10f, 0f), path.GetPosition(10f));
            AssertVec(new Vector3(0f, 15f, 0f), path.GetPosition(15f));
        }

        [TestMethod]
        public void GetNormal_AlwaysReturnsUp()
        {
            var path = new SegmentPath(Vector3.Zero, new Vector3(0f, 10f, 0f));

            AssertVec(Vector3.Up, path.GetNormal(0f));
            AssertVec(Vector3.Up, path.GetNormal(5f));
            AssertVec(Vector3.Up, path.GetNormal(500f));
        }

        [TestMethod]
        public void GetNextControlPoint_NoPoints_ReturnsZero()
        {
            var path = new SegmentPath([]);

            AssertVec(Vector3.Zero, path.GetNextControlPoint(0f));
        }

        [TestMethod]
        public void GetNextControlPoint_ZeroTime_ReturnsFirstPoint()
        {
            var path = new SegmentPath(Vector3.Zero, new Vector3(0f, 10f, 0f));

            AssertVec(Vector3.Zero, path.GetNextControlPoint(0f));
        }

        [TestMethod]
        public void GetNextControlPoint_PastLength_ReturnsLastPoint()
        {
            var path = new SegmentPath(Vector3.Zero, new Vector3(0f, 10f, 0f));

            AssertVec(new Vector3(0f, 10f, 0f), path.GetNextControlPoint(999f));
        }

        [TestMethod]
        public void GetNextControlPoint_InsideSegment_ReturnsSegmentEnd()
        {
            var path = new SegmentPath([Vector3.Zero, new Vector3(0f, 10f, 0f), new Vector3(0f, 20f, 0f)]);

            AssertVec(new Vector3(0f, 10f, 0f), path.GetNextControlPoint(5f));
            AssertVec(new Vector3(0f, 20f, 0f), path.GetNextControlPoint(15f));
        }

        [TestMethod]
        public void SamplePath_NoPoints_ReturnsEmptyList()
        {
            var path = new SegmentPath([]);

            Assert.IsEmpty(path.SamplePath(1f));
        }

        [TestMethod]
        public void SamplePath_StepsUpToLength_ReturnsEverySamplePosition()
        {
            var path = new SegmentPath(Vector3.Zero, new Vector3(0f, 20f, 0f));

            var samples = path.SamplePath(5f).ToArray();

            Assert.HasCount(4, samples);
            AssertVec(Vector3.Zero, samples[0]);
            AssertVec(new Vector3(0f, 15f, 0f), samples[3]);
        }

        [TestMethod]
        public void SamplePath_SampleTimeBeyondLength_ReturnsOnlyFirstPosition()
        {
            var path = new SegmentPath(Vector3.Zero, new Vector3(0f, 20f, 0f));

            var samples = path.SamplePath(100f).ToArray();

            Assert.HasCount(1, samples);
            AssertVec(Vector3.Zero, samples[0]);
        }
    }
}