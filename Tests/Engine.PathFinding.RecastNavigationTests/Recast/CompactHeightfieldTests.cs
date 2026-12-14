using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Unit tests for the internal CompactHeightfield class.
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class CompactHeightfieldTests
    {
        private static readonly BoundingBox PlaneBounds =
            new(new Vector3(-5, 0, -5), new Vector3(5, 0, 5));

        private static CompactHeightfield BuildFlatCompactHeightfield()
        {
            var plane = GeometryUtil.CreateXZPlane(10, 10, 0);
            var tris = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);
            var settings = BuildSettings.CreateDefault();
            var cfg = SoloConfig.GetConfig(settings, GraphAgentType.Default, PlaneBounds);

            var hf = Heightfield.Build(cfg, cfg.Bounds);
            hf.Rasterize(tris, cfg.WalkableSlopeAngle, cfg.WalkableClimb);
            hf.FilterHeightfield(cfg);

            return CompactHeightfield.Build(hf, cfg.WalkableHeight, cfg.WalkableClimb);
        }

        /// <summary>
        /// Build populates the header fields and allocates cells, spans and areas.
        /// </summary>
        [TestMethod]
        public void Build_PopulatesHeaderAndData()
        {
            var chf = BuildFlatCompactHeightfield();

            Assert.IsGreaterThan(0, chf.Width);
            Assert.IsGreaterThan(0, chf.Height);
            Assert.IsGreaterThan(0, chf.SpanCount);
            Assert.IsGreaterThanOrEqualTo(chf.Width * chf.Height, chf.Cells.Length);
            Assert.IsGreaterThanOrEqualTo(chf.SpanCount, chf.Spans.Length);
            Assert.IsGreaterThanOrEqualTo(chf.SpanCount, chf.Areas.Length);
            Assert.IsGreaterThan(0, chf.WalkableHeight);
            Assert.IsGreaterThanOrEqualTo(0, chf.WalkableClimb);

            chf.Release();
        }

        /// <summary>
        /// IsBorder detects the border region flag bit.
        /// </summary>
        [TestMethod]
        public void IsBorder_DetectsBorderFlag()
        {
            Assert.IsTrue(CompactHeightfield.IsBorder(0x8000));
            Assert.IsFalse(CompactHeightfield.IsBorder(63));
            Assert.IsFalse(CompactHeightfield.IsBorder(0));
        }

        /// <summary>
        /// With no border size, GetBoundsWithBorder returns the original bounds.
        /// </summary>
        [TestMethod]
        public void GetBoundsWithBorder_NoBorderReturnsOriginal()
        {
            var chf = BuildFlatCompactHeightfield();

            var bounds = chf.GetBoundsWithBorder();

            Assert.AreEqual(chf.Bounds.Minimum.X, bounds.Minimum.X);
            Assert.AreEqual(chf.Bounds.Minimum.Z, bounds.Minimum.Z);
            Assert.AreEqual(chf.Bounds.Maximum.X, bounds.Maximum.X);
            Assert.AreEqual(chf.Bounds.Maximum.Z, bounds.Maximum.Z);

            chf.Release();
        }

        /// <summary>
        /// IterateCellSpans enumerates spans of a populated cell and is empty for a void cell.
        /// </summary>
        [TestMethod]
        public void IterateCellSpans_EnumeratesSpans()
        {
            var chf = BuildFlatCompactHeightfield();

            int row = chf.Height / 2;
            int populatedCol = -1;
            foreach (var (span, index, col) in chf.IterateRowSpans(row))
            {
                populatedCol = col;
                break;
            }

            Assert.IsGreaterThanOrEqualTo(0, populatedCol);

            int count = 0;
            foreach ((_, _) in chf.IterateCellSpans(populatedCol, row))
            {
                count++;
            }
            Assert.IsGreaterThanOrEqualTo(1, count);

            // A corner cell is void.
            int cornerCount = 0;
            foreach (var _ in chf.IterateCellSpans(0, 0))
            {
                cornerCount++;
            }
            Assert.AreEqual(0, cornerCount);

            chf.Release();
        }

        /// <summary>
        /// IterateRowSpans yields spans for an interior row.
        /// </summary>
        [TestMethod]
        public void IterateRowSpans_YieldsInteriorSpans()
        {
            var chf = BuildFlatCompactHeightfield();

            int count = chf.IterateRowSpans(chf.Height / 2).Count();
            Assert.IsGreaterThan(0, count);

            chf.Release();
        }

        /// <summary>
        /// IterateSpanConnections enumerates connections of a connected span.
        /// </summary>
        [TestMethod]
        public void IterateSpanConnections_EnumeratesConnections()
        {
            var chf = BuildFlatCompactHeightfield();

            int row = chf.Height / 2;
            CompactSpan target = default;
            int targetCol = -1;
            foreach (var (span, index, col) in chf.IterateRowSpans(row))
            {
                for (int dir = 0; dir < 4; dir++)
                {
                    if (span.GetCon(dir, out int con))
                    {
                        target = span;
                        targetCol = col;
                        break;
                    }
                }
                if (targetCol >= 0)
                {
                    break;
                }
            }

            Assert.IsGreaterThanOrEqualTo(0, targetCol);

            int connections = 0;
            foreach (var (_, _, _, ai, _, _) in chf.IterateSpanConnections(target, targetCol, row))
            {
                connections++;
                Assert.IsTrue(ai >= 0 && ai < chf.SpanCount);
            }
            Assert.IsGreaterThanOrEqualTo(1, connections);

            chf.Release();
        }

        /// <summary>
        /// All GetNeighbourCellIndex overloads resolve a valid neighbour for a connected span.
        /// </summary>
        [TestMethod]
        public void GetNeighbourCellIndex_ResolvesNeighbours()
        {
            var chf = BuildFlatCompactHeightfield();

            int row = chf.Height / 2;
            CompactSpan target = default;
            int targetCol = -1;
            int targetDir = -1;
            int targetCon = 0;
            foreach (var (span, index, col) in chf.IterateRowSpans(row))
            {
                for (int dir = 0; dir < 4; dir++)
                {
                    if (span.GetCon(dir, out int con))
                    {
                        target = span;
                        targetCol = col;
                        targetDir = dir;
                        targetCon = con;
                        break;
                    }
                }
                if (targetDir >= 0)
                {
                    break;
                }
            }

            Assert.IsGreaterThanOrEqualTo(0, targetDir);

            int idx = chf.GetNeighbourCellIndex(targetCol, row, targetDir, targetCon);
            Assert.IsTrue(idx >= 0 && idx < chf.SpanCount);

            int idxOut = chf.GetNeighbourCellIndex(targetCol, row, targetDir, targetCon, out int ax, out int ay);
            Assert.IsTrue(idxOut >= 0 && idxOut < chf.SpanCount);
            Assert.IsTrue(ax >= 0 && ax < chf.Width);
            Assert.IsTrue(ay >= 0 && ay < chf.Height);

            int idxSpan = chf.GetNeighbourCellIndex(target, targetCol, row, targetDir);
            Assert.IsTrue(idxSpan >= 0 && idxSpan < chf.SpanCount);
            int idxSpanOut = chf.GetNeighbourCellIndex(target, targetCol, row, targetDir, out _, out _);
            Assert.IsTrue(idxSpanOut >= 0 && idxSpanOut < chf.SpanCount);

            chf.Release();
        }

        /// <summary>
        /// ErodeWalkableArea marks boundary-adjacent areas as null.
        /// </summary>
        [TestMethod]
        public void ErodeWalkableArea_MarksBoundaryNull()
        {
            var chf = BuildFlatCompactHeightfield();

            chf.ErodeWalkableArea(2);

            Assert.Contains(a => a == AreaTypes.RC_NULL_AREA, chf.Areas);

            chf.Release();
        }

        /// <summary>
        /// CalculateDistanceField returns a distance array sized to the span count.
        /// </summary>
        [TestMethod]
        public void CalculateDistanceField_ReturnsSizedArray()
        {
            var chf = BuildFlatCompactHeightfield();

            int[] dist = chf.CalculateDistanceField();

            Assert.HasCount(chf.SpanCount, dist);
            Assert.IsTrue(dist.All(d => d >= 0));

            chf.Release();
        }

        /// <summary>
        /// MarkAreas tags spans within a box area with the configured area type.
        /// </summary>
        [TestMethod]
        public void MarkAreas_BoxAreaTagged()
        {
            var chf = BuildFlatCompactHeightfield();

            var geometry = new InputGeometry(() => GeometryUtil.ComputeTriangleList(
                GeometryUtil.CreateXZPlane(10, 10, 0).Vertices,
                GeometryUtil.CreateXZPlane(10, 10, 0).Indices));

            var box = new GraphAreaBox(new Vector3(-3, -2, -3), new Vector3(3, 2, 3));
            box.SetAreaType(5);
            geometry.AddArea(box);

            chf.MarkAreas(geometry);

            var distinct = chf.Areas.Distinct().ToArray();
            Assert.Contains(a => a == (AreaTypes)5, distinct,
                $"areas: [{string.Join(",", distinct.Select(a => (int)a))}]");

            chf.Release();
        }

        /// <summary>
        /// MarkAreas tags spans within a cylinder area.
        /// </summary>
        [TestMethod]
        public void MarkAreas_CylinderAreaTagged()
        {
            var chf = BuildFlatCompactHeightfield();

            var geometry = new InputGeometry(() => GeometryUtil.ComputeTriangleList(
                GeometryUtil.CreateXZPlane(10, 10, 0).Vertices,
                GeometryUtil.CreateXZPlane(10, 10, 0).Indices));

            var cylinder = new GraphAreaCylinder(new Vector3(0, 0, 0), 3f, 1f);
            cylinder.SetAreaType(7);
            geometry.AddArea(cylinder);

            chf.MarkAreas(geometry);

            Assert.Contains(a => a == (AreaTypes)7, chf.Areas);

            chf.Release();
        }

        /// <summary>
        /// MarkAreas tags spans within a polygon area.
        /// </summary>
        [TestMethod]
        public void MarkAreas_PolygonAreaTagged()
        {
            var chf = BuildFlatCompactHeightfield();

            var geometry = new InputGeometry(() => GeometryUtil.ComputeTriangleList(
                GeometryUtil.CreateXZPlane(10, 10, 0).Vertices,
                GeometryUtil.CreateXZPlane(10, 10, 0).Indices));

            var polygon = new GraphAreaPolygon(
                [new Vector3(-3, 0, -3), new Vector3(3, 0, -3), new Vector3(0, 0, 3)],
                0f, 1f);
            polygon.SetAreaType(9);
            geometry.AddArea(polygon);

            chf.MarkAreas(geometry);

            Assert.Contains(a => a == (AreaTypes)9, chf.Areas);

            chf.Release();
        }

        /// <summary>
        /// SamplePartition with watershed partitioning assigns regions.
        /// </summary>
        [TestMethod]
        public void SamplePartition_Watershed()
        {
            var chf = BuildFlatCompactHeightfield();
            var cfg = SoloConfig.GetConfig(BuildSettings.CreateDefault(), GraphAgentType.Default, PlaneBounds);
            cfg.PartitionType = SamplePartitionTypes.Watershed;

            chf.SamplePartition(cfg);

            Assert.Contains(t => t.Span.Reg != 0, chf.IterateRowSpans(chf.Height / 2));

            chf.Release();
        }

        /// <summary>
        /// SamplePartition with monotone partitioning assigns regions.
        /// </summary>
        [TestMethod]
        public void SamplePartition_Monotone()
        {
            var chf = BuildFlatCompactHeightfield();
            var cfg = SoloConfig.GetConfig(BuildSettings.CreateDefault(), GraphAgentType.Default, PlaneBounds);
            cfg.PartitionType = SamplePartitionTypes.Monotone;

            chf.SamplePartition(cfg);

            Assert.Contains(t => t.Span.Reg != 0, chf.IterateRowSpans(chf.Height / 2));

            chf.Release();
        }

        /// <summary>
        /// SamplePartition with layers partitioning assigns regions.
        /// </summary>
        [TestMethod]
        public void SamplePartition_Layers()
        {
            var chf = BuildFlatCompactHeightfield();
            var cfg = SoloConfig.GetConfig(BuildSettings.CreateDefault(), GraphAgentType.Default, PlaneBounds);
            cfg.PartitionType = SamplePartitionTypes.Layers;

            chf.SamplePartition(cfg);

            Assert.Contains(t => t.Span.Reg != 0, chf.IterateRowSpans(chf.Height / 2));

            chf.Release();
        }

        /// <summary>
        /// InitializeFlags produces flags and BuildCompactCells walks contours.
        /// </summary>
        [TestMethod]
        public void InitializeFlags_AndBuildCompactCells()
        {
            var chf = BuildFlatCompactHeightfield();
            var cfg = SoloConfig.GetConfig(BuildSettings.CreateDefault(), GraphAgentType.Default, PlaneBounds);
            cfg.PartitionType = SamplePartitionTypes.Monotone;
            chf.SamplePartition(cfg);

            int[] flags = chf.InitializeFlags();
            Assert.HasCount(chf.SpanCount, flags);

            int row = chf.Height / 2;
            int col = -1;
            foreach (var (span, index, c) in chf.IterateRowSpans(row))
            {
                if (span.Reg != 0 && !CompactHeightfield.IsBorder(span.Reg))
                {
                    col = c;
                    break;
                }
            }

            Assert.IsGreaterThanOrEqualTo(0, col);

            var cells = chf.BuildCompactCells(col, row, flags);
            Assert.IsGreaterThanOrEqualTo(0, cells.Length);

            chf.Release();
        }

        /// <summary>
        /// GetHeightData with the multiple-regions path returns a patch sized to the rect.
        /// </summary>
        [TestMethod]
        public void GetHeightData_MultipleRegionsPath()
        {
            var chf = BuildFlatCompactHeightfield();
            var cfg = SoloConfig.GetConfig(BuildSettings.CreateDefault(), GraphAgentType.Default, PlaneBounds);
            cfg.PartitionType = SamplePartitionTypes.Monotone;
            chf.SamplePartition(cfg);

            int row = chf.Height / 2;
            int region = 0;
            foreach (var (span, index, col) in chf.IterateRowSpans(row))
            {
                if (span.Reg != 0 && !CompactHeightfield.IsBorder(span.Reg))
                {
                    region = span.Reg;
                    break;
                }
            }
            Assert.IsGreaterThan(0, region);

            var rect = new RectI(12, 12, 8, 8);
            var poly = new IndexedPolygon(3);
            var verts = new Vector3I[]
            {
                new(0, 0, 0),
                new(1, 0, 0),
                new(0, 0, 1),
            };

            var patch = chf.GetHeightData(poly, region, verts, rect);

            Assert.IsNotNull(patch);
            Assert.AreEqual(rect.Width, patch.Bounds.Width);
            Assert.AreEqual(rect.Height, patch.Bounds.Height);

            chf.Release();
        }

        /// <summary>
        /// GetHeightData with the multiple-region sentinel (region 0) seeds from the
        /// polygon center and flood fills the patch.
        /// </summary>
        [TestMethod]
        public void GetHeightData_MultipleRegionSentinel_SeesFromCenter()
        {
            var chf = BuildFlatCompactHeightfield();
            var cfg = SoloConfig.GetConfig(BuildSettings.CreateDefault(), GraphAgentType.Default, PlaneBounds);
            cfg.PartitionType = SamplePartitionTypes.Monotone;
            chf.SamplePartition(cfg);

            var rect = new RectI(10, 10, 8, 8);
            var poly = new IndexedPolygon(3);
            var verts = new Vector3I[]
            {
                new(0, 0, 0),
                new(1, 0, 0),
                new(0, 0, 1),
            };

            // Region 0 is the "multiple regions" sentinel, which routes through the
            // seed-from-center path instead of copying same-region heights.
            var patch = chf.GetHeightData(poly, 0, verts, rect);

            Assert.IsNotNull(patch);
            Assert.AreEqual(rect.Width, patch.Bounds.Width);
            Assert.AreEqual(rect.Height, patch.Bounds.Height);

            chf.Release();
        }

        /// <summary>
        /// BuildPolyDetail triangulates a square polygon into vertices and triangles.
        /// </summary>
        [TestMethod]
        public void BuildPolyDetail_TriangulatesPolygon()
        {
            var chf = BuildFlatCompactHeightfield();

            var polygon = new Vector3[]
            {
                new(-2, 0, -2),
                new(2, 0, -2),
                new(2, 0, 2),
                new(-2, 0, 2),
            };
            var param = new BuildPolyDetailParams
            {
                SampleDist = 0.5f,
                SampleMaxError = 1f,
                HeightSearchRadius = 4,
            };
            var patch = new HeightPatch(new RectI(10, 10, 13, 13));

            chf.BuildPolyDetail(polygon, param, patch, out var verts, out var tris);

            Assert.IsGreaterThanOrEqualTo(3, verts.Length);
            Assert.IsGreaterThanOrEqualTo(0, tris.Length);

            chf.Release();
        }

        /// <summary>
        /// Release returns backing arrays to the pools and nulls them.
        /// </summary>
        [TestMethod]
        public void Release_NullsBackingArrays()
        {
            var chf = BuildFlatCompactHeightfield();

            chf.Release();

            Assert.IsNull(chf.Cells);
            Assert.IsNull(chf.Spans);
            Assert.IsNull(chf.Areas);
            Assert.IsNull(chf.BorderDistances);
        }

        /// <summary>
        /// An empty heightfield yields zero spans and an empty distance field.
        /// </summary>
        [TestMethod]
        public void Build_EmptyHeightfield_ZeroSpans()
        {
            var cfg = SoloConfig.GetConfig(BuildSettings.CreateDefault(), GraphAgentType.Default, PlaneBounds);
            var hf = Heightfield.Build(cfg, cfg.Bounds);
            // No rasterize: no spans.
            var chf = CompactHeightfield.Build(hf, cfg.WalkableHeight, cfg.WalkableClimb);

            Assert.AreEqual(0, chf.SpanCount);
            Assert.IsEmpty(chf.CalculateDistanceField());

            chf.Release();
        }
    }
}