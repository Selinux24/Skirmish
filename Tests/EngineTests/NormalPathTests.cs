using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class NormalPathTests
    {
        const float Tolerance = 1e-3f;

        static void AssertVec(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, $"X mismatch: expected {expected.X}, got {actual.X}");
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, $"Y mismatch: expected {expected.Y}, got {actual.Y}");
            Assert.AreEqual(expected.Z, actual.Z, Tolerance, $"Z mismatch: expected {expected.Z}, got {actual.Z}");
        }

        // Straight path along +Y with segments of `spacing` units
        static Vector3[] Points(int count, float spacing = 10f)
        {
            return [.. Enumerable.Range(0, count).Select(i => new Vector3(0f, i * spacing, 0f))];
        }

        static Vector3[] Normals()
        {
            return [new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f), new Vector3(7f, 8f, 9f)];
        }

        static NormalPath CreatePath(int count = 3, float spacing = 10f)
        {
            return new NormalPath(Points(count, spacing), Normals());
        }

        [TestMethod]
        public void Constructor_WithPointsAndNormals_AccumulatesSegmentLengths()
        {
            var path = CreatePath();

            Assert.AreEqual(3, path.PositionCount);
            Assert.AreEqual(3, path.NormalCount);
            Assert.AreEqual(20f, path.Length, Tolerance);
            AssertVec(Vector3.Zero, path.First);
            AssertVec(new Vector3(0f, 20f, 0f), path.Last);
        }

        [TestMethod]
        public void Constructor_WithNoPoints_ExposesZeroCounts()
        {
            var path = new NormalPath([], []);

            Assert.AreEqual(0, path.PositionCount);
            Assert.AreEqual(0, path.NormalCount);
            Assert.AreEqual(0f, path.Length, Tolerance);
        }

        [TestMethod]
        public void Constructor_SinglePoint_HasZeroLength()
        {
            var path = new NormalPath([new Vector3(1f, 2f, 3f)], [Vector3.Up]);

            Assert.AreEqual(1, path.PositionCount);
            Assert.AreEqual(1, path.NormalCount);
            Assert.AreEqual(0f, path.Length, Tolerance);
            AssertVec(new Vector3(1f, 2f, 3f), path.First);
            AssertVec(new Vector3(1f, 2f, 3f), path.Last);
        }

        [TestMethod]
        public void GetPosition_NoPoints_ReturnsZero()
        {
            var path = new NormalPath([], []);

            AssertVec(Vector3.Zero, path.GetPosition(0f));
            AssertVec(Vector3.Zero, path.GetPosition(5f));
        }

        [TestMethod]
        public void GetPosition_ZeroTime_ReturnsFirstPoint()
        {
            AssertVec(Vector3.Zero, CreatePath().GetPosition(0f));
        }

        [TestMethod]
        public void GetPosition_PastLength_ReturnsLastPoint()
        {
            var path = CreatePath();

            AssertVec(new Vector3(0f, 20f, 0f), path.GetPosition(path.Length));
            AssertVec(new Vector3(0f, 20f, 0f), path.GetPosition(path.Length + 100f));
        }

        [TestMethod]
        public void GetPosition_InsideFirstSegment_MovesAlongSegment()
        {
            AssertVec(new Vector3(0f, 5f, 0f), CreatePath().GetPosition(5f));
        }

        [TestMethod]
        public void GetPosition_ExactSegmentBoundary_ReturnsSegmentStart()
        {
            AssertVec(new Vector3(0f, 10f, 0f), CreatePath().GetPosition(10f));
        }

        [TestMethod]
        public void GetPosition_InsideSecondSegment_RemainderIsMeasuredFromPreviousPoint()
        {
            AssertVec(new Vector3(0f, 15f, 0f), CreatePath().GetPosition(15f));
        }

        [TestMethod]
        public void GetNormal_NoNormals_ReturnsUp()
        {
            var path = new NormalPath(Points(3), []);

            AssertVec(Vector3.Up, path.GetNormal(0f));
            AssertVec(Vector3.Up, path.GetNormal(5f));
        }

        [TestMethod]
        public void GetNormal_ZeroTime_ReturnsFirstNormal()
        {
            AssertVec(new Vector3(1f, 2f, 3f), CreatePath().GetNormal(0f));
        }

        [TestMethod]
        public void GetNormal_PastLength_ReturnsLastNormal()
        {
            var path = CreatePath();

            AssertVec(new Vector3(7f, 8f, 9f), path.GetNormal(path.Length));
            AssertVec(new Vector3(7f, 8f, 9f), path.GetNormal(path.Length + 50f));
        }

        [TestMethod]
        public void GetNormal_InsideFirstSegment_LerpsBetweenCurrentAndPreviousNormals()
        {
            var normal = CreatePath().GetNormal(5f);

            AssertVec(new Vector3(2.5f, 3.5f, 4.5f), normal);
        }

        [TestMethod]
        public void GetNormal_InsideSecondSegment_LerpsBetweenCurrentAndPreviousNormals()
        {
            var normal = CreatePath().GetNormal(15f);

            AssertVec(new Vector3(5.5f, 6.5f, 7.5f), normal);
        }

        [TestMethod]
        public void GetNextControlPoint_NoPoints_ReturnsZero()
        {
            var path = new NormalPath([], []);

            AssertVec(Vector3.Zero, path.GetNextControlPoint(0f));
            AssertVec(Vector3.Zero, path.GetNextControlPoint(10f));
        }

        [TestMethod]
        public void GetNextControlPoint_ZeroTime_ReturnsFirstPoint()
        {
            AssertVec(Vector3.Zero, CreatePath().GetNextControlPoint(0f));
        }

        [TestMethod]
        public void GetNextControlPoint_PastLength_ReturnsLastPoint()
        {
            var path = CreatePath();

            AssertVec(new Vector3(0f, 20f, 0f), path.GetNextControlPoint(path.Length));
        }

        [TestMethod]
        public void GetNextControlPoint_InsideFirstSegment_ReturnsSecondPoint()
        {
            AssertVec(new Vector3(0f, 10f, 0f), CreatePath().GetNextControlPoint(5f));
        }

        [TestMethod]
        public void GetNextControlPoint_InsideSecondSegment_ReturnsThirdPoint()
        {
            AssertVec(new Vector3(0f, 20f, 0f), CreatePath().GetNextControlPoint(15f));
        }

        [TestMethod]
        public void SamplePath_NoPoints_ReturnsEmptyList()
        {
            var path = new NormalPath([], []);

            Assert.IsEmpty(path.SamplePath(1f));
        }

        [TestMethod]
        public void SamplePath_StepsUpToLength_ReturnsEverySamplePosition()
        {
            var samples = CreatePath().SamplePath(5f).ToArray();

            Assert.HasCount(4, samples);
            AssertVec(Vector3.Zero, samples[0]);
            AssertVec(new Vector3(0f, 5f, 0f), samples[1]);
            AssertVec(new Vector3(0f, 10f, 0f), samples[2]);
            AssertVec(new Vector3(0f, 15f, 0f), samples[3]);
        }

        [TestMethod]
        public void SamplePath_SampleTimeBeyondLength_ReturnsOnlyFirstPosition()
        {
            var samples = CreatePath().SamplePath(100f).ToArray();

            Assert.HasCount(1, samples);
            AssertVec(Vector3.Zero, samples[0]);
        }

        [TestMethod]
        public void SamplePath_ExactlyDividesLength_StopsAtLength()
        {
            var samples = CreatePath().SamplePath(20f).ToArray();

            Assert.HasCount(1, samples);
        }
    }
}