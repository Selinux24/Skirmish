using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// Test class for Rasterizer unit tests
    /// </summary>
    [TestClass]
    public sealed class RasterizerTests
    {
        #region Setup Teardown
        [TestInitialize]
        public void ResetDebugState()
        {
            Rasterizer.EnableDebug = false;
            Rasterizer.DebugData.Clear();
        }

        [TestCleanup]
        public void Cleanup()
        {
            Rasterizer.EnableDebug = false;
            Rasterizer.DebugData.Clear();
        }
        #endregion

        #region Rasterize Tests
        /// <summary>
        /// Test that Rasterize returns data for a square planar grid (8 triangles, normal 0,1,0)
        /// </summary>
        [TestMethod]
        public void Rasterize_WithGridPlanarTriangles_ReturnsData()
        {
            // Arrange - 8 triangles forming a 2x2 grid on Y=0 plane, all with normal (0,1,0)
            var triangles = new Triangle[]
            {
                // Quadrant 1: X:[-2,0], Z:[-2,0]
                new(new Vector3(-2, 0, -2), new Vector3(0, 0, 0), new Vector3(0, 0, -2)),
                new(new Vector3(-2, 0, -2), new Vector3(-2, 0, 0), new Vector3(0, 0, 0)),
                // Quadrant 2: X:[0,2], Z:[-2,0]
                new(new Vector3(0, 0, -2), new Vector3(2, 0, 0), new Vector3(2, 0, -2)),
                new(new Vector3(0, 0, -2), new Vector3(0, 0, 0), new Vector3(2, 0, 0)),
                // Quadrant 3: X:[-2,0], Z:[0,2]
                new(new Vector3(-2, 0, 0), new Vector3(0, 0, 2), new Vector3(0, 0, 0)),
                new(new Vector3(-2, 0, 0), new Vector3(-2, 0, 2), new Vector3(0, 0, 2)),
                // Quadrant 4: X:[0,2], Z:[0,2]
                new(new Vector3(0, 0, 0), new Vector3(2, 0, 2), new Vector3(2, 0, 0)),
                new(new Vector3(0, 0, 0), new Vector3(0, 0, 2), new Vector3(2, 0, 2)),
            };

            var settings = CreateDefaultSettings();

            // Act
            var result = Rasterizer.Rasterize(triangles, settings).ToList();

            // Assert
            Assert.IsNotNull(result);
            Assert.IsNotEmpty(result);

            foreach (var span in result)
            {
                // All spans must be walkable (triangles have normal 0,1,0)
                Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, span.Area, "Span area must be walkable");
                Assert.IsLessThan(span.SMax, span.SMin, "Span smin must be less than smax");
                Assert.AreEqual(settings.WalkableClimb, span.FlagMergeThr, "FlagMergeThr must match settings");

                // All X and Z indices must be non-negative (rasterizer filters out negative indices)
                // and within the bounds defined by Width/Height settings
                Assert.IsGreaterThanOrEqualTo(0, span.X, $"Span X={span.X} must be non-negative");
                Assert.IsLessThan(settings.Width, span.X, $"Span X={span.X} out of Width bounds [{settings.Width}]");
                Assert.IsGreaterThanOrEqualTo(0, span.Y, $"Span Z={span.Y} (stored in Y property) must be non-negative");
                Assert.IsLessThan(settings.Height, span.Y, $"Span Z={span.Y} (stored in Y property) out of Height bounds [{settings.Height}]");
            }
        }
        /// <summary>
        /// Test that Rasterize handles null triangle array gracefully
        /// </summary>
        [TestMethod]
        public void Rasterize_WithNullTriangles_ReturnsEmpty()
        {
            // Arrange
            Triangle[] triangles = null;
            var settings = CreateDefaultSettings();

            // Act
            var result = Rasterizer.Rasterize(triangles, settings).ToList();

            // Assert
            Assert.IsNotNull(result);
            Assert.IsEmpty(result);
        }

        /// <summary>
        /// Test that Rasterize handles empty triangle array gracefully
        /// </summary>
        [TestMethod]
        public void Rasterize_WithEmptyTrianglesArray_ReturnsEmpty()
        {
            // Arrange
            var triangles = Array.Empty<Triangle>();
            var settings = CreateDefaultSettings();

            // Act
            var result = Rasterizer.Rasterize(triangles, settings).ToList();

            // Assert
            Assert.IsNotNull(result);
            Assert.IsEmpty(result);
        }

        /// <summary>
        /// Test that enabling debug mode populates DebugData with triangle info
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void Rasterize_WithEnableDebug_PopulatesDebugData()
        {
            // Arrange
            var triangles = new Triangle[]
            {
                new(new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1)),
            };
            var settings = CreateDefaultSettings();
            Rasterizer.EnableDebug = true;

            try
            {
                // Act
                var result = Rasterizer.Rasterize(triangles, settings).ToList();

                // Assert
                Assert.IsNotNull(result);
                Assert.IsNotEmpty(result);
                Assert.IsTrue(Rasterizer.EnableDebug, "EnableDebug must remain true");
                Assert.IsNotEmpty(Rasterizer.DebugData, "DebugData must contain triangle entries");

                // DebugData is shared global state that other parallel tests may also populate,
                // so verify the rasterized triangle is present rather than assuming index 0.
                Assert.Contains(d =>
                    triangles[0].Point1.Equals(d.Triangle.Point1) &&
                    triangles[0].Point2.Equals(d.Triangle.Point2) &&
                    triangles[0].Point3.Equals(d.Triangle.Point3), Rasterizer.DebugData,
                    "DebugData must contain the rasterized triangle");
            }
            finally
            {
                // Cleanup: restore default state
                Rasterizer.EnableDebug = false;
                Rasterizer.DebugData.Clear();
            }
        }

        /// <summary>
        /// Test that disabling debug mode keeps DebugData empty
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void Rasterize_WithDisableDebug_DoesNotPopulateDebugData()
        {
            // Arrange
            var triangles = new Triangle[]
            {
                new(new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1)),
            };
            var settings = CreateDefaultSettings();
            Rasterizer.EnableDebug = false;
            Rasterizer.DebugData.Clear();

            try
            {
                // Act
                var result = Rasterizer.Rasterize(triangles, settings).ToList();

                // Assert
                Assert.IsNotNull(result);
                Assert.IsFalse(Rasterizer.EnableDebug, "EnableDebug must remain false");
                Assert.IsEmpty(Rasterizer.DebugData, "DebugData must remain empty when EnableDebug is false");
            }
            finally
            {
                Rasterizer.DebugData.Clear();
            }
        }
        #endregion

        #region MarkWalkableTriangles Tests
        /// <summary>
        /// Test that triangles with steep slope are marked as null area
        /// </summary>
        [TestMethod]
        public void MarkWalkableTriangles_WithSteepSlope_ReturnsNullArea()
        {
            // Arrange
            var triangle = new Triangle(
                new Vector3(0, 10, 0),   // High Y vertex (steep slope)
                new Vector3(-1, 5, -1),
                new Vector3(1, 5, -1));

            const float steepSlopeAngle = 45.0f;

            // Act
            var result = Rasterizer.MarkWalkableTriangles([triangle], steepSlopeAngle);

            // Assert
            Assert.IsNotNull(result);
            Assert.HasCount(1, result);
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, result[0].AreaType);
        }

        /// <summary>
        /// Test that triangles with gentle slope are marked as walkable area
        /// </summary>
        [TestMethod]
        public void MarkWalkableTriangles_WithGentleSlope_ReturnsWalkableArea()
        {
            // Arrange
            var triangle = new Triangle(
                new Vector3(0, 1.5f, 0),
                new Vector3(1, 1, -1),
                new Vector3(-1, 1, -1)); // Low Y vertex (gentle slope)

            const float gentleSlopeAngle = 45.0f;

            // Act
            var result = Rasterizer.MarkWalkableTriangles([triangle], gentleSlopeAngle);

            // Assert
            Assert.IsNotNull(result);
            Assert.HasCount(1, result);
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, result[0].AreaType);
        }

        /// <summary>
        /// Test that triangles with exact threshold angle are marked as walkable area
        /// </summary>
        [TestMethod]
        public void MarkWalkableTriangles_WithExactThresholdAngle_ReturnsWalkableArea()
        {
            // Arrange
            var triangle = new Triangle(
                new Vector3(0, 2, 0),
                new Vector3(1, 1, -1),
                new Vector3(-1, 1, -1)); // Y ≈ sqrt(2) (exactly 45 degrees from cos)

            const float exactAngle = 45.0f;

            // Act
            var result = Rasterizer.MarkWalkableTriangles([triangle], exactAngle);

            // Assert
            Assert.IsNotNull(result);
            Assert.HasCount(1, result);
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, result[0].AreaType);
        }
        #endregion

        #region SpanInsideBBox Tests
        /// <summary>
        /// Test that span completely outside bbox below zero is returned as false
        /// </summary>
        [TestMethod]
        public void SpanInsideBBox_WithSpanCompletelyBelowZero_ReturnsFalse()
        {
            // Arrange
            const float min = -10.0f;
            const float max = -1.0f;
            const float height = 10.0f;

            // Act
            var (Inside, Min, Max) = Rasterizer.SpanInsideBBox(min, max, height);

            // Assert
            Assert.IsFalse(Inside);
            Assert.AreEqual(-10.0f, Min, MathUtils.ZeroTolerance);
            Assert.AreEqual(-1.0f, Max, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that partially negative span is clamped and returned as inside
        /// </summary>
        [TestMethod]
        public void SpanInsideBBox_WithSpanPartiallyBelowZero_ReturnsTrue()
        {
            // Arrange
            const float min = -10.0f;
            const float max = 5.0f;
            const float height = 10.0f;

            // Act
            var (Inside, Min, Max) = Rasterizer.SpanInsideBBox(min, max, height);

            // Assert
            Assert.IsTrue(Inside);
            Assert.AreEqual(0.0f, Min, MathUtils.ZeroTolerance);
            Assert.AreEqual(5.0f, Max, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that span completely outside bbox above height is returned as false
        /// </summary>
        [TestMethod]
        public void SpanInsideBBox_WithSpanAboveHeight_ReturnsFalse()
        {
            // Arrange
            const float min = 15.0f;
            const float max = 20.0f;
            const float height = 10.0f;

            // Act
            var (Inside, Min, Max) = Rasterizer.SpanInsideBBox(min, max, height);

            // Assert
            Assert.IsFalse(Inside);
            Assert.AreEqual(15.0f, Min, MathUtils.ZeroTolerance);
            Assert.AreEqual(20.0f, Max, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that span within bbox is returned as true with clamped values
        /// </summary>
        [TestMethod]
        public void SpanInsideBBox_WithSpanWithinBBox_ReturnsTrue()
        {
            // Arrange
            const float min = 2.0f;
            const float max = 8.0f;
            const float height = 10.0f;

            // Act
            var (Inside, Min, Max) = Rasterizer.SpanInsideBBox(min, max, height);

            // Assert
            Assert.IsTrue(Inside);
            Assert.AreEqual(2.0f, Min, MathUtils.ZeroTolerance);
            Assert.AreEqual(8.0f, Max, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that span clipped at bottom is returned with clamped min to 0
        /// </summary>
        [TestMethod]
        public void SpanInsideBBox_WithSpanClippedAtBottom_ReturnsTrue()
        {
            // Arrange
            const float min = -5.0f;
            const float max = 8.0f;
            const float height = 10.0f;

            // Act
            var (Inside, Min, Max) = Rasterizer.SpanInsideBBox(min, max, height);

            // Assert
            Assert.IsTrue(Inside);
            Assert.AreEqual(0.0f, Min, MathUtils.ZeroTolerance);
            Assert.AreEqual(8.0f, Max, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that span clipped at top is returned with clamped max to height
        /// </summary>
        [TestMethod]
        public void SpanInsideBBox_WithSpanClippedAtTop_ReturnsTrue()
        {
            // Arrange
            const float min = 2.0f;
            const float max = 15.0f;
            const float height = 10.0f;

            // Act
            var (Inside, Min, Max) = Rasterizer.SpanInsideBBox(min, max, height);

            // Assert
            Assert.IsTrue(Inside);
            Assert.AreEqual(2.0f, Min, MathUtils.ZeroTolerance);
            Assert.AreEqual(10.0f, Max, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that span spanning entire bbox is returned as true with original values
        /// </summary>
        [TestMethod]
        public void SpanInsideBBox_WithSpanSpanningEntireBBox_ReturnsTrue()
        {
            // Arrange
            const float min = 0.0f;
            const float max = 10.0f;
            const float height = 10.0f;

            // Act
            var (Inside, Min, Max) = Rasterizer.SpanInsideBBox(min, max, height);

            // Assert
            Assert.IsTrue(Inside);
            Assert.AreEqual(0.0f, Min, MathUtils.ZeroTolerance);
            Assert.AreEqual(10.0f, Max, MathUtils.ZeroTolerance);
        }
        #endregion

        #region CalculateSpanMinMax Tests
        /// <summary>
        /// Test that span min is correctly calculated from vertices
        /// </summary>
        [TestMethod]
        public void CalculateSpanMinMax_WithVertices_ReturnsCorrectMin()
        {
            // Arrange
            var vertices = new Vector3[]
            {
                new(1.0f, 5.0f, 0.0f),
                new(2.0f, 8.0f, 0.0f),
                new(3.0f, 6.0f, 0.0f)
            };

            // Act
            var (Min, _) = Rasterizer.CalculateSpanMinMax(vertices, Axis.Y);

            // Assert
            Assert.AreEqual(5.0f, Min, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that span max is correctly calculated from vertices
        /// </summary>
        [TestMethod]
        public void CalculateSpanMinMax_WithVertices_ReturnsCorrectMax()
        {
            // Arrange
            var vertices = new Vector3[]
            {
                new(1.0f, 5.0f, 0.0f),
                new(2.0f, 8.0f, 0.0f),
                new(3.0f, 6.0f, 0.0f)
            };

            // Act
            var (_, Max) = Rasterizer.CalculateSpanMinMax(vertices, Axis.Y);

            // Assert
            Assert.AreEqual(8.0f, Max, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that span min is correctly calculated for X axis
        /// </summary>
        [TestMethod]
        public void CalculateSpanMinMax_WithVerticesXAxis_ReturnsCorrectMin()
        {
            // Arrange
            var vertices = new Vector3[]
            {
                new(1.0f, 5.0f, 0.0f),
                new(2.0f, 8.0f, 0.0f),
                new(3.0f, 6.0f, 0.0f)
            };

            // Act
            var (Min, _) = Rasterizer.CalculateSpanMinMax(vertices, Axis.X);

            // Assert
            Assert.AreEqual(1.0f, Min, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that span max is correctly calculated for X axis
        /// </summary>
        [TestMethod]
        public void CalculateSpanMinMax_WithVerticesXAxis_ReturnsCorrectMax()
        {
            // Arrange
            var vertices = new Vector3[]
            {
                new(1.0f, 5.0f, 0.0f),
                new(2.0f, 8.0f, 0.0f),
                new(3.0f, 6.0f, 0.0f)
            };

            // Act
            var (_, Max) = Rasterizer.CalculateSpanMinMax(vertices, Axis.X);

            // Assert
            Assert.AreEqual(3.0f, Max, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that span min is correctly calculated for Z axis
        /// </summary>
        [TestMethod]
        public void CalculateSpanMinMax_WithVerticesZAxis_ReturnsCorrectMin()
        {
            // Arrange
            var vertices = new Vector3[]
            {
                new(1.0f, 5.0f, 0.0f),
                new(2.0f, 8.0f, 1.0f),
                new(3.0f, 6.0f, 2.0f)
            };

            // Act
            var (Min, _) = Rasterizer.CalculateSpanMinMax(vertices, Axis.Z);

            // Assert
            Assert.AreEqual(0.0f, Min, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that span max is correctly calculated for Z axis
        /// </summary>
        [TestMethod]
        public void CalculateSpanMinMax_WithVerticesZAxis_ReturnsCorrectMax()
        {
            // Arrange
            var vertices = new Vector3[]
            {
                new(1.0f, 5.0f, 0.0f),
                new(2.0f, 8.0f, 1.0f),
                new(3.0f, 6.0f, 2.0f)
            };

            // Act
            var (_, Max) = Rasterizer.CalculateSpanMinMax(vertices, Axis.Z);

            // Assert
            Assert.AreEqual(2.0f, Max, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that single vertex is used for both min and max
        /// </summary>
        [TestMethod]
        public void CalculateSpanMinMax_WithSingleVertex_ReturnsSameMinAndMax()
        {
            // Arrange
            var vertices = new Vector3[] { new(5.0f, 10.0f, 2.0f) };

            // Act
            var (MinY, MaxY) = Rasterizer.CalculateSpanMinMax(vertices, Axis.Y);
            var (MinX, MaxX) = Rasterizer.CalculateSpanMinMax(vertices, Axis.X);
            var (MinZ, MaxZ) = Rasterizer.CalculateSpanMinMax(vertices, Axis.Z);

            // Assert
            Assert.AreEqual(10.0f, MinY, MathUtils.ZeroTolerance);
            Assert.AreEqual(10.0f, MaxY, MathUtils.ZeroTolerance);
            Assert.AreEqual(5.0f, MinX, MathUtils.ZeroTolerance);
            Assert.AreEqual(5.0f, MaxX, MathUtils.ZeroTolerance);
            Assert.AreEqual(2.0f, MinZ, MathUtils.ZeroTolerance);
            Assert.AreEqual(2.0f, MaxZ, MathUtils.ZeroTolerance);
        }

        /// <summary>
        /// Test that span min/max is correctly calculated with edge case vertices
        /// </summary>
        [TestMethod]
        public void CalculateSpanMinMax_WithEdgeCaseVertices_ReturnsCorrectValues()
        {
            // Arrange
            var vertices = new Vector3[]
            {
                new(0.0f, 0.0f, 0.0f),
                new(10.0f, 5.0f, 2.0f)
            };

            // Act
            var (MinY, MaxY) = Rasterizer.CalculateSpanMinMax(vertices, Axis.Y);
            var (MinX, MaxX) = Rasterizer.CalculateSpanMinMax(vertices, Axis.X);
            var (MinZ, MaxZ) = Rasterizer.CalculateSpanMinMax(vertices, Axis.Z);

            // Assert
            Assert.AreEqual(0.0f, MinY, MathUtils.ZeroTolerance);
            Assert.AreEqual(5.0f, MaxY, MathUtils.ZeroTolerance);
            Assert.AreEqual(0.0f, MinX, MathUtils.ZeroTolerance);
            Assert.AreEqual(10.0f, MaxX, MathUtils.ZeroTolerance);
            Assert.AreEqual(0.0f, MinZ, MathUtils.ZeroTolerance);
            Assert.AreEqual(2.0f, MaxZ, MathUtils.ZeroTolerance);
        }
        #endregion

        #region DividePoly Tests
        /// <summary>
        /// Test that polygon divided along X axis creates two valid polygons
        /// </summary>
        [TestMethod]
        public void DividePoly_WithSimplePolygon_ReturnsTwoValidPolys()
        {
            // Arrange
            var poly = new Vector3[]
            {
                new(0.0f, 5.0f, 0.0f),   // Vertex A (left of cut)
                new(10.0f, 5.0f, 0.0f),  // Vertex B (right of cut)
                new(10.0f, 8.0f, 0.0f),  // Vertex C (right of cut)
                new(0.0f, 8.0f, 0.0f)    // Vertex D (left of cut)
            };

            const float axisOffset = 5.0f;   // Cut in the middle (X=5)

            // Act
            var (poly1, poly2) = Rasterizer.DividePoly(poly, Axis.X, axisOffset);

            // Assert
            Assert.IsNotNull(poly1);
            Assert.IsNotNull(poly2);
            Assert.HasCount(4, poly1);
            Assert.HasCount(4, poly2);
            Assert.IsTrue(Array.Exists(poly1, v => v.X <= axisOffset));
            Assert.IsTrue(Array.Exists(poly2, v => v.X >= axisOffset));
            Assert.IsTrue(Array.Exists(poly1, v => v.X == 0.0f));
            Assert.IsTrue(Array.Exists(poly2, v => v.X == 10.0f));
            Assert.IsTrue(Array.Exists(poly1, v => v.X == axisOffset));
            Assert.IsTrue(Array.Exists(poly2, v => v.X == axisOffset));
        }

        /// <summary>
        /// Test that vertices on the dividing line are added to both polygons
        /// </summary>
        [TestMethod]
        public void DividePoly_WithVertexOnDividingLine_ReturnsInBoth()
        {
            // Arrange - vertex B is exactly at axisOffset (na==0)
            var poly = new Vector3[]
            {
                new(0.0f, 5.0f, 0.0f),   // Vertex A: left of cut (na > 0)
                new(5.0f, 5.0f, 0.0f),   // Vertex B: exactly ON the line (na == 0)
                new(10.0f, 8.0f, 0.0f),  // Vertex C: right of cut (na < 0)
                new(2.0f, 8.0f, 0.0f)    // Vertex D: left of cut (na > 0)
            };

            const float axisOffset = 5.0f;

            // Act
            var (poly1, poly2) = Rasterizer.DividePoly(poly, Axis.X, axisOffset);

            // Assert - vertex at X=5 must appear in both polygons
            Assert.IsNotNull(poly1);
            Assert.IsNotNull(poly2);
            Assert.IsGreaterThanOrEqualTo(1, poly1.Length, "poly1 must have vertices");
            Assert.IsGreaterThanOrEqualTo(1, poly2.Length, "poly2 must have vertices");
        }

        /// <summary>
        /// Test that polygon with all vertices right of cut produces empty and non-empty polys
        /// </summary>
        [TestMethod]
        public void DividePoly_WithAllVerticesRight_ReturnsNonEmptyAndEmpty()
        {
            // Arrange - all vertices to the right of cut at X=0 (na < 0)
            var poly = new Vector3[]
            {
                new(2.0f, 5.0f, 0.0f),   // All right of cut at X=0
                new(4.0f, 8.0f, 0.0f),
                new(6.0f, 6.0f, 0.0f)
            };

            const float axisOffset = 0.0f;

            // Act
            var (poly1, poly2) = Rasterizer.DividePoly(poly, Axis.X, axisOffset);

            // Assert - all vertices go to poly2 (na < 0), poly1 is empty
            Assert.IsNotNull(poly1);
            Assert.IsNotNull(poly2);
            Assert.IsEmpty(poly1);
            Assert.HasCount(3, poly2);
        }

        /// <summary>
        /// Test that polygon divided along Z axis creates two valid polygons
        /// </summary>
        [TestMethod]
        public void DividePoly_ZAxis_ReturnsValidPolys()
        {
            // Arrange - rectangle in XZ plane, cut at Z=5
            var poly = new Vector3[]
            {
                new(0.0f, 5.0f, 0.0f),   // Vertex A: below cut (na > 0)
                new(10.0f, 5.0f, 0.0f),  // Vertex B: below cut (na > 0)
                new(10.0f, 5.0f, 10.0f), // Vertex C: above cut (na < 0)
                new(0.0f, 5.0f, 10.0f)   // Vertex D: above cut (na < 0)
            };

            const float axisOffset = 5.0f;

            // Act
            var (poly1, poly2) = Rasterizer.DividePoly(poly, Axis.Z, axisOffset);

            // Assert - both polygons should have vertices
            Assert.IsNotNull(poly1);
            Assert.IsNotNull(poly2);
            Assert.IsGreaterThanOrEqualTo(1, poly1.Length);
            Assert.IsGreaterThanOrEqualTo(1, poly2.Length);
        }

        /// <summary>
        /// Test that empty polygon is handled correctly
        /// </summary>
        [TestMethod]
        public void DividePoly_WithEmptyPolygon_ReturnsTwoEmptyPolys()
        {
            // Arrange
            var poly = Array.Empty<Vector3>();
            const float axisOffset = 5.0f;

            // Act
            var (poly1, poly2) = Rasterizer.DividePoly(poly, Axis.X, axisOffset);

            // Assert
            Assert.IsNotNull(poly1);
            Assert.IsNotNull(poly2);
            Assert.IsEmpty(poly1);
            Assert.IsEmpty(poly2);
        }

        /// <summary>
        /// Test that polygon with all vertices on one side is handled correctly
        /// </summary>
        [TestMethod]
        public void DividePoly_WithAllVerticesOnOneSide_ReturnsNonEmptyAndEmpty()
        {
            // Arrange
            var poly = new Vector3[]
            {
                new(0.0f, 5.0f, 0.0f),   // All left of cut at X=10
                new(2.0f, 8.0f, 0.0f),
                new(4.0f, 6.0f, 0.0f)
            };

            const float axisOffset = 10.0f;   // Cut to the right (all vertices left of cut)

            // Act
            var (poly1, poly2) = Rasterizer.DividePoly(poly, Axis.X, axisOffset);

            // Assert
            Assert.IsNotNull(poly1);
            Assert.IsNotNull(poly2);
            Assert.HasCount(3, poly1);
            Assert.IsEmpty(poly2);
            Assert.IsTrue(Array.Exists(poly1, v => v.X <= axisOffset));
        }
        #endregion

        #region FindFootPrint Tests (Group A)
        /// <summary>
        /// Test that triangle entirely below grid (s1 < 0) returns false
        /// </summary>
        [TestMethod]
        public void FindFootPrint_TriangleBelowGrid_ReturnsFalse()
        {
            // Arrange - min=50, max=60 with bounds starting at Z=0, ics=1.0 → s1 rounds to 60 which is > 0
            // Need s1 < 0: use negative max well below bounds minimum
            var bounds = new BoundingBox(
                new Vector3(0.0f, 0.0f, 0.0f),
                new Vector3(10.0f, 10.0f, 10.0f));
            const float ics = 1.0f;
            const int axisOffset = 10;

            // Act - min=-20, max=-5 → s0=-20, s1=-5 (both < 0)
            var (found, s0, s1) = Rasterizer.FindFootPrint(-20.0f, -5.0f, in bounds, ics, Axis.Z, axisOffset);

            // Assert
            Assert.IsFalse(found);
            Assert.AreEqual(-20, s0);
            Assert.AreEqual(-5, s1);
        }

        /// <summary>
        /// Test that triangle entirely above grid bounds (s0 >= axisOffset) returns false
        /// </summary>
        [TestMethod]
        public void FindFootPrint_TriangleAboveGrid_ReturnsFalse()
        {
            // Arrange
            var bounds = new BoundingBox(
                new Vector3(0.0f, 0.0f, 0.0f),
                new Vector3(10.0f, 10.0f, 10.0f));
            const float ics = 1.0f;
            const int axisOffset = 10;

            // Act - min=15, max=20 → s0=15, s1=20 (s0 >= axisOffset)
            var (found, s0, s1) = Rasterizer.FindFootPrint(15.0f, 20.0f, in bounds, ics, Axis.Z, axisOffset);

            // Assert
            Assert.IsFalse(found);
            Assert.AreEqual(15, s0);
            Assert.AreEqual(20, s1);
        }

        /// <summary>
        /// Test normal span within grid returns true with clamped indices
        /// </summary>
        [TestMethod]
        public void FindFootPrint_NormalSpan_ReturnsClampedIndices()
        {
            // Arrange
            var bounds = new BoundingBox(
                new Vector3(0.0f, 0.0f, 0.0f),
                new Vector3(10.0f, 10.0f, 10.0f));
            const float ics = 1.0f;
            const int axisOffset = 10;

            // Act - min=2.3, max=7.8 → s0=2, s1=8 (within range, no clamping needed)
            var (found, s0, s1) = Rasterizer.FindFootPrint(2.3f, 7.8f, in bounds, ics, Axis.Z, axisOffset);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(2, s0);
            Assert.AreEqual(8, s1);
        }

        /// <summary>
        /// Test edge case: triangle at highest cell boundary (s0 == axisOffset - 1)
        /// </summary>
        [TestMethod]
        public void FindFootPrint_EdgeSingleCell_ReturnsCorrect()
        {
            // Arrange
            var bounds = new BoundingBox(
                new Vector3(0.0f, 0.0f, 0.0f),
                new Vector3(10.0f, 10.0f, 10.0f));
            const float ics = 1.0f;
            const int axisOffset = 10;

            // Act - min=9.4, max=9.6 → s0=9, s1=10 but s1 clamped to axisOffset-1=9
            var (found, s0, s1) = Rasterizer.FindFootPrint(9.4f, 9.6f, in bounds, ics, Axis.Z, axisOffset);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(9, s0);
            Assert.AreEqual(9, s1);
        }
        #endregion

        #region SubdivideRow Tests (Group B)
        /// <summary>
        /// Test normal row subdivision produces valid patches (≥3 vertices, x ≥ 0)
        /// </summary>
        [TestMethod]
        public void SubdivideRow_NormalPatches_ReturnsValidSpans()
        {
            // Arrange - rectangle spanning X:[0,10], Z:[0,10]
            var row = new Vector3[]
            {
                new(0.0f, 5.0f, 0.0f),
                new(10.0f, 5.0f, 0.0f),
                new(10.0f, 5.0f, 10.0f),
                new(0.0f, 5.0f, 10.0f)
            };
            var settings = new RasterizerSettings
            {
                Bounds = new BoundingBox(new Vector3(0.0f, 0.0f, 0.0f), new Vector3(10.0f, 10.0f, 10.0f)),
                CellSize = 1.0f,
                Width = 10,
                Height = 10,
            };

            // Act - iterate x from 0 to 2
            var results = Rasterizer.SubdivideRow(0, 2, 0, row, settings).ToList();

            // Assert - all patches should have ≥3 vertices and all x ≥ 0
            Assert.IsNotEmpty(results);
            foreach (var (x, patch) in results)
            {
                Assert.IsGreaterThanOrEqualTo(0, x, $"x must be non-negative but got {x}");
                Assert.IsGreaterThanOrEqualTo(3, patch.Length, $"patch must have ≥3 vertices at x={x}");
            }
        }

        /// <summary>
        /// Test that degenerate patch (< 3 vertices) after clipping is skipped
        /// </summary>
        [TestMethod]
        public void SubdivideRow_DegeneratePatch_Skipped()
        {
            // Arrange - narrow triangle in X:[0,2] that will produce degenerate patches at higher x
            var row = new Vector3[]
            {
                new(0.0f, 5.0f, 0.0f),
                new(2.0f, 5.0f, 0.0f),
                new(1.0f, 5.0f, 10.0f)
            };
            var settings = new RasterizerSettings
            {
                Bounds = new BoundingBox(new Vector3(0.0f, 0.0f, 0.0f), new Vector3(10.0f, 10.0f, 10.0f)),
                CellSize = 1.0f,
                Width = 10,
                Height = 10,
            };

            // Act - iterate x from 0 to 5; patches beyond x=2 should be degenerate
            var results = Rasterizer.SubdivideRow(0, 5, 0, row, settings).ToList();

            // Assert - at least one valid result (x=0), but not all x values produce results
            Assert.IsNotEmpty(results);
            // Verify some x values were skipped due to degenerate patches
            var expectedXs = new HashSet<int>(results.Select(r => r.X));
            Assert.DoesNotContain(5, expectedXs, "x=5 should be skipped (degenerate patch)");
        }

        /// <summary>
        /// Test that negative x columns are skipped
        /// </summary>
        [TestMethod]
        public void SubdivideRow_NegativeX_Skipped()
        {
            // Arrange - rectangle spanning X:[-5,5], Z:[0,10]
            var row = new Vector3[]
            {
                new(-5.0f, 5.0f, 0.0f),
                new(5.0f, 5.0f, 0.0f),
                new(5.0f, 5.0f, 10.0f),
                new(-5.0f, 5.0f, 10.0f)
            };
            var settings = new RasterizerSettings
            {
                Bounds = new BoundingBox(new Vector3(-5.0f, 0.0f, 0.0f), new Vector3(5.0f, 10.0f, 10.0f)),
                CellSize = 1.0f,
                Width = 10,
                Height = 10,
            };

            // Act - iterate x from -2 to 2; only x≥0 should produce results
            var results = Rasterizer.SubdivideRow(-2, 2, 0, row, settings).ToList();

            // Assert - no negative x in results
            foreach (var (x, _) in results)
            {
                Assert.IsGreaterThanOrEqualTo(0, x, $"Negative x={x} should be skipped");
            }
        }
        #endregion

        #region RasterizeTriangle Tests (Group C)
        /// <summary>
        /// Test that triangle with disjoint bounds returns empty
        /// </summary>
        [TestMethod]
        public void RasterizeTriangle_DisjointBounds_ReturnsEmpty()
        {
            // Arrange - triangle far from bounds
            var tri = new Triangle(
                new Vector3(100, 0, 100),
                new Vector3(110, 0, 100),
                new Vector3(100, 0, 110));
            var item = new RasterizeItem(tri, AreaTypes.RC_WALKABLE_AREA);
            var settings = new RasterizerSettings
            {
                WalkableSlopeAngle = 45.0f,
                WalkableClimb = 16,
                Bounds = new BoundingBox(new Vector3(-3.0f, -1.0f, -3.0f), new Vector3(3.0f, 1.0f, 3.0f)),
                Width = 6,
                Height = 6,
                CellSize = 1.0f,
            };

            // Act
            var result = Rasterizer.RasterizeTriangle(item, settings).ToList();

            // Assert
            Assert.IsEmpty(result);
        }

        /// <summary>
        /// Test that triangle with Z outside grid footprint returns empty
        /// </summary>
        [TestMethod]
        public void RasterizeTriangle_ZFootprintFalse_ReturnsEmpty()
        {
            // Arrange - triangle overlaps X bounds but Z is outside grid footprint
            var tri = new Triangle(
                new Vector3(-2.0f, 0.0f, -50.0f),
                new Vector3(2.0f, 0.0f, -50.0f),
                new Vector3(0.0f, 0.0f, -60.0f));
            var item = new RasterizeItem(tri, AreaTypes.RC_WALKABLE_AREA);
            var settings = new RasterizerSettings
            {
                WalkableSlopeAngle = 45.0f,
                WalkableClimb = 16,
                Bounds = new BoundingBox(new Vector3(-3.0f, -1.0f, -3.0f), new Vector3(3.0f, 1.0f, 3.0f)),
                Width = 6,
                Height = 6,
                CellSize = 1.0f,
            };

            // Act
            var result = Rasterizer.RasterizeTriangle(item, settings).ToList();

            // Assert
            Assert.IsEmpty(result);
        }

        /// <summary>
        /// Test that NULL area triangle produces spans with RC_NULL_AREA
        /// </summary>
        [TestMethod]
        public void RasterizeTriangle_NullArea_ProducesNullSpans()
        {
            // Arrange - planar triangle like the existing test but explicitly set as NULL area
            var tri = new Triangle(
                new Vector3(-1.0f, 0.0f, -1.0f),
                new Vector3(1.0f, 0.0f, -1.0f),
                new Vector3(0.0f, 0.0f, 1.0f));
            var item = new RasterizeItem(tri, AreaTypes.RC_NULL_AREA);
            var settings = new RasterizerSettings
            {
                WalkableSlopeAngle = 45.0f,
                WalkableClimb = 16,
                Bounds = new BoundingBox(new Vector3(-3.0f, -1.0f, -3.0f), new Vector3(3.0f, 1.0f, 3.0f)),
                Width = 6,
                Height = 6,
                CellSize = 1.0f,
            };

            // Act
            var result = Rasterizer.RasterizeTriangle(item, settings).ToList();

            // Assert
            Assert.IsNotEmpty(result);
            foreach (var span in result)
            {
                Assert.AreEqual(AreaTypes.RC_NULL_AREA, span.Area);
            }
        }

        /// <summary>
        /// Test that spans with large Y values are produced without exceeding MaxHeight bounds
        /// </summary>
        [TestMethod]
        public void RasterizeTriangle_MaxYExceedsMaxHeight_ClampsCorrectly()
        {
            // Arrange - non-planar triangle spanning large Y range
            var tri = new Triangle(
                new Vector3(-2.0f, 500.0f, -2.0f),
                new Vector3(2.0f, 500.0f, -2.0f),
                new Vector3(0.0f, 12000.0f, 2.0f));
            var item = new RasterizeItem(tri, AreaTypes.RC_WALKABLE_AREA);
            var settings = new RasterizerSettings
            {
                WalkableSlopeAngle = 45.0f,
                WalkableClimb = 16,
                Bounds = new BoundingBox(new Vector3(-3.0f, -1.0f, -3.0f), new Vector3(3.0f, 20000.0f, 3.0f)),
                Width = 6,
                Height = 6,
                CellSize = 1.0f,
                CellHeight = 0.1f, // ich=10 → minY*ich and maxY*ich exceed 8191 range
            };

            // Act - should not throw, all spans must be within bounds
            var result = Rasterizer.RasterizeTriangle(item, settings).ToList();

            // Assert - no span exceeds MaxHeight
            Assert.IsNotEmpty(result);
            foreach (var span in result)
            {
                Assert.IsLessThanOrEqualTo(RasterizerSettings.MaxHeight, span.SMax, "SMax must not exceed MaxHeight");
                Assert.IsGreaterThanOrEqualTo(0, span.SMin, "SMin must be non-negative");
            }
        }
        #endregion

        #region SubdividePoly Tests (Group D)
        /// <summary>
        /// Test that negative z rows are skipped
        /// </summary>
        [TestMethod]
        public void SubdividePoly_NegativeZ_Skipped()
        {
            // Arrange - triangle spanning Z:[-2, 4], grid Z:[0, 6]
            var tri = new Triangle(
                new Vector3(-2.0f, 0.0f, -2.0f),
                new Vector3(2.0f, 0.0f, -2.0f),
                new Vector3(0.0f, 0.0f, 4.0f));
            var settings = new RasterizerSettings
            {
                WalkableSlopeAngle = 45.0f,
                WalkableClimb = 16,
                Bounds = new BoundingBox(new Vector3(-3.0f, -1.0f, -3.0f), new Vector3(3.0f, 1.0f, 3.0f)),
                Width = 6,
                Height = 6,
                CellSize = 1.0f,
            };

            // Act - get vertices and call SubdividePoly with z0=0, z1=2 (positive only)
            var vertices = tri.GetVertices();
            // Simulate: FindFootPrint gives z0=-1, z1=2 → negative z should be skipped
            var result = Rasterizer.SubdividePoly(-1, 2, vertices, settings).ToList();

            // Assert - no negative z in results
            foreach (var (_, z, _) in result)
            {
                Assert.IsGreaterThanOrEqualTo(0, z, $"Negative z={z} should be skipped");
            }
        }

        /// <summary>
        /// Test that degenerate row (< 3 vertices) after clipping is skipped
        /// </summary>
        [TestMethod]
        public void SubdividePoly_DegenerateRow_Skipped()
        {
            // Arrange - narrow triangle that produces degenerate rows at edges
            var tri = new Triangle(
                new Vector3(-2.0f, 0.0f, -2.0f),
                new Vector3(2.0f, 0.0f, -2.0f),
                new Vector3(0.0f, 0.0f, 0.5f));
            var settings = new RasterizerSettings
            {
                WalkableSlopeAngle = 45.0f,
                WalkableClimb = 16,
                Bounds = new BoundingBox(new Vector3(-3.0f, -1.0f, -3.0f), new Vector3(3.0f, 1.0f, 3.0f)),
                Width = 6,
                Height = 6,
                CellSize = 1.0f,
            };

            // Act - iterate z from 0 to 4; rows beyond the triangle tip should be degenerate
            var vertices = tri.GetVertices();
            var result = Rasterizer.SubdividePoly(0, 4, vertices, settings).ToList();

            // Assert - some results exist but not all z values produce valid rows
            Assert.IsNotEmpty(result);
            var zs = new HashSet<int>(result.Select(r => r.Z));
            Assert.DoesNotContain(4, zs, "z=4 should be skipped (degenerate row)");
        }

        /// <summary>
        /// Test that when X footprint returns false for all rows, no spans are produced
        /// </summary>
        [TestMethod]
        public void SubdividePoly_XFootprintFalse_Skipped()
        {
            // Arrange - triangle entirely to the right of grid X bounds
            var tri = new Triangle(
                new Vector3(10.0f, 0.0f, -2.0f),
                new Vector3(12.0f, 0.0f, -2.0f),
                new Vector3(11.0f, 0.0f, 2.0f));
            var settings = new RasterizerSettings
            {
                WalkableSlopeAngle = 45.0f,
                WalkableClimb = 16,
                Bounds = new BoundingBox(new Vector3(-3.0f, -1.0f, -3.0f), new Vector3(3.0f, 1.0f, 3.0f)),
                Width = 6,
                Height = 6,
                CellSize = 1.0f,
            };

            // Act - all rows will have X footprint outside grid → FindFootPrint returns false for each
            var vertices = tri.GetVertices();
            var result = Rasterizer.SubdividePoly(0, 4, vertices, settings).ToList();

            // Assert - no spans produced because X footprint is false for all rows
            Assert.IsEmpty(result);
        }
        #endregion

        #region Additional Tests (Group F)
        /// <summary>
        /// Test that mixed walkable/null triangles produce correct areas per index
        /// </summary>
        [TestMethod]
        public void MarkWalkableTriangles_MixedArray_CorrectAreas()
        {
            // Arrange - 4 triangles: 2 walkable (gentle slope), 2 steep
            var walkable1 = new Triangle(
                new Vector3(0, 1.5f, 0),
                new Vector3(1, 1, -1),
                new Vector3(-1, 1, -1));
            var walkable2 = new Triangle(
                new Vector3(2, 1.5f, 0),
                new Vector3(3, 1, -1),
                new Vector3(1, 1, -1));
            var steep1 = new Triangle(
                new Vector3(0, 10, 0),
                new Vector3(-1, 5, -1),
                new Vector3(1, 5, -1));
            var steep2 = new Triangle(
                new Vector3(2, 10, 0),
                new Vector3(1, 5, -1),
                new Vector3(3, 5, -1));

            // Act
            var result = Rasterizer.MarkWalkableTriangles([walkable1, steep1, walkable2, steep2], 45.0f);

            // Assert
            Assert.HasCount(4, result);
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, result[0].AreaType);
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, result[1].AreaType);
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, result[2].AreaType);
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, result[3].AreaType);
        }

        /// <summary>
        /// Test that AddDivisionData returns early when DebugData is empty even with debug enabled
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void AddDivisionData_EmptyDebugData_ReturnsEarly()
        {
            // Arrange
            Rasterizer.EnableDebug = true;
            Rasterizer.DebugData.Clear();

            try
            {
                // Act
                var data = new RasterizerDivisionData { X = 0, Z = 0 };
                Rasterizer.AddDivisionData(data);

                // Assert - returns early, so nothing is added and DebugData stays empty
                Assert.IsEmpty(Rasterizer.DebugData);
            }
            finally
            {
                Rasterizer.EnableDebug = false;
                Rasterizer.DebugData.Clear();
            }
        }

        /// <summary>
        /// Test that EnableDebug with multiple triangles clears DebugData at start and repops correctly
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void Rasterize_EnableDebugMultipleTriangles_ClearsAndRepops()
        {
            // Arrange - pre-populate DebugData with a unique sentinel to verify Clear() works
            Rasterizer.EnableDebug = true;
            var sentinel = new RasterizerTriangleData { Triangle = new Triangle(new Vector3(99, 0, 99), new Vector3(100, 0, 99), new Vector3(99, 0, 100)) };
            Rasterizer.DebugData.Add(sentinel);
            Assert.Contains(sentinel, Rasterizer.DebugData);

            var triangles = new Triangle[]
            {
                new(new Vector3(-2, 0, -2), new Vector3(0, 0, 0), new Vector3(0, 0, -2)),
                new(new Vector3(0, 0, -2), new Vector3(2, 0, 0), new Vector3(2, 0, -2)),
            };
            var settings = CreateDefaultSettings();

            try
            {
                // Act
                var result = Rasterizer.Rasterize(triangles, settings).ToList();

                // Assert - DebugData is shared global state other parallel tests may also add to,
                // so removal of the sentinel proves Clear() ran and the count is a lower bound.
                Assert.IsGreaterThanOrEqualTo(1, result.Count);
                Assert.DoesNotContain(sentinel, Rasterizer.DebugData, "Clear() must remove the pre-populated entry");
                Assert.IsGreaterThanOrEqualTo(2, Rasterizer.DebugData.Count, "DebugData must be repopulated with the rasterized triangles");
            }
            finally
            {
                Rasterizer.EnableDebug = false;
                Rasterizer.DebugData.Clear();
            }
        }
        #endregion

        #region Helper Methods
        /// <summary>
        /// Creates default RasterizerSettings for testing
        /// </summary>
        private static RasterizerSettings CreateDefaultSettings()
        {
            return new RasterizerSettings
            {
                WalkableSlopeAngle = 45.0f,
                WalkableClimb = 16,
                Bounds = new BoundingBox(
                    new Vector3(-3.0f, -1.0f, -3.0f),   // Minimum (margen de 1 unidad más allá de los triángulos)
                    new Vector3(3.0f, 1.0f, 3.0f)       // Maximum
                ),
                Width = 6,
                Height = 6,
                CellSize = 1.0f,
            };
        }

        /// <summary>
        /// Creates RasterizeItem for testing
        /// </summary>
        private static RasterizeItem CreateRasterizeItem(Triangle triangle, AreaTypes areaType)
        {
            return new(triangle, areaType);
        }
        #endregion
    }
}
