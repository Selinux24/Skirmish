using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Unit tests for the internal ContourSet class.
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class ContourSetTests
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

        private static ContourSet BuildContourSet()
        {
            var chf = BuildFlatPartitionedCompactHeightfield();
            var cset = ContourSet.Build(
                chf,
                1.0f,
                60,
                BuildContoursFlagTypes.RC_CONTOUR_TESS_WALL_EDGES | BuildContoursFlagTypes.RC_CONTOUR_TESS_AREA_EDGES);
            chf.Release();
            return cset;
        }

        [TestMethod]
        public void Build_PopulatesContoursAndHeader()
        {
            var cset = BuildContourSet();

            Assert.IsTrue(cset.HasContours);
            Assert.IsGreaterThan(0, cset.Width);
            Assert.IsGreaterThan(0, cset.Height);
            Assert.IsGreaterThan(0, cset.CellSize);
            Assert.IsGreaterThan(0, cset.CellHeight);
            Assert.IsGreaterThanOrEqualTo(0, cset.BorderSize);

            Assert.IsGreaterThan(0, cset.IterateContours().Count());
        }

        [TestMethod]
        public void GetGeometryConfiguration_ComputesTotals()
        {
            var cset = BuildContourSet();

            cset.GetGeometryConfiguration(out var maxVertices, out var maxPolys, out var maxVertsPerCont);

            Assert.IsGreaterThan(0, maxVertices);
            Assert.IsGreaterThanOrEqualTo(0, maxPolys);
            Assert.IsGreaterThanOrEqualTo(0, maxVertsPerCont);
        }

        [TestMethod]
        public void FindContour_ReturnsTrueForKnownRegion()
        {
            var cset = BuildContourSet();

            var region = cset.IterateContours().Select(c => c.c.RegionId).First();

            Assert.IsTrue(cset.FindContour(region, out var found));
            Assert.IsNotNull(found);
            Assert.AreEqual(region, found.RegionId);
        }

        [TestMethod]
        public void FindContour_ReturnsFalseForUnknownRegion()
        {
            var cset = BuildContourSet();

            Assert.IsFalse(cset.FindContour(-999, out var found));
            Assert.IsNull(found);
        }

        [TestMethod]
        public void SimplifyContour_ReturnsPoints()
        {
            var points = new ContourVertex[]
            {
                new(0, 0, 0, 1),
                new(5, 0, 0, 1),
                new(5, 0, 5, 1),
                new(0, 0, 5, 1),
            };

            var result = ContourSet.SimplifyContour(
                points,
                1.0f,
                60,
                BuildContoursFlagTypes.RC_CONTOUR_TESS_WALL_EDGES);

            Assert.IsNotEmpty(result);
        }

        [TestMethod]
        public void SimplifyContour_LongEdges_SplitsAndSimplifies()
        {
            // A widely spread polygon with a small max edge length forces edge splitting
            // and the deviation-based point addition paths.
            var points = new ContourVertex[]
            {
                new(0, 0, 0, 1),
                new(40, 0, 0, 1),
                new(40, 0, 40, 1),
                new(0, 0, 40, 1),
            };

            var result = ContourSet.SimplifyContour(
                points,
                0.5f,
                4,
                BuildContoursFlagTypes.RC_CONTOUR_TESS_WALL_EDGES | BuildContoursFlagTypes.RC_CONTOUR_TESS_AREA_EDGES);

            Assert.IsNotEmpty(result);
        }

        /// <summary>
        /// Builds a flat ring (walkable frame around a non-walkable center) so the
        /// build produces an outline plus an interior hole contour.
        /// </summary>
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
        public void Build_WithHole_MergesHolesIntoOutline()
        {
            var chf = BuildRingCompactHeightfield();
            var cset = ContourSet.Build(
                chf,
                1.0f,
                60,
                BuildContoursFlagTypes.RC_CONTOUR_TESS_WALL_EDGES | BuildContoursFlagTypes.RC_CONTOUR_TESS_AREA_EDGES);
            chf.Release();

            Assert.IsTrue(cset.HasContours);
            Assert.IsGreaterThan(0, cset.IterateContours().Count());
        }

        [TestMethod]
        public void MergeHoles_WithOutlineAndHole_Merges()
        {
            // A clockwise outline (positive area) and a counter-clockwise hole (negative
            // area) in the same region drive the hole merge path. The private fields and
            // MergeHoles are exercised directly since the public Build pipeline only
            // produces holes for enclosed geometry.
            var cset = new ContourSet(10, 10, 1f, 1f, PlaneBounds, 0, 1f);

            var outline = new Contour(0, AreaTypes.RC_WALKABLE_AREA, [],
            [
                new ContourVertex(0, 0, 0, 0),
                new ContourVertex(0, 0, 10, 0),
                new ContourVertex(10, 0, 10, 0),
                new ContourVertex(10, 0, 0, 0),
            ]);
            var hole = new Contour(0, AreaTypes.RC_WALKABLE_AREA, [],
            [
                new ContourVertex(3, 0, 3, 0),
                new ContourVertex(5, 0, 3, 0),
                new ContourVertex(5, 0, 5, 0),
                new ContourVertex(3, 0, 5, 0),
            ]);

            var type = typeof(ContourSet);
            type.GetField("conts", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(cset, new Contour[] { outline, hole });
            type.GetField("nConts", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(cset, 2);
            type.GetMethod("MergeHoles", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(cset, [1]);

            Assert.IsTrue(cset.HasContours);
            Assert.IsGreaterThan(0, cset.IterateContours().Count());
        }

        [TestMethod]
        public void AddContour_GrowsArray_AndGeometryConfigSkipsSmallContours()
        {
            var cset = new ContourSet(10, 10, 1f, 1f, PlaneBounds, 0, 1f);
            var type = typeof(ContourSet);
            type.GetField("conts", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(cset, new Contour[1]);
            type.GetField("nConts", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(cset, 0);

            var big = new ContourVertex[]
            {
                new(0, 0, 0, 0),
                new(5, 0, 0, 0),
                new(5, 0, 5, 0),
            };

            cset.AddContour(0, AreaTypes.RC_WALKABLE_AREA, [], big, 0);
            cset.AddContour(1, AreaTypes.RC_WALKABLE_AREA, [], big, 0);
            cset.AddContour(2, AreaTypes.RC_WALKABLE_AREA, [], [new ContourVertex(0, 0, 0, 0), new ContourVertex(1, 0, 0, 0)], 0);

            Assert.HasCount(3, cset.IterateContours());

            cset.GetGeometryConfiguration(out var maxVertices, out var maxPolys, out var maxVertsPerCont);
            Assert.AreEqual(6, maxVertices);
            Assert.AreEqual(2, maxPolys);
            Assert.AreEqual(3, maxVertsPerCont);
        }
    }
}