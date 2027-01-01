using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the analytical height map surface sampler
    /// </summary>
    /// <remarks>
    /// The sampler must reproduce the shaped surface the geometry builder writes, so the tests check
    /// the bilinear heights against hand computed values, the central difference normal and the
    /// rejected queries outside the map
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class HeightmapSurfaceSamplerTests
    {
        const float Tolerance = 1e-4f;

        /// <summary>
        /// Builds a curve that evaluates to a constant value
        /// </summary>
        static Curve ConstantCurve(float value)
        {
            var curve = new Curve();
            curve.Keys.Add(new CurveKey(0f, value));
            return curve;
        }

        /// <summary>
        /// Builds the identity curve over the unit range. The Hermite tangents cancel the spline curvature, leaving a linear ramp
        /// </summary>
        static Curve IdentityCurve()
        {
            var curve = new Curve();
            curve.Keys.Add(new CurveKey(0f, 0f, 0f, 1f));
            curve.Keys.Add(new CurveKey(1f, 1f, 1f, 0f));
            return curve;
        }

        /// <summary>
        /// Building the sampler without a height map must throw
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldThrowWithoutHeightmap()
        {
            // Act && Assert
            Assert.Throws<ArgumentNullException>(
                () => new HeightmapSurfaceSampler(null, 1f, 1f, ConstantCurve(1f)),
                "A missing height map must be rejected");
        }

        /// <summary>
        /// A degenerate map must reject every query
        /// </summary>
        [TestMethod()]
        public void TryGetSurfaceHeight_WithDegenerateMap_ShouldReject()
        {
            // Arrange
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[1, 1] });
            var sampler = new HeightmapSurfaceSampler(map, 1f, 1f, ConstantCurve(1f));

            // Act && Assert
            Assert.IsFalse(sampler.TryGetSurfaceHeight(Vector2.Zero, out _), "A degenerate map must reject the height query");
            Assert.IsFalse(sampler.TryGetSurfaceNormal(Vector2.Zero, out _), "A degenerate map must reject the normal query");
        }

        /// <summary>
        /// A missing height curve must reject every query
        /// </summary>
        [TestMethod()]
        public void TryGetSurfaceHeight_WithoutCurve_ShouldReject()
        {
            // Arrange
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[4, 4] });
            var sampler = new HeightmapSurfaceSampler(map, 1f, 1f, null);

            // Act && Assert
            Assert.IsFalse(sampler.TryGetSurfaceHeight(Vector2.Zero, out _), "A missing curve must reject the height query");
        }

        /// <summary>
        /// A flat map must sample the scaled cell height everywhere inside the map
        /// </summary>
        [TestMethod()]
        public void TryGetSurfaceHeight_WithFlatMap_ShouldSampleTheScaledHeight()
        {
            // Arrange
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[4, 4] });
            var sampler = new HeightmapSurfaceSampler(map, 2f, 5f, ConstantCurve(1f));

            // Act && Assert
            //A 4x4 map with cell size 2 spans [-3, 3] on both axes
            Assert.IsTrue(sampler.TryGetSurfaceHeight(new Vector2(-3f, -3f), out float corner), "The map corner must be sampleable");
            Assert.AreEqual(5f, corner, Tolerance, "The flat height must be scaled by the maximum height");

            Assert.IsTrue(sampler.TryGetSurfaceHeight(Vector2.Zero, out float center), "The map center must be sampleable");
            Assert.AreEqual(5f, center, Tolerance, "The flat height must be the same at the center");

            Assert.IsTrue(sampler.TryGetSurfaceHeight(new Vector2(3f, 3f), out float last), "The map far corner must be sampleable");
            Assert.AreEqual(5f, last, Tolerance, "The flat height must be the same at the far corner");
        }

        /// <summary>
        /// A sloped map must bilinear interpolate between the corner heights
        /// </summary>
        [TestMethod()]
        public void TryGetSurfaceHeight_WithSlopedMap_ShouldInterpolate()
        {
            // Arrange
            //Rows drive the X axis (depth), so the height grows one third per cell along X
            var heights = new float[4, 4];
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    heights[y, x] = y / 3f;
                }
            }
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = heights });
            var sampler = new HeightmapSurfaceSampler(map, 2f, 2f, IdentityCurve());

            // Act && Assert
            //Cell heights are 0, 1/3, 2/3, 1 along X, scaled by two, placed at X = -3, -1, 1, 3
            Assert.IsTrue(sampler.TryGetSurfaceHeight(new Vector2(-3f, 0f), out float start), "The low edge must be sampleable");
            Assert.AreEqual(0f, start, Tolerance, "The low edge must return the first cell height");

            Assert.IsTrue(sampler.TryGetSurfaceHeight(new Vector2(0f, 0f), out float middle), "The middle cell boundary must be sampleable");
            Assert.AreEqual(1f, middle, Tolerance, "The middle of the slope must return the interpolated height");

            Assert.IsTrue(sampler.TryGetSurfaceHeight(new Vector2(-2f, 0f), out float quarter), "The quarter cell point must be sampleable");
            Assert.AreEqual(1f / 3f, quarter, Tolerance, "The quarter point must return the half interpolated height");
        }

        /// <summary>
        /// Queries outside the map extent must be rejected
        /// </summary>
        [TestMethod()]
        public void TryGetSurfaceHeight_OutsideTheMap_ShouldReject()
        {
            // Arrange
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[4, 4] });
            var sampler = new HeightmapSurfaceSampler(map, 2f, 5f, ConstantCurve(1f));

            // Act && Assert
            Assert.IsFalse(sampler.TryGetSurfaceHeight(new Vector2(3.5f, 0f), out _), "A point beyond the map must be rejected");
            Assert.IsFalse(sampler.TryGetSurfaceHeight(new Vector2(0f, -3.5f), out _), "A point beyond the map on the second axis must be rejected");
            Assert.IsFalse(sampler.TryGetSurfaceNormal(new Vector2(100f, 100f), out _), "A far away point must be rejected");
        }

        /// <summary>
        /// A flat map must produce an up normal
        /// </summary>
        [TestMethod()]
        public void TryGetSurfaceNormal_WithFlatMap_ShouldPointUp()
        {
            // Arrange
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[4, 4] });
            var sampler = new HeightmapSurfaceSampler(map, 2f, 5f, ConstantCurve(1f));

            // Act
            var sampled = sampler.TryGetSurfaceNormal(Vector2.Zero, out Vector3 normal);

            // Assert
            Assert.IsTrue(sampled, "The flat map center must be sampleable");
            Assert.AreEqual(0f, normal.X, Tolerance, "The flat normal must not tilt on X");
            Assert.AreEqual(1f, normal.Y, Tolerance, "The flat normal must point up");
            Assert.AreEqual(0f, normal.Z, Tolerance, "The flat normal must not tilt on Z");
        }

        /// <summary>
        /// A sloped map must tilt the normal against the slope direction
        /// </summary>
        [TestMethod()]
        public void TryGetSurfaceNormal_WithSlopedMap_ShouldTiltAgainstTheSlope()
        {
            // Arrange
            //Rows drive the X axis (depth), so the height grows one third per cell along X
            var heights = new float[4, 4];
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    heights[y, x] = y / 3f;
                }
            }
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = heights });
            var sampler = new HeightmapSurfaceSampler(map, 2f, 2f, IdentityCurve());

            // Act
            var sampled = sampler.TryGetSurfaceNormal(new Vector2(-1f, 0f), out Vector3 normal);

            // Assert
            Assert.IsTrue(sampled, "The inner slope point must be sampleable");
            Assert.IsLessThan(0f, normal.X, "The normal must tilt against the rising X slope");
            Assert.IsGreaterThan(0f, normal.Y, "The normal must keep an up component");
            Assert.AreEqual(0f, normal.Z, Tolerance, "The X-only slope must not tilt on Z");
            Assert.AreEqual(1f, normal.Length(), Tolerance, "The normal must be normalized");
        }

        /// <summary>
        /// The position and component overloads must agree with the ground coordinates overload
        /// </summary>
        [TestMethod()]
        public void TryGetSurfaceHeight_WithOverloads_ShouldAgreeOnTheSamePoint()
        {
            // Arrange
            //Rows drive the X axis (depth), so the height grows one third per cell along X
            var heights = new float[4, 4];
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    heights[y, x] = y / 3f;
                }
            }
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = heights });
            var sampler = new HeightmapSurfaceSampler(map, 2f, 2f, IdentityCurve());

            // Act
            var sampledXz = sampler.TryGetSurfaceHeight(new Vector2(-2f, 0f), out float xzHeight);
            var sampledPosition = sampler.TryGetSurfaceHeight(new Vector3(-2f, 0f, 0f), out float positionHeight);
            var sampledComponents = sampler.TryGetSurfaceHeight(-2f, 0f, out float componentHeight);

            // Assert
            Assert.IsTrue(sampledXz && sampledPosition && sampledComponents, "All the overloads must sample the inner point");
            Assert.AreEqual(xzHeight, positionHeight, Tolerance, "The position overload must match the ground coordinates overload");
            Assert.AreEqual(xzHeight, componentHeight, Tolerance, "The component overload must match the ground coordinates overload");
            Assert.AreEqual(1f / 3f, xzHeight, Tolerance, "The quarter point must return the half interpolated height");
        }

        /// <summary>
        /// The position overload must ignore the Y component of the position
        /// </summary>
        [TestMethod()]
        public void TryGetSurfaceHeight_WithPosition_ShouldIgnoreTheYComponent()
        {
            // Arrange
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[4, 4] });
            var sampler = new HeightmapSurfaceSampler(map, 2f, 5f, ConstantCurve(1f));

            // Act
            var sampled = sampler.TryGetSurfaceHeight(new Vector3(0f, 99f, 0f), out float y);

            // Assert
            Assert.IsTrue(sampled, "The position overload must sample the flat map center");
            Assert.AreEqual(5f, y, Tolerance, "The Y component must not affect the sampled height");
        }

        /// <summary>
        /// The position and component normal overloads must agree with the ground coordinates overload
        /// </summary>
        [TestMethod()]
        public void TryGetSurfaceNormal_WithOverloads_ShouldAgreeOnTheSamePoint()
        {
            // Arrange
            //Rows drive the X axis (depth), so the height grows one third per cell along X
            var heights = new float[4, 4];
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    heights[y, x] = y / 3f;
                }
            }
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = heights });
            var sampler = new HeightmapSurfaceSampler(map, 2f, 2f, IdentityCurve());

            // Act
            var sampledXz = sampler.TryGetSurfaceNormal(new Vector2(-1f, 0f), out Vector3 xzNormal);
            var sampledPosition = sampler.TryGetSurfaceNormal(new Vector3(-1f, 50f, 0f), out Vector3 positionNormal);
            var sampledComponents = sampler.TryGetSurfaceNormal(-1f, 0f, out Vector3 componentNormal);

            // Assert
            Assert.IsTrue(sampledXz && sampledPosition && sampledComponents, "All the overloads must sample the inner point");
            Assert.AreEqual(xzNormal.X, positionNormal.X, Tolerance, "The position overload must match the ground coordinates overload");
            Assert.AreEqual(xzNormal.Y, positionNormal.Y, Tolerance, "The position overload must match the ground coordinates overload");
            Assert.AreEqual(xzNormal.Z, positionNormal.Z, Tolerance, "The position overload must match the ground coordinates overload");
            Assert.AreEqual(xzNormal.X, componentNormal.X, Tolerance, "The component overload must match the ground coordinates overload");
            Assert.AreEqual(xzNormal.Y, componentNormal.Y, Tolerance, "The component overload must match the ground coordinates overload");
            Assert.AreEqual(xzNormal.Z, componentNormal.Z, Tolerance, "The component overload must match the ground coordinates overload");
        }

        /// <summary>
        /// The position overload must reject points outside the map
        /// </summary>
        [TestMethod()]
        public void TryGetSurfaceHeight_WithPositionOutsideTheMap_ShouldReject()
        {
            // Arrange
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[4, 4] });
            var sampler = new HeightmapSurfaceSampler(map, 2f, 5f, ConstantCurve(1f));

            // Act && Assert
            Assert.IsFalse(sampler.TryGetSurfaceHeight(new Vector3(100f, 50f, 100f), out _), "A far away position must be rejected");
            Assert.IsFalse(sampler.TryGetSurfaceNormal(new Vector3(100f, 50f, 100f), out _), "A far away position must be rejected for the normal");
        }
    }
}