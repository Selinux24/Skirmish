using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class PolyTests
    {
        [TestMethod]
        public void Defaults_AreEmpty()
        {
            var poly = new Poly();

            Assert.AreEqual(0, poly.FirstLink);
            Assert.AreEqual(0, poly.Flags);
            Assert.AreEqual(0, poly.Area);
            Assert.AreEqual(0, poly.VertCount);
            Assert.AreEqual(PolyTypes.Ground, poly.Type);
            Assert.HasCount(IndexedPolygon.DT_VERTS_PER_POLYGON, poly.Verts);
            Assert.HasCount(IndexedPolygon.DT_VERTS_PER_POLYGON, poly.Neis);
            foreach (var v in poly.Verts)
            {
                Assert.AreEqual(0, v);
            }
            foreach (var n in poly.Neis)
            {
                Assert.AreEqual(0, n);
            }
        }

        [TestMethod]
        public void Properties_AreStored()
        {
            var poly = new Poly
            {
                FirstLink = 5,
                Flags = 3,
                Area = 8,
                VertCount = 2,
                Type = PolyTypes.OffmeshConnection,
            };

            Assert.AreEqual(5, poly.FirstLink);
            Assert.AreEqual(3, poly.Flags);
            Assert.AreEqual(8, poly.Area);
            Assert.AreEqual(2, poly.VertCount);
            Assert.AreEqual(PolyTypes.OffmeshConnection, poly.Type);
        }

        [TestMethod]
        public void CreateOffMesh_StoresEndpointsAndType()
        {
            var poly = Poly.CreateOffMesh(1, 2, 4, 6);

            Assert.AreEqual(PolyTypes.OffmeshConnection, poly.Type);
            Assert.AreEqual(4, poly.Flags);
            Assert.AreEqual(6, poly.Area);
            Assert.AreEqual(2, poly.VertCount);
            Assert.AreEqual(1, poly.Verts[0]);
            Assert.AreEqual(2, poly.Verts[1]);
            Assert.AreEqual(0, poly.Verts[2]);
            Assert.AreEqual(0, poly.FirstLink);
        }

        [TestMethod]
        public void Create_CopiesVerticesAndTruncatesAtFirstNull()
        {
            var polygon = new IndexedPolygon(6, true);
            polygon.SetVertex(0, 10);
            polygon.SetVertex(1, 11);
            polygon.SetVertex(2, 12);
            polygon.SetVertex(3, 13);

            var poly = Poly.Create(polygon, 1, 2, 6);

            Assert.AreEqual(PolyTypes.Ground, poly.Type);
            Assert.AreEqual(1, poly.Flags);
            Assert.AreEqual(2, poly.Area);
            Assert.AreEqual(4, poly.VertCount);
            // Unused slots keep the polygon sentinel.
            Assert.AreSequenceEqual([10, 11, 12, 13, -1, -1], poly.Verts);
        }

        [TestMethod]
        public void Create_KeepsAllVerticesWhenNoneIsNull()
        {
            var polygon = new IndexedPolygon(6, true);
            for (int i = 0; i < 6; ++i)
            {
                polygon.SetVertex(i, i + 1);
            }

            var poly = Poly.Create(polygon, 0, 0, 6);

            Assert.AreEqual(6, poly.VertCount);
            Assert.AreSequenceEqual([1, 2, 3, 4, 5, 6], poly.Verts);
        }

        [TestMethod]
        public void Create_DecodesNullAdjacencyToZero()
        {
            var polygon = new IndexedPolygon(6, true);
            polygon.SetVertex(0, 0);
            polygon.SetVertex(1, 1);

            var poly = Poly.Create(polygon, 0, 0, 6);

            Assert.AreEqual(2, poly.VertCount);
            Assert.AreSequenceEqual([0, 0, 0, 0, 0, 0], poly.Neis);
        }

        [TestMethod]
        public void Create_DecodesNormalConnectionToIndexPlusOne()
        {
            var polygon = new IndexedPolygon(6, true);
            polygon.SetVertex(0, 0);
            polygon.SetAdjacency(0, 2);

            var poly = Poly.Create(polygon, 0, 0, 6);

            Assert.AreEqual(3, poly.Neis[0]);
        }

        [TestMethod]
        public void Create_DecodesPortalDirections()
        {
            var polygon = new IndexedPolygon(6, true);
            polygon.SetVertex(0, 0);
            polygon.SetAdjacency(0, Edge.DT_EXT_LINK);
            polygon.SetAdjacency(1, Edge.DT_EXT_LINK | 1);
            polygon.SetAdjacency(2, Edge.DT_EXT_LINK | 2);
            polygon.SetAdjacency(3, Edge.DT_EXT_LINK | 3);
            polygon.SetAdjacency(4, Edge.DT_EXT_LINK | Edge.DT_PORTAL_FLAG);
            polygon.SetAdjacency(5, 5);

            var poly = Poly.Create(polygon, 0, 0, 6);

            Assert.AreEqual(Edge.DT_EXT_LINK | 4, poly.Neis[0]);
            Assert.AreEqual(Edge.DT_EXT_LINK | 2, poly.Neis[1]);
            Assert.AreEqual(Edge.DT_EXT_LINK, poly.Neis[2]);
            Assert.AreEqual(Edge.DT_EXT_LINK | 6, poly.Neis[3]);
            Assert.AreEqual(0, poly.Neis[4]);
            Assert.AreEqual(6, poly.Neis[5]);
        }

        [TestMethod]
        public void GetNeighbourDir_ReturnsLowByte()
        {
            var poly = new Poly();
            poly.Neis[0] = Edge.DT_EXT_LINK | 4;
            poly.Neis[1] = 0;

            Assert.AreEqual(4, poly.GetNeighbourDir(0));
            Assert.AreEqual(0, poly.GetNeighbourDir(1));
        }

        [TestMethod]
        public void NeighbourIsExternalLink_ChecksDecodedFlags()
        {
            var poly = new Poly();
            poly.Neis[0] = Edge.DT_EXT_LINK;
            poly.Neis[1] = 0;
            poly.Neis[2] = -1;

            Assert.IsTrue(poly.NeighbourIsExternalLink(0));
            Assert.IsFalse(poly.NeighbourIsExternalLink(1));
            Assert.IsFalse(poly.NeighbourIsExternalLink(2));
        }

        [TestMethod]
        public void ToString_IncludesAllFields()
        {
            var poly = new Poly
            {
                FirstLink = 1,
                Flags = 2,
                Area = 3,
                VertCount = 2,
                Type = PolyTypes.Ground,
            };
            poly.Verts[0] = 4;
            poly.Verts[1] = 5;
            poly.Neis[0] = 6;
            poly.Neis[1] = 7;

            Assert.AreEqual("FirstLink 1; Flags 2; Area: 3; Type: Ground; Verts 4,5; Neis: 6,7", poly.ToString());
        }
    }
}