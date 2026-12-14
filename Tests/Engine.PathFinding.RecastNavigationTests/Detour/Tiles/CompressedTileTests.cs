using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [TestClass]
    public sealed class CompressedTileTests
    {
        [TestMethod]
        public void SettersAndGetters_RoundTrip()
        {
            var tile = new CompressedTile
            {
                Header = new TileCacheLayerHeader { TX = 2, TY = 3, TLayer = 1 },
                Data = TileCacheLayerData.Empty,
                Salt = 7,
                Flags = CompressedTileFlagTypes.Free,
                Next = new CompressedTile { Salt = 9 },
            };

            Assert.AreEqual(2, tile.Header.TX);
            Assert.AreEqual(3, tile.Header.TY);
            Assert.AreEqual(1, tile.Header.TLayer);
            Assert.AreEqual(TileCacheLayerData.Empty, tile.Data);
            Assert.AreEqual(7, tile.Salt);
            Assert.AreEqual(CompressedTileFlagTypes.Free, tile.Flags);
            Assert.AreEqual(9, tile.Next.Salt);
        }

        [TestMethod]
        public void Flags_NoneByDefault()
        {
            var tile = new CompressedTile();

            Assert.AreEqual(CompressedTileFlagTypes.None, tile.Flags);
            Assert.IsNull(tile.Data.Heights);
            Assert.IsNull(tile.Next);
        }

        [TestMethod]
        public void ToString_ReportsTileFields()
        {
            var tile = new CompressedTile
            {
                Header = new TileCacheLayerHeader { TX = 4, TY = 6 },
                Salt = 5,
                Flags = CompressedTileFlagTypes.Free,
                Next = new CompressedTile { Header = new TileCacheLayerHeader { TX = 11 } },
            };

            string text = tile.ToString();

            Assert.Contains("Salt 5", text);
            Assert.Contains("Flags Free", text);
            Assert.Contains("tx 004", text);
            Assert.Contains("tx 011", text);
        }

        [TestMethod]
        public void ToString_NullNext_IsSafe()
        {
            var tile = new CompressedTile { Salt = 3 };

            // A null Next must not throw when reporting the tile.
            Assert.Contains("Salt 3", tile.ToString());
        }
    }
}