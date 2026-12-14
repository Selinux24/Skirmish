using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class TileCacheLayerHeaderTests
    {
        [TestMethod]
        public void Default_IsEmptyAndInvalid()
        {
            var header = default(TileCacheLayerHeader);

            Assert.AreEqual("Empty;", header.ToString());
            Assert.IsFalse(header.IsValid(), "Default magic and version do not validate.");
        }

        [TestMethod]
        public void New_IsValid()
        {
            var header = new TileCacheLayerHeader();

            Assert.IsTrue(header.IsValid());
            Assert.AreEqual("tx 000; ty 000; tlayer 000;", header.ToString());
        }

        [TestMethod]
        public void SettableProperties_RoundTrip()
        {
            var header = new TileCacheLayerHeader
            {
                TX = 2,
                TY = 3,
                TLayer = 1,
                Width = 8,
                Height = 8,
                HMin = -1,
                HMax = 5,
                MinX = 0,
                MaxX = 7,
                MinY = 0,
                MaxY = 7,
            };

            Assert.AreEqual(2, header.TX);
            Assert.AreEqual(3, header.TY);
            Assert.AreEqual(1, header.TLayer);
            Assert.AreEqual(8, header.Width);
            Assert.AreEqual(8, header.Height);
            Assert.AreEqual(-1, header.HMin);
            Assert.AreEqual(5, header.HMax);
            Assert.AreEqual(0, header.MinX);
            Assert.AreEqual(7, header.MaxX);
            Assert.AreEqual(0, header.MinY);
            Assert.AreEqual(7, header.MaxY);
            Assert.AreEqual("tx 002; ty 003; tlayer 001;", header.ToString());
        }

        [TestMethod]
        public void GetTightTileBounds_ComputesSubRegion()
        {
            var header = new TileCacheLayerHeader
            {
                Bounds = new BoundingBox(new Vector3(0, 0, 0), new Vector3(8, 2, 8)),
                MinX = 1,
                MaxX = 2,
                MinY = 1,
                MaxY = 2,
            };

            var bounds = header.GetTightTileBounds(1f);

            Assert.AreEqual(1f, bounds.Minimum.X);
            Assert.AreEqual(0f, bounds.Minimum.Y);
            Assert.AreEqual(1f, bounds.Minimum.Z);
            Assert.AreEqual(3f, bounds.Maximum.X);
            Assert.AreEqual(2f, bounds.Maximum.Y);
            Assert.AreEqual(3f, bounds.Maximum.Z);
        }
    }
}