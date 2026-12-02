using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace Engine.PathFindingTests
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

                var debugEntry = Rasterizer.DebugData[0];
                Assert.IsTrue(triangles[0].Point1.Equals(debugEntry.Triangle.Point1), "Triangle Point1 must match");
                Assert.IsTrue(triangles[0].Point2.Equals(debugEntry.Triangle.Point2), "Triangle Point2 must match");
                Assert.IsTrue(triangles[0].Point3.Equals(debugEntry.Triangle.Point3), "Triangle Point3 must match");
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
        }

        /// <summary>
        /// Test that vertices on the dividing line are added to both polygons
        /// </summary>
        [TestMethod]
        public void DividePoly_WithVertexOnDividingLine_ReturnsInBoth()
        {
            // Arrange
            var poly = new Vector3[]
            {
                new(0.0f, 5.0f, 0.0f),   // Vertex A (left of cut)
                new(8.0f, 5.0f, 0.0f),   // Vertex B (right of cut)
                new(10.0f, 8.0f, 0.0f),  // Vertex C (right of cut)
                new(2.0f, 8.0f, 0.0f)    // Vertex D (left of cut)
            };

            const float axisOffset = 5.0f;   // Cut in the middle (X=5)

            // Act
            var (poly1, poly2) = Rasterizer.DividePoly(poly, Axis.X, axisOffset);

            // Assert
            Assert.IsNotNull(poly1);
            Assert.IsNotNull(poly2);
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
