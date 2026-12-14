using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class PolyDetailTests
    {
        [TestMethod]
        public void Default_IsEmpty()
        {
            var detail = new PolyDetail();

            Assert.AreEqual(0, detail.VertBase);
            Assert.AreEqual(0, detail.TriBase);
            Assert.AreEqual(0, detail.VertCount);
            Assert.AreEqual(0, detail.TriCount);
        }

        [TestMethod]
        public void Properties_AreStored()
        {
            var detail = new PolyDetail
            {
                VertBase = 3,
                TriBase = 7,
                VertCount = 4,
                TriCount = 2,
            };

            Assert.AreEqual(3, detail.VertBase);
            Assert.AreEqual(7, detail.TriBase);
            Assert.AreEqual(4, detail.VertCount);
            Assert.AreEqual(2, detail.TriCount);
        }

        [TestMethod]
        public void Properties_CanBeUpdated()
        {
            var detail = new PolyDetail
            {
                VertBase = 10,
                TriBase = 20,
                VertCount = 30,
                TriCount = 40
            };

            Assert.AreEqual(10, detail.VertBase);
            Assert.AreEqual(20, detail.TriBase);
            Assert.AreEqual(30, detail.VertCount);
            Assert.AreEqual(40, detail.TriCount);
        }

        [TestMethod]
        public void ToString_IncludesAllFields()
        {
            var detail = new PolyDetail
            {
                VertBase = 3,
                TriBase = 7,
                VertCount = 4,
                TriCount = 2,
            };

            Assert.AreEqual("VertBase 3; TriBase 7; VertCount 4; TriCount 2;", detail.ToString());
        }

        [TestMethod]
        public void ToString_UsesCurrentValues()
        {
            var detail = new PolyDetail
            {
                VertCount = 5
            };

            Assert.Contains("VertCount 5", detail.ToString());
        }
    }
}