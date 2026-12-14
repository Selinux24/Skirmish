using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Unit tests for the internal Span class.
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class SpanTests
    {
        [TestMethod]
        public void Initialize_SetsAllFields()
        {
            var next = new Span();
            var s = new Span();

            s.Initialize(2, 7, (AreaTypes)1, next);

            Assert.AreEqual(2, s.Min);
            Assert.AreEqual(7, s.Max);
            Assert.AreEqual((AreaTypes)1, s.Area);
            Assert.AreSame(next, s.Next);
        }

        [TestMethod]
        public void Merge_WithNull_IsNoOp()
        {
            var s = new Span();
            s.Initialize(0, 5, (AreaTypes)1);

            s.Merge(null, 0);

            Assert.AreEqual(0, s.Min);
            Assert.AreEqual(5, s.Max);
            Assert.AreEqual((AreaTypes)1, s.Area);
        }

        [TestMethod]
        public void Merge_SameArea_ExpandsRangeOnly()
        {
            var s = new Span();
            s.Initialize(0, 5, (AreaTypes)1);

            var other = new Span();
            other.Initialize(-2, 8, (AreaTypes)1);

            s.Merge(other, 0);

            Assert.AreEqual(-2, s.Min);
            Assert.AreEqual(8, s.Max);
            Assert.AreEqual((AreaTypes)1, s.Area);
        }

        [TestMethod]
        public void Merge_DifferentAreaWithinThreshold_MergesArea()
        {
            var s = new Span();
            s.Initialize(0, 5, (AreaTypes)1);

            var other = new Span();
            other.Initialize(0, 5, (AreaTypes)2);

            s.Merge(other, 0);

            Assert.AreEqual((AreaTypes)2, s.Area);
        }

        [TestMethod]
        public void Merge_DifferentAreaBeyondThreshold_KeepsArea()
        {
            var s = new Span();
            s.Initialize(0, 5, (AreaTypes)1);

            // other.Max is lower, so the merged Max stays 5 and |5 - 0| = 5 > threshold.
            var other = new Span();
            other.Initialize(0, 0, (AreaTypes)2);

            s.Merge(other, 1);

            Assert.AreEqual((AreaTypes)1, s.Area);
            Assert.AreEqual(5, s.Max);
        }

        [TestMethod]
        public void FindMinimumHeight_NullNeighbor_UsesMinusInfinity()
        {
            var s = new Span();
            s.Initialize(0, 5, (AreaTypes)1);

            var (minh, amin, amax) = s.FindMinimumHeight(null, 10, 2, 100, 100, 0);

            // bot = 5, neighbour from -infinity: -climb - bot = -2 - 5 = -7.
            Assert.AreEqual(-7, minh);
            Assert.AreEqual(100, amin);
            Assert.AreEqual(0, amax);
        }

        [TestMethod]
        public void FindMinimumHeight_AccessibleNeighbor_UpdatesMinAndMax()
        {
            var s = new Span();
            s.Initialize(0, 5, (AreaTypes)1);

            var neighbor = new Span();
            neighbor.Initialize(6, 8, (AreaTypes)1);

            var (minh, amin, amax) = s.FindMinimumHeight(neighbor, 1, 10, 100, 100, 0);

            // Neighbor top 8 within climb (|8-5|=3 <= 10) -> amin=8, amax=8, minh=3.
            Assert.AreEqual(3, minh);
            Assert.AreEqual(8, amin);
            Assert.AreEqual(8, amax);
        }

        [TestMethod]
        public void FindMinimumHeight_TooclimbSkipsNeighbour()
        {
            var s = new Span();
            s.Initialize(0, 0, (AreaTypes)1);

            var neighbor = new Span();
            neighbor.Initialize(10, 12, (AreaTypes)1);

            var (minh, amin, amax) = s.FindMinimumHeight(neighbor, 1, 3, 100, 100, 0);

            // |12-0| > climb -> neighbour skipped; pre-check gives -climb - bot = -3.
            Assert.AreEqual(-3, minh);
            Assert.AreEqual(100, amin);
            Assert.AreEqual(0, amax);
        }

        [TestMethod]
        public void ToString_WithoutNext()
        {
            var s = new Span();
            s.Initialize(1, 4, (AreaTypes)3);

            Assert.Contains("Min 1", s.ToString());
            Assert.Contains("Max 4", s.ToString());
            Assert.DoesNotContain("Next =>", s.ToString());
        }

        [TestMethod]
        public void ToString_WithNext_IncludesNext()
        {
            var next = new Span();
            next.Initialize(5, 9, (AreaTypes)0);

            var s = new Span();
            s.Initialize(1, 4, (AreaTypes)3, next);

            Assert.Contains("Next =>", s.ToString());
        }
    }
}