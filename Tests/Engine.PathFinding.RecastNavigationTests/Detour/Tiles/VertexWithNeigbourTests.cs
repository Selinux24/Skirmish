using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class VertexWithNeigbourTests
    {
        // Direction mask of the neighbour encoding (0xf8).
        private const int DirMask = 0xf8;

        [TestMethod]
        public void Constructors_CopyAndAssignComponents()
        {
            var a = new VertexWithNeigbour(1, 2, 3, 4);
            var b = new VertexWithNeigbour(a);

            Assert.AreEqual(1, b.X);
            Assert.AreEqual(2, b.Y);
            Assert.AreEqual(3, b.Z);
            Assert.AreEqual(4, b.Nei);

            b.X = 9;
            b.Nei = 10;
            Assert.AreEqual(9, b.X);
            Assert.AreEqual(10, b.Nei);
        }

        [TestMethod]
        public void CalculatePortalFlag_UsesDirectionWhenNeighbourIsDirectional()
        {
            Assert.AreEqual(Edge.DT_PORTAL_FLAG,
                new VertexWithNeigbour(0, 0, 0, VertexWithNeigbour.DT_NEI_PORTAL_MASK).CalculatePortalFlag(),
                "The full portal mask means no direction.");

            Assert.AreEqual(2, new VertexWithNeigbour(0, 0, 0, DirMask + 2).CalculatePortalFlag());

            Assert.AreEqual(Edge.DT_PORTAL_FLAG, new VertexWithNeigbour(0, 0, 0, 10).CalculatePortalFlag(),
                "Values below the direction mask fall back to the portal flag.");
        }

        [TestMethod]
        public void ReadPortalRegion_ReportsConnectionsAndPortals()
        {
            Assert.IsFalse(VertexWithNeigbour.ReadPortalRegion(1, 0, out _), "A direction bit means a real connection.");

            Assert.IsTrue(VertexWithNeigbour.ReadPortalRegion(0, 0, out int regionId));
            Assert.AreEqual(LayerMonotoneRegion.NULL_ID, regionId, "No connection and no portal.");

            // Lower nibble 2 (no dir-0 connection), portal bit 0 in the upper nibble.
            Assert.IsTrue(VertexWithNeigbour.ReadPortalRegion(0x12, 0, out regionId));
            Assert.AreEqual(DirMask, regionId);

            // Portal bit 1 with no dir-1 connection.
            Assert.IsTrue(VertexWithNeigbour.ReadPortalRegion(0x20, 1, out regionId));
            Assert.AreEqual(DirMask + 1, regionId);
        }

        [TestMethod]
        public void GetPortalCount_CountsLowNibbleBits()
        {
            Assert.AreEqual(0, VertexWithNeigbour.GetPortalCount(0));
            Assert.AreEqual(2, VertexWithNeigbour.GetPortalCount(0x3));
            Assert.AreEqual(4, VertexWithNeigbour.GetPortalCount(0xf));
            Assert.AreEqual(1, VertexWithNeigbour.GetPortalCount(0x21), "Only the low four bits count.");
        }

        [TestMethod]
        public void ToString_FormatsAllComponents()
        {
            Assert.AreEqual("X: 1; Y: 2; Z: 3; Nei: 4", new VertexWithNeigbour(1, 2, 3, 4).ToString());
        }
    }
}