using System.Linq;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class TileRefTests
    {
        private static TileRef MakeTile(int index, Vector3[] verts, int[] vertIndices, int firstLink, PolyTypes type)
        {
            var poly = new Poly
            {
                VertCount = vertIndices.Length,
                FirstLink = firstLink,
                Type = type,
            };
            System.Array.Copy(vertIndices, poly.Verts, vertIndices.Length);

            return new TileRef
            {
                Ref = index,
                Tile = new MeshTile { Verts = verts },
                Poly = poly,
            };
        }

        [TestMethod]
        public void Null_ReturnsEmptyTileRef()
        {
            var tile = TileRef.Null;

            Assert.AreEqual(0, tile.Ref);
            Assert.IsNull(tile.Tile);
            Assert.IsNull(tile.Poly);
        }

        [TestMethod]
        public void IteratePolygonLinks_TraversesLinkChain()
        {
            var tileRef = MakeTile(1, [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(2, 0, 0)], [0, 1, 2], 0, PolyTypes.Ground);
            tileRef.Tile.Links = [
                new Link { NRef = 10, Edge = 0, Next = 1 },
                new Link { NRef = 11, Edge = 1, Next = MeshTile.DT_NULL_LINK },
            ];

            Assert.HasCount(2, tileRef.IteratePolygonLinks());
            Assert.AreEqual(10, tileRef.IteratePolygonLinks().First().NRef);
            Assert.AreEqual(11, tileRef.IteratePolygonLinks().Last().NRef);
        }

        [TestMethod]
        public void IteratePolygonLinks_NoLinks_IsEmpty()
        {
            var tileRef = MakeTile(1, [new Vector3(0, 0, 0)], [0], MeshTile.DT_NULL_LINK, PolyTypes.Ground);

            Assert.IsEmpty(tileRef.IteratePolygonLinks());
        }

        [TestMethod]
        public void GetPolyVertices_UsesPolygonVertexIndices()
        {
            var tileRef = MakeTile(1,
                [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(2, 0, 0), new Vector3(3, 0, 0)],
                [1, 2, 3],
                MeshTile.DT_NULL_LINK,
                PolyTypes.Ground);

            var verts = tileRef.GetPolyVertices();

            Assert.HasCount(3, verts);
            Assert.AreEqual(1f, verts[0].X);
            Assert.AreEqual(3f, verts[2].X);
        }

        [TestMethod]
        public void GetPortalPoints_NoLinkToTarget_Fails()
        {
            var from = MakeTile(1, [new Vector3(0, 0, 0), new Vector3(1, 0, 0)], [0, 1], MeshTile.DT_NULL_LINK, PolyTypes.Ground);
            var to = MakeTile(5, [new Vector3(0, 0, 0), new Vector3(1, 0, 0)], [0, 1], MeshTile.DT_NULL_LINK, PolyTypes.Ground);

            Status status = TileRef.GetPortalPoints(from, to, out Vector3 left, out Vector3 right);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, status);
            Assert.AreEqual(Vector3.Zero, left);
            Assert.AreEqual(Vector3.Zero, right);
        }

        [TestMethod]
        public void GetPortalPoints_FullEdge_ReturnsEdgeVertices()
        {
            var from = MakeTile(1, [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1)], [0, 1, 2], 0, PolyTypes.Ground);
            from.Tile.Links = [new Link { NRef = 5, Edge = 0, Side = 0xff, BMin = 0, BMax = 255, Next = MeshTile.DT_NULL_LINK }];
            var to = MakeTile(5, [new Vector3(0, 0, 0), new Vector3(1, 0, 0)], [0, 1], MeshTile.DT_NULL_LINK, PolyTypes.Ground);

            Status status = TileRef.GetPortalPoints(from, to, out Vector3 left, out Vector3 right);

            Assert.AreEqual(Status.DT_SUCCESS, status);
            Assert.AreEqual(Vector3.Zero, left);
            Assert.AreEqual(1f, right.X);
        }

        [TestMethod]
        public void GetPortalPoints_ClampedLink_LerpsAlongEdge()
        {
            var from = MakeTile(1, [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1)], [0, 1, 2], 0, PolyTypes.Ground);
            from.Tile.Links = [new Link { NRef = 5, Edge = 0, Side = 0x01, BMin = 64, BMax = 191, Next = MeshTile.DT_NULL_LINK }];
            var to = MakeTile(5, [new Vector3(0, 0, 0), new Vector3(1, 0, 0)], [0, 1], MeshTile.DT_NULL_LINK, PolyTypes.Ground);

            Status status = TileRef.GetPortalPoints(from, to, out Vector3 left, out Vector3 right);

            Assert.AreEqual(Status.DT_SUCCESS, status);
            Assert.AreEqual(64f / 255f, left.X, 1e-4);
            Assert.AreEqual(191f / 255f, right.X, 1e-4);
        }

        [TestMethod]
        public void GetPortalPoints_OffMeshFrom_UsesNeighbourLinkPoints()
        {
            var from = MakeTile(1, [new Vector3(0, 0, 0), new Vector3(1, 0, 0)], [0, 1], 0, PolyTypes.OffmeshConnection);
            from.Tile.Links = [new Link { NRef = 5, Edge = 1, Next = MeshTile.DT_NULL_LINK }];
            var to = MakeTile(5, [new Vector3(0, 0, 0), new Vector3(1, 0, 0)], [0, 1], MeshTile.DT_NULL_LINK, PolyTypes.Ground);

            Status status = TileRef.GetPortalPoints(from, to, out Vector3 left, out Vector3 right);

            Assert.AreEqual(Status.DT_SUCCESS, status);
            Assert.AreEqual(1f, left.X);
            Assert.AreEqual(1f, right.X);
        }

        [TestMethod]
        public void GetPortalPoints_OffMeshTo_UsesTargetNeighbourLinkPoints()
        {
            var from = MakeTile(1, [new Vector3(0, 0, 0), new Vector3(1, 0, 0)], [0, 1], 0, PolyTypes.Ground);
            from.Tile.Links = [new Link { NRef = 5, Edge = 0, Side = 0, Next = MeshTile.DT_NULL_LINK }];
            var to = MakeTile(5, [new Vector3(4, 0, 0), new Vector3(5, 0, 0)], [0, 1], 0, PolyTypes.OffmeshConnection);
            to.Tile.Links = [new Link { NRef = 1, Edge = 1, Next = MeshTile.DT_NULL_LINK }];

            Status status = TileRef.GetPortalPoints(from, to, out Vector3 left, out Vector3 right);

            Assert.AreEqual(Status.DT_SUCCESS, status);
            Assert.AreEqual(5f, left.X);
            Assert.AreEqual(5f, right.X);
        }

        [TestMethod]
        public void GetEdgeMidPoint_ReturnsPortalMidpoint()
        {
            var from = MakeTile(1, [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1)], [0, 1, 2], 0, PolyTypes.Ground);
            from.Tile.Links = [new Link { NRef = 5, Edge = 0, Side = 0xff, BMin = 0, BMax = 255, Next = MeshTile.DT_NULL_LINK }];
            var to = MakeTile(5, [new Vector3(0, 0, 0), new Vector3(1, 0, 0)], [0, 1], MeshTile.DT_NULL_LINK, PolyTypes.Ground);

            Status status = TileRef.GetEdgeMidPoint(from, to, out Vector3 mid);

            Assert.AreEqual(Status.DT_SUCCESS, status);
            Assert.AreEqual(0.5f, mid.X);
        }

        [TestMethod]
        public void GetEdgeMidPoint_NoLink_Fails()
        {
            var from = MakeTile(1, [new Vector3(0, 0, 0), new Vector3(1, 0, 0)], [0, 1], MeshTile.DT_NULL_LINK, PolyTypes.Ground);
            var to = MakeTile(5, [new Vector3(0, 0, 0), new Vector3(1, 0, 0)], [0, 1], MeshTile.DT_NULL_LINK, PolyTypes.Ground);

            Status status = TileRef.GetEdgeMidPoint(from, to, out Vector3 mid);

            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, status);
            Assert.AreEqual(Vector3.Zero, mid);
        }
    }
}