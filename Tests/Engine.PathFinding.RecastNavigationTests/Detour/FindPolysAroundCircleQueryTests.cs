using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class FindPolysAroundCircleQueryTests
    {
        [TestMethod]
        public void Properties_SetAndGet()
        {
            var q = new FindPolysAroundCircleQuery(new Vector3(1, 2, 3), 4.0f)
            {
                Center = new Vector3(5, 6, 7),
                Radius = 8.0f,
            };
            Assert.AreEqual(new Vector3(5, 6, 7), q.Center);
            Assert.AreEqual(8.0f, q.Radius);
        }

        [TestMethod]
        public void Contains_NearSegment_ReturnsTrue()
        {
            var q = new FindPolysAroundCircleQuery(new Vector3(0, 0, 0), 2.0f);
            Assert.IsTrue(q.Contains(new Vector3(1, 0, 0), new Vector3(1, 0, 1)));
        }

        [TestMethod]
        public void Contains_FarSegment_ReturnsFalse()
        {
            var q = new FindPolysAroundCircleQuery(new Vector3(0, 0, 0), 2.0f);
            Assert.IsFalse(q.Contains(new Vector3(10, 0, 10), new Vector3(10, 0, 11)));
        }
    }
}