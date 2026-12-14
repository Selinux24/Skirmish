using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Unit tests for the internal PolyMesh class.
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class PolyMeshTests
    {
        private static readonly BoundingBox PlaneBounds =
            new(new Vector3(-5, 0, -5), new Vector3(5, 0, 5));

        private static CompactHeightfield BuildFlatPartitionedCompactHeightfield()
        {
            var plane = GeometryUtil.CreateXZPlane(10, 10, 0);
            var tris = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);
            var settings = BuildSettings.CreateDefault();
            var cfg = SoloConfig.GetConfig(settings, GraphAgentType.Default, PlaneBounds);

            var hf = Heightfield.Build(cfg, cfg.Bounds);
            hf.Rasterize(tris, cfg.WalkableSlopeAngle, cfg.WalkableClimb);
            hf.FilterHeightfield(cfg);
            var chf = CompactHeightfield.Build(hf, cfg.WalkableHeight, cfg.WalkableClimb);

            cfg.PartitionType = SamplePartitionTypes.Monotone;
            chf.SamplePartition(cfg);
            return chf;
        }

        private static (ContourSet cset, CompactHeightfield chf) BuildPipeline()
        {
            var chf = BuildFlatPartitionedCompactHeightfield();
            var cset = ContourSet.Build(
                chf,
                1.0f,
                60,
                BuildContoursFlagTypes.RC_CONTOUR_TESS_WALL_EDGES | BuildContoursFlagTypes.RC_CONTOUR_TESS_AREA_EDGES);
            return (cset, chf);
        }

        private static PolyMesh BuildMesh()
        {
            var (cset, _) = BuildPipeline();
            return PolyMesh.Build(cset, 6);
        }

        private static CompactHeightfield BuildRingCompactHeightfield()
        {
            var vertices = new Vector3[]
            {
                new(-5, 0, -5), new(5, 0, -5), new(5, 0, 5), new(-5, 0, 5),
                new(-2, 0, -2), new(2, 0, -2), new(2, 0, 2), new(-2, 0, 2),
            };
            // Reversed winding so triangle normals point +Y and rasterize as walkable.
            var indices = new uint[]
            {
                0, 5, 1, 0, 4, 5,
                1, 6, 2, 1, 5, 6,
                2, 7, 3, 2, 6, 7,
                3, 4, 0, 3, 7, 4,
            };
            var tris = GeometryUtil.ComputeTriangleList(vertices, indices);
            var settings = BuildSettings.CreateDefault();
            var cfg = SoloConfig.GetConfig(settings, GraphAgentType.Default, PlaneBounds);

            var hf = Heightfield.Build(cfg, cfg.Bounds);
            hf.Rasterize(tris, cfg.WalkableSlopeAngle, cfg.WalkableClimb);
            hf.FilterHeightfield(cfg);
            var chf = CompactHeightfield.Build(hf, cfg.WalkableHeight, cfg.WalkableClimb);
            cfg.PartitionType = SamplePartitionTypes.Monotone;
            chf.SamplePartition(cfg);
            return chf;
        }

        [TestMethod]
        public void Build_PopulatesVerticesAndPolygons()
        {
            var mesh = BuildMesh();

            Assert.IsNotNull(mesh);
            Assert.IsGreaterThan(0, mesh.GetVertexCount());
            Assert.IsGreaterThan(0, mesh.GetPolyCount());

            // The region/area/flag arrays are sized to the max polygon capacity,
            // matching the polygon array length rather than the used polygon count.
            Assert.HasCount(mesh.GetPolygons().Length, mesh.GetRegions());
            Assert.HasCount(mesh.GetPolygons().Length, mesh.GetAreas());
            Assert.HasCount(mesh.GetPolygons().Length, mesh.GetFlags());
        }

        [TestMethod]
        public void Getters_ReturnIndexedMembers()
        {
            var mesh = BuildMesh();

            var vertex = mesh.GetVertex(0);
            Assert.IsGreaterThanOrEqualTo(0, vertex.X);

            var poly = mesh.GetPolygon(0);
            Assert.IsNotNull(poly);
            Assert.IsGreaterThan(0, poly.CountPolyVerts());

            Assert.HasCount(mesh.GetPolygons().Length, mesh.GetRegions());
        }

        [TestMethod]
        public void IteratePolygons_YieldsEveryPolygon()
        {
            var mesh = BuildMesh();

            int count = 0;
            foreach (var (i, p, r, a) in mesh.IteratePolygons())
            {
                Assert.AreEqual(count, i);
                Assert.IsNotNull(p);
                count++;
            }
            Assert.AreEqual(mesh.GetPolyCount(), count);
        }

        [TestMethod]
        public void IteratePolySegments_YieldsSegments()
        {
            var mesh = BuildMesh();

            int count = 0;
            foreach (var (i0, i1, p) in mesh.IteratePolySegments())
            {
                Assert.IsNotNull(p);
                count++;
            }
            Assert.IsGreaterThan(0, count);
        }

        [TestMethod]
        public void IteratePolyTriangles_YieldsTriangles()
        {
            var mesh = BuildMesh();

            int count = 0;
            foreach (var (i, tri, p, r, a) in mesh.IteratePolyTriangles())
            {
                Assert.IsNotNull(tri);
                Assert.IsNotNull(p);
                count++;
            }
            Assert.IsGreaterThan(0, count);
        }

        [TestMethod]
        public void BuildPolyVertices_ReturnsWorldSpacePoints()
        {
            var mesh = BuildMesh();
            var poly = mesh.GetPolygon(0);

            var verts = mesh.BuildPolyVertices(poly);

            Assert.HasCount(poly.CountPolyVerts(), verts);
            Assert.IsTrue(verts.All(v => v.Y >= 0));
        }

        [TestMethod]
        public void FindBounds_ReturnsRectangleBounds()
        {
            var (cset, chf) = BuildPipeline();
            var mesh = PolyMesh.Build(cset, 6);

            var (bounds, maxW, maxH) = mesh.FindBounds(chf);

            Assert.HasCount(mesh.GetPolyCount(), bounds);
            Assert.IsGreaterThanOrEqualTo(0, maxW);
            Assert.IsGreaterThanOrEqualTo(0, maxH);
        }

        [TestMethod]
        public void UpdateBounds_ExtendsToGivenBox()
        {
            var mesh = BuildMesh();
            var wide = new BoundingBox(new Vector3(-20, 0, -20), new Vector3(20, 0, 20));

            mesh.UpdateBounds(wide);

            Assert.AreEqual(-20, mesh.Bounds.Minimum.X);
            Assert.AreEqual(20, mesh.Bounds.Maximum.X);
        }

        [TestMethod]
        public void Build_WithHoleTriangulatesAndMergesPolygons()
        {
            var chf = BuildRingCompactHeightfield();
            var cset = ContourSet.Build(
                chf,
                1.0f,
                60,
                BuildContoursFlagTypes.RC_CONTOUR_TESS_WALL_EDGES | BuildContoursFlagTypes.RC_CONTOUR_TESS_AREA_EDGES);
            chf.Release();

            var mesh = PolyMesh.Build(cset, 6);

            Assert.IsNotNull(mesh);
            Assert.IsGreaterThan(0, mesh.GetPolyCount());
            Assert.IsGreaterThan(0, mesh.GetVertexCount());

            // The holed contour exercises the polygon merge/removal machinery.
            foreach (var (_, p, _, _) in mesh.IteratePolygons())
            {
                Assert.IsGreaterThan(0, p.CountPolyVerts());
            }
        }

        [TestMethod]
        public void Merge_EmptyArray_ReturnsNull()
        {
            var (cset, _) = BuildPipeline();

            var merged = PolyMesh.Merge([], cset);

            Assert.IsNull(merged);
        }
    }
}