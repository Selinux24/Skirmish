using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Test class for CompactCell unit tests
    /// </summary>
    [TestClass]
    public sealed class CompactCellTests
    {
        [TestMethod]
        public void Default_HasExpectedValues()
        {
            var cc = CompactCell.Default;

            Assert.AreEqual(24, cc.Index);
            Assert.AreEqual(8, cc.Count);
        }

        [TestMethod]
        public void Properties_SetAndGet()
        {
            var cc = new CompactCell { Index = 5, Count = 3 };

            Assert.AreEqual(5, cc.Index);
            Assert.AreEqual(3, cc.Count);
        }

        [TestMethod]
        public void ToString_ReportsIndexAndCount()
        {
            var cc = new CompactCell { Index = 1, Count = 2 };

            Assert.Contains("Index 1", cc.ToString());
            Assert.Contains("Count 2", cc.ToString());
        }
    }
}