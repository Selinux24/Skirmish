using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class MeshTileTests
    {
        private static MeshTile BuildGroundTile()
        {
            var poly = new Poly
            {
                VertCount = 3,
                Type = PolyTypes.Ground,
                FirstLink = MeshTile.DT_NULL_LINK,
            };
            poly.Verts[0] = 0;
            poly.Verts[1] = 1;
            poly.Verts[2] = 2;

            return new MeshTile
            {
                Header = new MeshHeader
                {
                    PolyCount = 1,
                    OffMeshBase = 0,
                    OffMeshConCount = 0,
                    Bounds = new BoundingBox(new Vector3(0, 0, 0), new Vector3(1, 1, 1)),
                    BvQuantFactor = 1f,
                },
                Verts = [new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 0)],
                Polys = [poly],
                DetailMeshes = [new PolyDetail { VertBase = 0, VertCount = 0, TriBase = 0, TriCount = 1 }],
                DetailTris = [new PolyMeshTriangleIndices(0, 1, 2, 0)],
            };
        }

        [TestMethod]
        public void GetPolys_ReturnsSliceOfPolyCount()
        {
            var tile = BuildGroundTile();
            Assert.HasCount(1, tile.GetPolys());
        }

        [TestMethod]
        public void GetPoly_ReturnsPolygonByIndex()
        {
            var tile = BuildGroundTile();
            Assert.AreSame(tile.Polys[0], tile.GetPoly(0));
        }

        [TestMethod]
        public void GetPolyCenter_AveragesVertices()
        {
            var tile = BuildGroundTile();
            var center = tile.GetPolyCenter(tile.Polys[0]);

            Assert.AreEqual(1f / 3, center.X, 1e-4);
            Assert.AreEqual(1f / 3, center.Z, 1e-4);
        }

        [TestMethod]
        public void GetPolyArea_ComputesTriangleArea()
        {
            var tile = BuildGroundTile();
            Assert.AreEqual(1f, tile.GetPolyArea(tile.Polys[0]), 1e-4);
        }

        [TestMethod]
        public void GetPolyVerts_ReturnsPolygonVertices()
        {
            var tile = BuildGroundTile();
            var verts = tile.GetPolyVerts(tile.Polys[0]);

            Assert.HasCount(3, verts);
            Assert.AreEqual(1f, verts[2].X);
        }

        [TestMethod]
        public void GetPolyBounds_ComputesBox()
        {
            var tile = BuildGroundTile();
            var bounds = tile.GetPolyBounds(tile.Polys[0]);

            Assert.AreEqual(0f, bounds.Minimum.X);
            Assert.AreEqual(1f, bounds.Maximum.X);
            Assert.AreEqual(1f, bounds.Maximum.Z);
        }

        [TestMethod]
        public void GetPolyVertex_SetPolyVertex_RoundTrips()
        {
            var tile = BuildGroundTile();
            var poly = tile.Polys[0];

            Assert.AreEqual(1f, tile.GetPolyVertex(poly, 2).X);

            tile.SetPolyVertex(poly, 2, new Vector3(9, 0, 0));
            Assert.AreEqual(9f, tile.GetPolyVertex(poly, 2).X);
        }

        [TestMethod]
        public void GetOffMeshConnection_FiltersNullEntries()
        {
            var tile = BuildGroundTile();
            var header = tile.Header;
            header.OffMeshConCount = 1;
            tile.Header = header;
            tile.OffMeshCons = [new OffMeshConnection(), null];

            Assert.HasCount(1, tile.GetOffMeshConnections());
            Assert.AreSame(tile.GetOffMeshConnection(0), tile.OffMeshCons[0]);
        }

        [TestMethod]
        public void AllocLink_FreeLink_ManagesFreeList()
        {
            var tile = BuildGroundTile();
            tile.Links = [new Link(), new Link()];
            tile.Links[0].Next = 1;
            tile.Links[1].Next = MeshTile.DT_NULL_LINK;
            tile.LinksFreeList = 0;

            Assert.AreEqual(0, tile.AllocLink());
            Assert.AreEqual(1, tile.AllocLink());
            Assert.AreEqual(MeshTile.DT_NULL_LINK, tile.AllocLink());

            tile.FreeLink(0);
            Assert.AreEqual(0, tile.LinksFreeList);
        }

        [TestMethod]
        public void FindLinkToNeighbour_ReturnsStatus()
        {
            var tile = BuildGroundTile();
            var poly = tile.Polys[0];
            poly.FirstLink = 0;
            tile.Links = [new Link { NRef = 5, Edge = 0, Next = MeshTile.DT_NULL_LINK }];

            Assert.AreEqual(Status.DT_SUCCESS, tile.FindLinkToNeighbour(poly, 5, out _, out _));
            Assert.AreEqual(Status.DT_FAILURE | Status.DT_INVALID_PARAM, tile.FindLinkToNeighbour(poly, 9, out _, out _));
        }

        [TestMethod]
        public void IsOffMeshConnectionByPolygon_ChecksTypeAndBounds()
        {
            var tile = BuildGroundTile();
            Assert.IsFalse(tile.IsOffMeshConnectionByPolygon(0));
            Assert.IsFalse(tile.IsOffMeshConnectionByPolygon(1));
        }

        [TestMethod]
        public void OffMeshConnection_PolyAccessors()
        {
            var tile = BuildGroundTile();
            var poly = tile.Polys[0];
            poly.Type = PolyTypes.OffmeshConnection;
            poly.Verts[0] = 0;
            poly.Verts[1] = 1;
            poly.VertCount = 2;
            poly.FirstLink = 0;
            tile.Links = [new Link { NRef = 3, Edge = 0, Next = MeshTile.DT_NULL_LINK }];
            tile.OffMeshCons = [new OffMeshConnection { Start = new Vector3(1, 0, 0), End = new Vector3(2, 0, 0) }];

            Assert.IsTrue(tile.IsOffMeshConnectionByPolygon(0));
            Assert.AreSame(tile.OffMeshCons[0], tile.GetOffMeshConnectionByPolygon(0));

            Assert.IsTrue(tile.FindOffMeshConnectionEndpoints(poly, 3, out var start, out var end));
            Assert.AreEqual(0f, start.X);
            Assert.AreEqual(1f, end.Z);
        }

        [TestMethod]
        public void DetailMeshAccessors_ReturnTriangleData()
        {
            var tile = BuildGroundTile();
            var poly = tile.Polys[0];

            Assert.AreEqual(1, tile.GetDetailMesh(poly).TriCount);

            var tri = tile.GetDetailTri(poly, 0, tile.DetailTris[0]);
            Assert.AreEqual(1f, tri.Point2.Z);

            Assert.HasCount(1, tile.GetDetailTris(poly));
        }

        [TestMethod]
        public void Patch_AllocatesArraysFromHeader()
        {
            var tile = BuildGroundTile();
            tile.Patch(new MeshHeader
            {
                PolyCount = 2,
                VertCount = 3,
                MaxLinkCount = 4,
                DetailMeshCount = 2,
                DetailVertCount = 1,
                DetailTriCount = 1,
                BvNodeCount = 1,
                OffMeshConCount = 1,
            });

            Assert.HasCount(3, tile.Verts);
            Assert.HasCount(2, tile.Polys);
            Assert.HasCount(4, tile.Links);
            Assert.HasCount(1, tile.OffMeshCons);
        }

        [TestMethod]
        public void SetData_CopiesListsIntoTile()
        {
            var tile = BuildGroundTile();
            var data = new MeshData
            {
                NavVerts = [new Vector3(5, 5, 5)],
                NavPolys = [new Poly { VertCount = 1 }],
            };

            tile.SetData(data);

            Assert.AreSame(data, tile.Data);
            Assert.HasCount(1, tile.Verts);
            Assert.HasCount(1, tile.Polys);
        }

        [TestMethod]
        public void ClosestPointOnDetailEdges_FindsClosestPoint()
        {
            var tile = BuildGroundTile();
            tile.ClosestPointOnDetailEdges(tile.Polys[0], new Vector3(0.5f, 0, 0.5f), false, out var closest);

            Assert.IsTrue(closest.X >= 0 && closest.X <= 1);
        }

        [TestMethod]
        public void GetPolyHeight_ReturnsHeightForInteriorPoint()
        {
            var tile = BuildGroundTile();

            Assert.IsTrue(tile.GetPolyHeight(tile.Polys[0], new Vector3(0.2f, 0, 0.2f), out float height));
            Assert.AreEqual(0f, height, 1e-4);
        }

        [TestMethod]
        public void GetPolyHeight_ReturnsFalseForOffMeshConnection()
        {
            var tile = BuildGroundTile();
            tile.Polys[0].Type = PolyTypes.OffmeshConnection;

            Assert.IsFalse(tile.GetPolyHeight(tile.Polys[0], new Vector3(0.2f, 0, 0.2f), out _));
        }

        [TestMethod]
        public void CalculateQuantizedBox_ClampsAndQuantizes()
        {
            var tile = BuildGroundTile();
            tile.CalculateQuantizedBox(new BoundingBox(new Vector3(0.2f, 0.2f, 0.2f), new Vector3(0.8f, 0.8f, 0.8f)), out var bmin, out var bmax);

            Assert.IsGreaterThanOrEqualTo(0, bmin.X);
            Assert.AreEqual(1, bmax.X & 1);
        }

        [TestMethod]
        public void ToString_ReportsTileFields()
        {
            var tile = BuildGroundTile();
            tile.Index = 4;
            tile.Salt = 9;

            string text = tile.ToString();
            Assert.Contains("Index: 4", text);
            Assert.Contains("Salt: 9", text);
        }
    }
}