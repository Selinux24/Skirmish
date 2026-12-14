using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class LinkTests
    {
        [TestMethod]
        public void Properties_StoreAndQueryValues()
        {
            var link = new Link
            {
                NRef = 1,
                Next = 2,
                Edge = 3,
                Side = 4,
                BMin = 5,
                BMax = 6,
            };

            Assert.AreEqual(1, link.NRef);
            Assert.AreEqual(2, link.Next);
            Assert.AreEqual(3, link.Edge);
            Assert.AreEqual(4, link.Side);
            Assert.AreEqual(5, link.BMin);
            Assert.AreEqual(6, link.BMax);
        }

        [TestMethod]
        public void ExcedBoundaries_ReturnsTrueOnlyForFullEdge()
        {
            Assert.IsTrue(new Link { BMin = 0, BMax = 255 }.ExcedBoundaries());
            Assert.IsFalse(new Link { BMin = 1, BMax = 255 }.ExcedBoundaries());
            Assert.IsFalse(new Link { BMin = 0, BMax = 128 }.ExcedBoundaries());
        }

        [TestMethod]
        public void ToString_ReportsAllFields()
        {
            var link = new Link { NRef = 1, Next = 2, Edge = 3, Side = 4, BMin = 5, BMax = 255 };

            Assert.AreEqual("Ref 1; Next 2; Edge 3; Side 4; BMin 5; BMax 255;", link.ToString());
        }
    }
}