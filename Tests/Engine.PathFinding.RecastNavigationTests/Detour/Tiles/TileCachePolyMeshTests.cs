using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class TileCachePolyMeshTests
    {
        // Direction mask of the neighbour encoding (0xf8), used to give contour vertices real directions.
        private const int DirMask = 0xf8;

        // Flat walkable layer so corner heights resolve to the vertex height.
        private static TileCacheLayer BuildLayer(int w, int h)
        {
            var tile = new CompressedTile
            {
                Header = new TileCacheLayerHeader { Width = w, Height = h },
                Data = new TileCacheLayerData
                {
                    Heights = new int[w * h],
                    Areas = [.. Enumerable.Repeat(AreaTypes.RC_WALKABLE_AREA, w * h)],
                    Connections = new int[w * h],
                },
            };

            return new TileCacheLayer(tile);
        }

        // Square contour with the winding order accepted by the triangulator.
        private static TileCacheContour BuildSquareContour(int regionId)
        {
            var tcl = BuildLayer(8, 8);
            Assert.IsTrue(tcl.BuildRegions(4), "The flat layer partitions into regions.");

            var verts = new VertexWithNeigbour[]
            {
                new(2, 0, 2, DirMask),
                new(2, 0, 6, DirMask + 1),
                new(6, 0, 6, DirMask + 2),
                new(6, 0, 2, DirMask + 3),
            };

            var contour = new TileCacheContour
            {
                RegionId = regionId,
                Area = AreaTypes.RC_WALKABLE_AREA,
            };
            contour.StoreVerts(verts, verts.Length, tcl, 4);
            return contour;
        }

        private static TileCacheContourSet BuildSet(params TileCacheContour[] contours)
        {
            var set = new TileCacheContourSet(contours.Length);
            for (int i = 0; i < contours.Length; i++)
            {
                set.SetContour(i, contours[i]);
            }
            return set;
        }

        [TestMethod]
        public void Build_SquareContour_MergesToSingleQuad()
        {
            var mesh = TileCachePolyMesh.Build(BuildSet(BuildSquareContour(1)), 4);

            Assert.AreEqual(4, mesh.NVP);
            Assert.AreEqual(4, mesh.GetVertexCount());
            Assert.AreEqual(1, mesh.GetPolyCount(), "The two triangles merge into one quad.");
            Assert.AreEqual((int)AreaTypes.RC_WALKABLE_AREA, mesh.GetArea(0));
        }

        [TestMethod]
        public void Build_TrianglesKeptSeparate_WithNvpThree()
        {
            var mesh = TileCachePolyMesh.Build(BuildSet(BuildSquareContour(1)), 3);

            Assert.AreEqual(3, mesh.NVP);
            Assert.AreEqual(2, mesh.GetPolyCount(), "No merge happens when nvp is 3.");
            Assert.AreEqual(4, mesh.GetVertexCount());
        }

        [TestMethod]
        public void Build_PentagonContour_MergesToSinglePentagon()
        {
            var tcl = BuildLayer(8, 8);
            Assert.IsTrue(tcl.BuildRegions(4));

            var verts = new VertexWithNeigbour[]
            {
                new(2, 0, 2, DirMask),
                new(2, 0, 5, DirMask),
                new(4, 0, 6, DirMask),
                new(6, 0, 5, DirMask),
                new(6, 0, 2, DirMask),
            };

            var contour = new TileCacheContour
            {
                RegionId = 1,
                Area = AreaTypes.RC_WALKABLE_AREA,
            };
            contour.StoreVerts(verts, verts.Length, tcl, 4);

            var mesh = TileCachePolyMesh.Build(BuildSet(contour), 5);

            Assert.AreEqual(5, mesh.GetVertexCount());
            Assert.AreEqual(1, mesh.GetPolyCount(), "Three triangles merge into one pentagon.");
        }

        [TestMethod]
        public void Build_SkipsContoursWithFewerThanThreeVertices()
        {
            var tcl = BuildLayer(8, 8);
            Assert.IsTrue(tcl.BuildRegions(4));

            var small = new TileCacheContour
            {
                RegionId = 2,
                Area = AreaTypes.RC_WALKABLE_AREA,
            };
            small.StoreVerts([new(2, 0, 2, DirMask), new(6, 0, 2, DirMask)], 2, tcl, 4);

            var mesh = TileCachePolyMesh.Build(BuildSet(small), 4);

            Assert.AreEqual(0, mesh.GetVertexCount());
            Assert.AreEqual(0, mesh.GetPolyCount());
        }

        [TestMethod]
        public void Build_UntriangulableWinding_StoresNoPolygons()
        {
            var tcl = BuildLayer(8, 8);
            Assert.IsTrue(tcl.BuildRegions(4));

            // Reversed winding makes triangulation fail, so no polygons are stored.
            var verts = new VertexWithNeigbour[]
            {
                new(2, 0, 2, DirMask),
                new(6, 0, 2, DirMask),
                new(6, 0, 6, DirMask),
                new(2, 0, 6, DirMask),
            };

            var contour = new TileCacheContour
            {
                RegionId = 1,
                Area = AreaTypes.RC_WALKABLE_AREA,
            };
            contour.StoreVerts(verts, verts.Length, tcl, 4);

            var mesh = TileCachePolyMesh.Build(BuildSet(contour), 4);

            Assert.AreEqual(0, mesh.GetPolyCount(), "Failed triangulation yields no polygons.");
            Assert.AreEqual(4, mesh.GetVertexCount(), "Vertices are still added.");
        }

        [TestMethod]
        public void Accessors_SetGetAreaFlagsAndVertices()
        {
            var mesh = TileCachePolyMesh.Build(BuildSet(BuildSquareContour(1)), 4);

            mesh.SetArea(0, 5);
            Assert.AreEqual(5, mesh.GetArea(0));
            Assert.AreEqual(5, mesh.GetAreas()[0]);

            mesh.SetFlag(0, 2);
            Assert.AreEqual(2, mesh.GetFlag(0));
            Assert.AreEqual(2, mesh.GetFlags()[0]);

            var verts = mesh.GetVertices();
            Assert.HasCount(4, verts);
            Assert.AreEqual(verts[0].X, mesh.GetVertex(0).X);
            Assert.AreEqual(verts[0].Z, mesh.GetVertex(0).Z);

            var polys = mesh.GetPolygons();
            Assert.HasCount(2, polys, "The copy keeps the full polygon capacity.");
            Assert.IsNotNull(polys[0]);
            Assert.IsNull(polys[1]);
        }

        [TestMethod]
        public void IteratePolySegmentsAndTriangles_YieldMeshGeometry()
        {
            var mesh = TileCachePolyMesh.Build(BuildSet(BuildSquareContour(1)), 4);

            Assert.HasCount(4, mesh.IteratePolySegments(), "A quad has four segments.");
            Assert.HasCount(2, mesh.IteratePolyTriangles(), "A quad yields two fan triangles.");
        }

        [TestMethod]
        public void UpdatePolyFlags_MapsWalkableAreaThroughFilter()
        {
            var mesh = TileCachePolyMesh.Build(BuildSet(BuildSquareContour(1)), 4);
            var filter = new BasicQueryFilter();

            mesh.UpdatePolyFlags(filter);

            Assert.AreEqual(1, mesh.GetArea(0), "Walkable area is remapped to the filter default.");
            Assert.AreEqual(1, mesh.GetFlag(0));

            mesh.SetArea(0, 0);
            mesh.UpdatePolyFlags(filter);
            Assert.AreEqual(0, mesh.GetFlag(0), "Zero-area polygons get no flags.");
        }

        [TestMethod]
        public void CanRemoveVertex_LoneQuadVertex_ReturnsFalse()
        {
            var mesh = TileCachePolyMesh.Build(BuildSet(BuildSquareContour(1)), 4);

            Assert.IsFalse(mesh.CanRemoveVertex(0), "A lone quad vertex leaves too few remaining edges.");
        }

        [TestMethod]
        public void RemoveVertex_LoneQuadVertex_ReturnsFalse()
        {
            var mesh = TileCachePolyMesh.Build(BuildSet(BuildSquareContour(1)), 4);

            Assert.IsFalse(mesh.RemoveVertex(0, 2));
        }

        [TestMethod]
        public void BuildMeshAdjacency_RecomputesWithoutContours()
        {
            var mesh = TileCachePolyMesh.Build(BuildSet(BuildSquareContour(1)), 4);

            mesh.BuildMeshAdjacency(new TileCacheContourSet(1));

            Assert.AreEqual(1, mesh.GetPolyCount());
            Assert.AreEqual(4, mesh.GetVertexCount());
        }
    }
}