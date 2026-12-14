using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class BVItemTests
    {
        private static BVItem Mk(int bx, int by, int bz, int mx, int my, int mz, int i)
            => new()
            {
                BMin = new Vector3I(bx, by, bz),
                BMax = new Vector3I(mx, my, mz),
                I = i,
            };

        [TestMethod]
        public void CompareX_BelowOnMin_ReturnsMinusOne()
            => Assert.AreEqual(-1, new BVItem.CompareX().Compare(Mk(0, 0, 0, 0, 0, 0, 0), Mk(5, 0, 0, 5, 0, 0, 0)));

        [TestMethod]
        public void CompareX_AboveOnMin_ReturnsOne()
            => Assert.AreEqual(1, new BVItem.CompareX().Compare(Mk(5, 0, 0, 5, 0, 0, 0), Mk(0, 0, 0, 5, 0, 0, 0)));

        [TestMethod]
        public void CompareX_BelowOnMax_ReturnsMinusOne()
            => Assert.AreEqual(-1, new BVItem.CompareX().Compare(Mk(5, 0, 0, 1, 0, 0, 0), Mk(5, 0, 0, 5, 0, 0, 0)));

        [TestMethod]
        public void CompareX_AboveOnMax_ReturnsOne()
            => Assert.AreEqual(1, new BVItem.CompareX().Compare(Mk(5, 0, 0, 5, 0, 0, 0), Mk(5, 0, 0, 1, 0, 0, 0)));

        [TestMethod]
        public void CompareX_BelowOnIndex_ReturnsMinusOne()
            => Assert.AreEqual(-1, new BVItem.CompareX().Compare(Mk(5, 0, 0, 5, 0, 0, 0), Mk(5, 0, 0, 5, 0, 0, 1)));

        [TestMethod]
        public void CompareX_AboveOnIndex_ReturnsOne()
            => Assert.AreEqual(1, new BVItem.CompareX().Compare(Mk(5, 0, 0, 5, 0, 0, 5), Mk(5, 0, 0, 5, 0, 0, 0)));

        [TestMethod]
        public void CompareX_Equal_ReturnsZero()
            => Assert.AreEqual(0, new BVItem.CompareX().Compare(Mk(5, 1, 2, 6, 7, 8, 3), Mk(5, 1, 2, 6, 7, 8, 3)));

        [TestMethod]
        public void CompareY_BelowOnMin_ReturnsMinusOne()
            => Assert.AreEqual(-1, new BVItem.CompareY().Compare(Mk(0, 0, 0, 0, 0, 0, 0), Mk(0, 5, 0, 0, 5, 0, 0)));

        [TestMethod]
        public void CompareY_AboveOnMin_ReturnsOne()
            => Assert.AreEqual(1, new BVItem.CompareY().Compare(Mk(0, 5, 0, 0, 5, 0, 0), Mk(0, 0, 0, 0, 5, 0, 0)));

        [TestMethod]
        public void CompareY_BelowOnMax_ReturnsMinusOne()
            => Assert.AreEqual(-1, new BVItem.CompareY().Compare(Mk(0, 5, 0, 0, 1, 0, 0), Mk(0, 5, 0, 0, 5, 0, 0)));

        [TestMethod]
        public void CompareY_AboveOnMax_ReturnsOne()
            => Assert.AreEqual(1, new BVItem.CompareY().Compare(Mk(0, 5, 0, 0, 5, 0, 0), Mk(0, 5, 0, 0, 1, 0, 0)));

        [TestMethod]
        public void CompareY_BelowOnIndex_ReturnsMinusOne()
            => Assert.AreEqual(-1, new BVItem.CompareY().Compare(Mk(0, 5, 0, 0, 5, 0, 0), Mk(0, 5, 0, 0, 5, 0, 1)));

        [TestMethod]
        public void CompareY_AboveOnIndex_ReturnsOne()
            => Assert.AreEqual(1, new BVItem.CompareY().Compare(Mk(0, 5, 0, 0, 5, 0, 5), Mk(0, 5, 0, 0, 5, 0, 0)));

        [TestMethod]
        public void CompareY_Equal_ReturnsZero()
            => Assert.AreEqual(0, new BVItem.CompareY().Compare(Mk(5, 1, 2, 6, 7, 8, 3), Mk(5, 1, 2, 6, 7, 8, 3)));

        [TestMethod]
        public void CompareZ_BelowOnMin_ReturnsMinusOne()
            => Assert.AreEqual(-1, new BVItem.CompareZ().Compare(Mk(0, 0, 0, 0, 0, 0, 0), Mk(0, 0, 5, 0, 0, 5, 0)));

        [TestMethod]
        public void CompareZ_AboveOnMin_ReturnsOne()
            => Assert.AreEqual(1, new BVItem.CompareZ().Compare(Mk(0, 0, 5, 0, 0, 5, 0), Mk(0, 0, 0, 0, 0, 5, 0)));

        [TestMethod]
        public void CompareZ_BelowOnMax_ReturnsMinusOne()
            => Assert.AreEqual(-1, new BVItem.CompareZ().Compare(Mk(0, 0, 5, 0, 0, 1, 0), Mk(0, 0, 5, 0, 0, 5, 0)));

        [TestMethod]
        public void CompareZ_AboveOnMax_ReturnsOne()
            => Assert.AreEqual(1, new BVItem.CompareZ().Compare(Mk(0, 0, 5, 0, 0, 5, 0), Mk(0, 0, 5, 0, 0, 1, 0)));

        [TestMethod]
        public void CompareZ_BelowOnIndex_ReturnsMinusOne()
            => Assert.AreEqual(-1, new BVItem.CompareZ().Compare(Mk(0, 0, 5, 0, 0, 5, 0), Mk(0, 0, 5, 0, 0, 5, 1)));

        [TestMethod]
        public void CompareZ_AboveOnIndex_ReturnsOne()
            => Assert.AreEqual(1, new BVItem.CompareZ().Compare(Mk(0, 0, 5, 0, 0, 5, 5), Mk(0, 0, 5, 0, 0, 5, 0)));

        [TestMethod]
        public void CompareZ_Equal_ReturnsZero()
            => Assert.AreEqual(0, new BVItem.CompareZ().Compare(Mk(5, 1, 2, 6, 7, 8, 3), Mk(5, 1, 2, 6, 7, 8, 3)));

        [TestMethod]
        public void StaticComparers_AreInitialized()
        {
            Assert.IsNotNull(BVItem.XComparer);
            Assert.IsNotNull(BVItem.YComparer);
            Assert.IsNotNull(BVItem.ZComparer);
            Assert.AreEqual(-1, BVItem.XComparer.Compare(Mk(0, 0, 0, 0, 0, 0, 0), Mk(5, 0, 0, 5, 0, 0, 0)));
        }

        [TestMethod]
        public void Properties_SetAndGet()
        {
            var item = new BVItem
            {
                BMin = new Vector3I(1, 2, 3),
                BMax = new Vector3I(4, 5, 6),
                I = 7,
            };
            Assert.AreEqual(new Vector3I(1, 2, 3), item.BMin);
            Assert.AreEqual(new Vector3I(4, 5, 6), item.BMax);
            Assert.AreEqual(7, item.I);
        }

        [TestMethod]
        public void CalcDetailBounds_ScalesByQuantFactor()
        {
            var item = new BVItem();
            var dm = new PolyMeshIndices(0, 2, 0, 0);
            var verts = new List<Vector3> { new(0, 0, 0), new(2, 4, 6) };
            item.CalcDetailBounds(dm, verts, new Vector3(0, 0, 0), 1.0f);

            Assert.AreEqual(new Vector3I(0, 0, 0), item.BMin);
            Assert.AreEqual(new Vector3I(2, 4, 6), item.BMax);
        }

        [TestMethod]
        public void CalcDetailBounds_ClampsNegativeToZero()
        {
            var item = new BVItem();
            var dm = new PolyMeshIndices(0, 2, 0, 0);
            var verts = new List<Vector3> { new(0, 0, 0), new(1, 1, 1) };
            item.CalcDetailBounds(dm, verts, new Vector3(5, 5, 5), 1.0f);

            Assert.AreEqual(new Vector3I(0, 0, 0), item.BMin);
            Assert.AreEqual(new Vector3I(0, 0, 0), item.BMax);
        }

        [TestMethod]
        public void CalcPolygonBounds_ComputesMinMaxAndRemapsY()
        {
            var item = new BVItem
            {
                BMin = new Vector3I(0, 3, 0),
                BMax = new Vector3I(0, 7, 0),
            };
            var verts = new Vector3I[] { new(5, 1, 2), new(6, 9, 3) };
            var poly = new IndexedPolygon(6);
            poly.SetVertex(0, 0);
            poly.SetVertex(1, 1);

            item.CalcPolygonBounds(poly, 2, verts, 1.0f, 1.0f);

            Assert.AreEqual(new Vector3I(5, 3, 2), item.BMin);
            Assert.AreEqual(new Vector3I(6, 7, 3), item.BMax);
        }

        [TestMethod]
        public void CalcPolygonBounds_BreaksOnNullVertex()
        {
            var item = new BVItem();
            var verts = new Vector3I[] { new(4, 4, 4) };
            var poly = new IndexedPolygon(3);
            poly.SetVertex(0, 0);
            // vertex 1 stays null (RC_MESH_NULL_IDX)

            item.CalcPolygonBounds(poly, 3, verts, 1.0f, 1.0f);

            Assert.AreEqual(new Vector3I(4, 0, 4), item.BMin);
            Assert.AreEqual(new Vector3I(4, 0, 4), item.BMax);
        }

        [TestMethod]
        public void ToString_ContainsRegionId()
        {
            var item = Mk(1, 2, 3, 4, 5, 6, 9);
            Assert.Contains("Region Id: 9", item.ToString());
        }
    }
}