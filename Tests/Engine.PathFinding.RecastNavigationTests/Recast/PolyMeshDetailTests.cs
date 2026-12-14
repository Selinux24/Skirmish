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
    /// Unit tests for the internal PolyMeshDetail class.
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class PolyMeshDetailTests
    {
        private static readonly BoundingBox PlaneBounds =
            new(new Vector3(-5, 0, -5), new Vector3(5, 0, 5));

        private static (ContourSet cset, CompactHeightfield chf) BuildPipeline()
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

            var cset = ContourSet.Build(
                chf,
                1.0f,
                60,
                BuildContoursFlagTypes.RC_CONTOUR_TESS_WALL_EDGES | BuildContoursFlagTypes.RC_CONTOUR_TESS_AREA_EDGES);
            return (cset, chf);
        }

        [TestMethod]
        public void Build_WithEmptyMesh_ReturnsNull()
        {
            var empty = new PolyMesh(6, 1f, 1f, 0, PlaneBounds, 0f);

            var detail = PolyMeshDetail.Build(empty, null, 1f, 1f);

            Assert.IsNull(detail);
        }

        [TestMethod]
        public void Build_FromPipeline_PopulatesDetailMesh()
        {
            var (cset, chf) = BuildPipeline();
            var mesh = PolyMesh.Build(cset, 6);

            var detail = PolyMeshDetail.Build(mesh, chf, 1f, 1f);

            Assert.IsNotNull(detail);
            Assert.IsGreaterThan(0, detail.Vertices.Count);
            Assert.IsGreaterThan(0, detail.Triangles.Count);
            Assert.HasCount(mesh.GetPolyCount(), detail.Meshes);
        }

        [TestMethod]
        public void IterateMeshTriangles_YieldsVertices()
        {
            var detail = new PolyMeshDetail
            {
                Vertices = [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1)],
                Meshes = [new PolyMeshIndices(0, 3, 0, 1)],
                Triangles = [new PolyMeshTriangleIndices(0, 1, 2, 0)],
            };

            var results = detail.IterateMeshTriangles().ToList();

            Assert.HasCount(1, results);
            Assert.AreEqual(0, results[0].meshIndex);
            Assert.AreEqual(0, results[0].p0.X);
            Assert.AreEqual(1, results[0].p1.X);
        }

        [TestMethod]
        public void IterateMeshEdges_YieldsFlaggedEdges()
        {
            var detail = new PolyMeshDetail
            {
                Vertices = [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1)],
                Meshes = [new PolyMeshIndices(0, 3, 0, 1)],
                Triangles = [new PolyMeshTriangleIndices(0, 1, 2, 0)],
            };

            var results = detail.IterateMeshEdges().ToList();

            Assert.HasCount(3, results);
            Assert.IsTrue(results.All(r => !r.isInternal || r.a.X >= 0));
        }

        [TestMethod]
        public void Merge_SkipsNullMeshes()
        {
            var a = new PolyMeshDetail
            {
                Vertices = [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1)],
                Meshes = [new PolyMeshIndices(0, 3, 0, 1)],
                Triangles = [new PolyMeshTriangleIndices(0, 1, 2, 0)],
            };
            var b = new PolyMeshDetail
            {
                Vertices = [new Vector3(2, 0, 0), new Vector3(3, 0, 0), new Vector3(2, 0, 1)],
                Meshes = [new PolyMeshIndices(0, 3, 0, 1)],
                Triangles = [new PolyMeshTriangleIndices(0, 1, 2, 0)],
            };

            var merged = PolyMeshDetail.Merge([a, null, b]);

            Assert.HasCount(6, merged.Vertices);
            Assert.HasCount(2, merged.Triangles);
            Assert.HasCount(2, merged.Meshes);
            Assert.AreEqual(3, merged.Meshes[1].VertBase);
            Assert.AreEqual(1, merged.Meshes[1].TriBase);
        }

        [TestMethod]
        public void Merge_EmptyArray_ReturnsEmptyDetail()
        {
            var merged = PolyMeshDetail.Merge([]);

            Assert.IsNotNull(merged);
            Assert.IsEmpty(merged.Vertices);
            Assert.IsEmpty(merged.Triangles);
            Assert.IsEmpty(merged.Meshes);
        }
    }
}