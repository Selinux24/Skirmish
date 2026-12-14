using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class CollectPolysQueryTests
    {
        [TestMethod]
        public void Process_NullRefs_IsNoOp()
        {
            var polys = new int[4];
            new CollectPolysQuery(polys, 4).Process(null, null);
            Assert.AreSequenceEqual([0, 0, 0, 0], polys);
        }

        [TestMethod]
        public void Process_EmptyRefs_IsNoOp()
        {
            var polys = new int[4];
            new CollectPolysQuery(polys, 4).Process(null, []);
            Assert.AreSequenceEqual([0, 0, 0, 0], polys);
        }

        [TestMethod]
        public void Process_Fits_CopiesAll()
        {
            var polys = new int[5];
            new CollectPolysQuery(polys, 5).Process(null, [1, 2, 3]);
            Assert.AreSequenceEqual([1, 2, 3, 0, 0], polys);
        }

        [TestMethod]
        public void Process_ExceedsMax_CapsAndNextIsNoOp()
        {
            var polys = new int[2];
            var q = new CollectPolysQuery(polys, 2);
            q.Process(null, [1, 2, 3]);
            Assert.AreSequenceEqual([1, 2], polys);

            q.Process(null, [4, 5]);
            Assert.AreSequenceEqual([1, 2], polys);
        }
    }
}