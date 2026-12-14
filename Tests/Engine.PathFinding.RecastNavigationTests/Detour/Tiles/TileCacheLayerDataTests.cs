using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class TileCacheLayerDataTests
    {
        [TestMethod]
        public void Empty_HasNullArrays()
        {
            var data = TileCacheLayerData.Empty;

            Assert.IsNull(data.Heights);
            Assert.IsNull(data.Areas);
            Assert.IsNull(data.Connections);
            Assert.AreEqual("Empty;", data.ToString());
        }

        [TestMethod]
        public void Fields_RoundTrip()
        {
            var data = new TileCacheLayerData
            {
                Heights = [0, 1, 2],
                Areas = [AreaTypes.RC_WALKABLE_AREA, AreaTypes.RC_NULL_AREA],
                Connections = [1, 0],
            };

            Assert.HasCount(3, data.Heights);
            Assert.HasCount(2, data.Areas);
            Assert.HasCount(2, data.Connections);
        }

        [TestMethod]
        public void ToString_CountsUsableEntries()
        {
            var data = new TileCacheLayerData
            {
                Heights = [0, 0xff, 0],                                                          // 2 usable (not 0xff)
                Areas = [AreaTypes.RC_WALKABLE_AREA, AreaTypes.RC_NULL_AREA, AreaTypes.RC_WALKABLE_AREA], // 2 usable
                Connections = [1, 0, 2],                                                       // 2 usable (not 0)
            };

            string s = data.ToString();

            Assert.Contains("Heights 2", s);
            Assert.Contains("Areas 2", s);
            Assert.Contains("Connections 2", s);
        }
    }
}