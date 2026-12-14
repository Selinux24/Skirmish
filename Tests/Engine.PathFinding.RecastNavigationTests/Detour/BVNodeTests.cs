using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class BVNodeTests
    {
        [TestMethod]
        public void Properties_SetAndGet()
        {
            var node = new BVNode
            {
                BMin = new Vector3I(1, 2, 3),
                BMax = new Vector3I(4, 5, 6),
                I = 7,
            };
            Assert.AreEqual(new Vector3I(1, 2, 3), node.BMin);
            Assert.AreEqual(new Vector3I(4, 5, 6), node.BMax);
            Assert.AreEqual(7, node.I);
        }

        [TestMethod]
        public void ToString_ContainsRegionId()
        {
            var node = new BVNode { I = 9 };
            Assert.Contains("Region Id: 9", node.ToString());
            Assert.Contains("BVNode", node.ToString());
        }
    }
}