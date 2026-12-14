using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class MeshDataTests
    {
        private static NavMeshCreateParams QuadTile()
        {
            var poly = new IndexedPolygon(6, true);
            poly.SetVertex(0, 0);
            poly.SetVertex(1, 1);
            poly.SetVertex(2, 2);
            poly.SetVertex(3, 3);

            return new NavMeshCreateParams
            {
                Verts = [new Vector3I(0, 0, 0), new Vector3I(1, 0, 0), new Vector3I(1, 0, 1), new Vector3I(0, 0, 1)],
                VertCount = 4,
                Polys = [poly],
                PolyFlags = [0],
                PolyAreas = [0],
                PolyCount = 1,
                NVP = 6,
                Bounds = new BoundingBox(new Vector3(0, 0, 0), new Vector3(1, 1, 1)),
                CellSize = 1f,
                CellHeight = 1f,
                WalkableHeight = 2f,
                WalkableRadius = 0.5f,
                WalkableClimb = 0.5f,
            };
        }

        [TestMethod]
        public void CreateNavMeshData_ReturnsNullForInvalidParameters()
        {
            var param = QuadTile();
            param.NVP = IndexedPolygon.DT_VERTS_PER_POLYGON + 1;

            Assert.IsNull(MeshData.CreateNavMeshData(param));
        }

        [TestMethod]
        public void CreateNavMeshData_BuildsSinglePolygonTile()
        {
            var data = MeshData.CreateNavMeshData(QuadTile());

            Assert.IsNotNull(data);
            Assert.AreEqual(1, data.Header.PolyCount);
            Assert.AreEqual(4, data.Header.VertCount);
            Assert.HasCount(4, data.NavVerts);
            Assert.HasCount(1, data.NavPolys);
            Assert.HasCount(1, data.NavDMeshes);
            Assert.AreEqual(2, data.Header.DetailTriCount, "A quad produces two dummy detail triangles.");
        }

        [TestMethod]
        public void CreateNavMeshData_BuildsBvTreeWhenRequested()
        {
            var polyA = new IndexedPolygon(6, true);
            polyA.SetVertex(0, 0);
            polyA.SetVertex(1, 1);
            polyA.SetVertex(2, 2);

            var polyB = new IndexedPolygon(6, true);
            polyB.SetVertex(0, 3);
            polyB.SetVertex(1, 4);
            polyB.SetVertex(2, 5);

            var param = new NavMeshCreateParams
            {
                Verts = [new Vector3I(0, 0, 0), new Vector3I(1, 0, 0), new Vector3I(0, 0, 1),
                         new Vector3I(2, 0, 0), new Vector3I(3, 0, 0), new Vector3I(2, 0, 1)],
                VertCount = 6,
                Polys = [polyA, polyB],
                PolyFlags = [0, 0],
                PolyAreas = [0, 0],
                PolyCount = 2,
                NVP = 6,
                Bounds = new BoundingBox(new Vector3(0, 0, 0), new Vector3(3, 1, 1)),
                CellSize = 1f,
                CellHeight = 1f,
                WalkableClimb = 0.5f,
                BuildBvTree = true,
            };

            var data = MeshData.CreateNavMeshData(param);

            Assert.IsNotNull(data);
            Assert.AreEqual(4, data.Header.BvNodeCount, "Header estimates two BV nodes per polygon.");
            Assert.HasCount(3, data.NavBvtree, "Two polygons split into a root plus two leaves.");
        }

        [TestMethod]
        public void CreateNavMeshData_StoresOffMeshConnections()
        {
            var param = QuadTile();

            // Start point inside the tile bounds: stored as an off-mesh polygon/connection.
            var inside = new GraphConnection
            {
                Start = new Vector3(0.5f, 0.25f, 0.5f),
                End = new Vector3(0.5f, 0.25f, 0.9f),
                Radius = 1f,
            };
            // Start point above the walkable Y band: triggers the Y cull branch and is skipped.
            var culled = new GraphConnection
            {
                Start = new Vector3(0.5f, 1.0f, 0.5f),
                End = new Vector3(0.5f, 0.25f, 0.9f),
                Radius = 1f,
            };

            param.OffMeshCon = [inside, culled];
            param.OffMeshConCount = 2;

            var data = MeshData.CreateNavMeshData(param);

            Assert.IsNotNull(data);
            Assert.HasCount(1, data.OffMeshCons, "Only the connection whose start is inside the tile is stored.");
            Assert.HasCount(2, data.NavPolys, "One mesh polygon plus one off-mesh connection polygon.");
            Assert.HasCount(6, data.NavVerts, "Four mesh vertices plus the stored connection's two endpoints.");
        }

        [TestMethod]
        public void CreateNavMeshData_UsesProvidedDetailMeshes()
        {
            var param = QuadTile();
            param.DetailMeshes = [new PolyMeshIndices(0, 4, 0, 2)];
            param.DetailVertsCount = 4;
            param.DetailVerts =
            [
                new Vector3(0, 0, 0),
                new Vector3(1, 0, 0),
                new Vector3(1, 0, 1),
                new Vector3(0, 0, 1),
            ];
            param.DetailTriCount = 2;
            param.DetailTris =
            [
                new PolyMeshTriangleIndices(0, 1, 2, 0),
                new PolyMeshTriangleIndices(0, 2, 3, 0),
            ];

            var data = MeshData.CreateNavMeshData(param);

            Assert.IsNotNull(data);
            Assert.HasCount(1, data.NavDMeshes);
            Assert.HasCount(2, data.NavDTris);
            Assert.AreEqual(2, data.Header.DetailTriCount);
            Assert.AreEqual(0, data.Header.DetailVertCount, "The quad has no vertices beyond the nav polygon.");
        }

        [TestMethod]
        public void ToString_ReportsHeader()
        {
            var data = MeshData.CreateNavMeshData(QuadTile());

            Assert.StartsWith("Header: ", data.ToString());
        }
    }
}