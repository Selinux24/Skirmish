using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public class SegIntervalTests
    {
        [TestMethod]
        public void Properties_RoundTrip()
        {
            var seg = new SegInterval
            {
                R = 4,
                TMin = 1,
                TMax = 9,
            };

            Assert.AreEqual(4, seg.R);
            Assert.AreEqual(1, seg.TMin);
            Assert.AreEqual(9, seg.TMax);
        }

        [TestMethod]
        public void InsertInterval_IntoEmptyList()
        {
            var list = new List<SegInterval>();

            SegInterval.InsertInterval(list, 4, 10, 20, 1);

            Assert.HasCount(1, list);
            Assert.AreEqual(10, list[0].TMin);
            Assert.AreEqual(20, list[0].TMax);
            Assert.AreEqual(1, list[0].R);
        }

        [TestMethod]
        public void InsertInterval_IntoMiddle()
        {
            var list = new List<SegInterval>
            {
                new() { TMin = 0, TMax = 4 },
                new() { TMin = 8, TMax = 12 },
            };

            SegInterval.InsertInterval(list, 4, 5, 7, 2);

            Assert.HasCount(3, list);
            Assert.AreEqual(0, list[0].TMin);
            Assert.AreEqual(5, list[1].TMin);
            Assert.AreEqual(7, list[1].TMax);
            Assert.AreEqual(2, list[1].R);
            Assert.AreEqual(8, list[2].TMin);
        }

        [TestMethod]
        public void InsertInterval_AtEnd()
        {
            var list = new List<SegInterval>
            {
                new() { TMin = 0, TMax = 4 },
                new() { TMin = 8, TMax = 12 },
            };

            SegInterval.InsertInterval(list, 4, 100, 200, 3);

            Assert.HasCount(3, list);
            Assert.AreEqual(100, list[2].TMin);
            Assert.AreEqual(200, list[2].TMax);
            Assert.AreEqual(3, list[2].R);
        }

        [TestMethod]
        public void InsertInterval_RespectsMaxInts()
        {
            var list = new List<SegInterval>
            {
                new() { TMin = 0, TMax = 5 },
                new() { TMin = 6, TMax = 9 },
            };

            SegInterval.InsertInterval(list, 2, 1, 2, 3);

            Assert.HasCount(2, list);
            Assert.AreEqual(0, list[0].TMin);
        }

        [TestMethod]
        public void InsertInterval_WhenOverlappingFirst_TakesFirstSlot()
        {
            var list = new List<SegInterval>();

            SegInterval.InsertInterval(list, 4, 0, 5, 1);
            SegInterval.InsertInterval(list, 4, 2, 4, 2);

            Assert.HasCount(2, list);
            Assert.AreEqual(0, list[0].TMin);
            Assert.AreEqual(2, list[1].TMin);
        }
    }
}