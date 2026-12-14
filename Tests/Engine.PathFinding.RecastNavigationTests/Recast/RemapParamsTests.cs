using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Unit tests for the internal RemapParams struct.
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class RemapParamsTests
    {
        private const int ExtLink = 0x8000; // DT_EXT_LINK

        [TestMethod]
        public void IsOnBorder_AnyFlagTrue()
        {
            Assert.IsTrue(new RemapParams(true, false, false, false).IsOnBorder);
            Assert.IsTrue(new RemapParams(false, true, false, false).IsOnBorder);
            Assert.IsTrue(new RemapParams(false, false, true, false).IsOnBorder);
            Assert.IsTrue(new RemapParams(false, false, false, true).IsOnBorder);
            Assert.IsFalse(new RemapParams(false, false, false, false).IsOnBorder);
        }

        [TestMethod]
        public void Remap_NotOnBorder_MapsVerticesOnly()
        {
            var src = new IndexedPolygon(6);
            src.SetVertex(0, 0);
            src.SetVertex(1, 1);
            src.SetVertex(2, 2);

            var tgt = new IndexedPolygon(6);
            var vremap = new int[] { 10, 11, 12, 0, 0, 0 };

            var p = new RemapParams(false, false, false, false);
            p.Remap(src, 6, vremap, tgt);

            Assert.AreEqual(10, tgt.GetVertex(0));
            Assert.AreEqual(11, tgt.GetVertex(1));
            Assert.AreEqual(12, tgt.GetVertex(2));
        }

        [TestMethod]
        public void Remap_OnBorder_MapsExternalLinksByDirection()
        {
            var src = new IndexedPolygon(6, true);
            src.SetVertex(0, 0);
            src.SetVertex(1, 1);
            src.SetVertex(2, 2);
            src.SetAdjacency(0, ExtLink | 0); // dir 0 -> IsMinX
            src.SetAdjacency(1, ExtLink | 1); // dir 1 -> IsMaxZ
            src.SetAdjacency(2, ExtLink | 4); // dir 4 -> default (false)

            var tgt = new IndexedPolygon(6, true);
            var vremap = new int[] { 10, 11, 12, 0, 0, 0 };

            // Constructor order is (isMinX, isMinZ, isMaxX, isMaxZ); enable min-X and max-Z.
            var p = new RemapParams(true, false, false, true);
            p.Remap(src, 6, vremap, tgt);

            Assert.AreEqual(10, tgt.GetVertex(0));
            Assert.AreEqual(ExtLink | 0, tgt.GetAdjacency(0));
            Assert.AreEqual(ExtLink | 1, tgt.GetAdjacency(1));
            Assert.AreEqual(-1, tgt.GetAdjacency(2)); // default direction not remapped
        }

        [TestMethod]
        public void Remap_OnBorder_SkipsNonExternalLinks()
        {
            var src = new IndexedPolygon(6, true);
            src.SetVertex(0, 0);
            src.SetVertex(1, 1);
            // adjacency stays null (-1) -> IsExternalLink false -> skipped.

            var tgt = new IndexedPolygon(6, true);
            var vremap = new int[] { 7, 8, 9, 0, 0, 0 };

            var p = new RemapParams(true, false, false, false);
            p.Remap(src, 6, vremap, tgt);

            Assert.AreEqual(7, tgt.GetVertex(0));
            Assert.AreEqual(-1, tgt.GetAdjacency(0));
        }
    }
}