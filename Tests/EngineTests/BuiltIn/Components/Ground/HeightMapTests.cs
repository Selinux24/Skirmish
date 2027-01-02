using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the height map
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class HeightMapTests
    {
        const float Tolerance = 1e-3f;

        string contentDirectory;

        public TestContext TestContext { get; set; }

        [TestInitialize()]
        public void Initialize()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            WindowsExtensions.Startup();

            contentDirectory = Path.Combine(Path.GetTempPath(), "HeightMapTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(contentDirectory);
        }

        [TestCleanup()]
        public void Cleanup()
        {
            if (Directory.Exists(contentDirectory))
            {
                Directory.Delete(contentDirectory, true);
            }
        }

        /// <summary>
        /// Writes a 24 bits per pixel bitmap with the given blue channel values
        /// </summary>
        void WriteBitmap(string fileName, int width, int height, Func<int, int, byte> blue)
        {
            const int headerSize = 54;
            int rowSize = (width * 3 + 3) / 4 * 4;
            var bytes = new byte[headerSize + rowSize * height];

            bytes[0] = (byte)'B';
            bytes[1] = (byte)'M';
            WriteInt32(bytes, 2, bytes.Length);
            WriteInt32(bytes, 10, headerSize);
            WriteInt32(bytes, 14, 40);
            WriteInt32(bytes, 18, width);
            WriteInt32(bytes, 22, height);
            bytes[26] = 1;
            WriteInt16(bytes, 28, 24);
            WriteInt32(bytes, 34, rowSize * height);

            for (int y = 0; y < height; y++)
            {
                //Bitmap rows are stored bottom up
                int row = headerSize + (height - 1 - y) * rowSize;

                for (int x = 0; x < width; x++)
                {
                    bytes[row + x * 3] = blue(x, y);
                    bytes[row + x * 3 + 1] = blue(x, y);
                    bytes[row + x * 3 + 2] = blue(x, y);
                }
            }

            File.WriteAllBytes(Path.Combine(contentDirectory, fileName), bytes);
        }

        static void WriteInt32(byte[] buffer, int index, int value)
        {
            buffer[index] = (byte)value;
            buffer[index + 1] = (byte)(value >> 8);
            buffer[index + 2] = (byte)(value >> 16);
            buffer[index + 3] = (byte)(value >> 24);
        }

        static void WriteInt16(byte[] buffer, int index, int value)
        {
            buffer[index] = (byte)value;
            buffer[index + 1] = (byte)(value >> 8);
        }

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
        /// A description without height map data must throw
        /// </summary>
        [TestMethod()]
        public void FromDescription_WithoutHeightmap_ShouldThrow()
        {
            // Arrange
            var description = new HeightmapDescription();

            // Act && Assert
            Assert.Throws<EngineException>(() => HeightMap.FromDescription(description), "A description without height map data must throw");
        }

        /// <summary>
        /// Building from map data must expose the map metrics
        /// </summary>
        [TestMethod()]
        public void FromDescription_WithMapData_ShouldExposeMetrics()
        {
            // Arrange
            var heights = new float[4, 4];
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    heights[y, x] = y * 4 + x;
                }
            }

            // Act
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = heights });

            // Assert
            Assert.AreEqual(4L, map.Width, "The width must match the height map columns");
            Assert.AreEqual(4L, map.Depth, "The depth must match the height map rows");
            Assert.AreEqual(16L, map.DataLength, "The data length must be the total height count");
            Assert.AreEqual(0f, map.Min, Tolerance, "The minimum height must be the lowest value");
            Assert.AreEqual(15f, map.Max, Tolerance, "The maximum height must be the highest value");
        }

        /// <summary>
        /// Building the geometry must generate a centered grid of vertices and quads
        /// </summary>
        [TestMethod()]
        public async Task BuildGeometry_ShouldGenerateGrid()
        {
            // Arrange
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[4, 4] });

            // Act
            var (vertices, indices) = await map.BuildGeometry(2f, 5f, ConstantCurve(1f), 1f, Vector2.Zero, TestContext.CancellationToken);

            // Assert
            Assert.HasCount(16, vertices, "A 4x4 map must generate 16 vertices");
            Assert.HasCount(54, indices, "A 4x4 map must generate 54 indices");

            Assert.AreEqual(0u, indices[0], "The first quad must start with the top left vertex");
            Assert.AreEqual(1u, indices[1], "The first quad must continue with the top right vertex");
            Assert.AreEqual(4u, indices[2], "The first quad must close with the bottom left vertex");
            Assert.AreEqual(1u, indices[3], "The first quad second triangle must repeat the top right vertex");
            Assert.AreEqual(5u, indices[4], "The first quad second triangle must use the bottom right vertex");
            Assert.AreEqual(4u, indices[5], "The first quad second triangle must repeat the bottom left vertex");

            Assert.AreEqual(10u, indices[48], "The last quad must start with the vertex 10");
            Assert.AreEqual(11u, indices[49], "The last quad must continue with the vertex 11");
            Assert.AreEqual(14u, indices[50], "The last quad must close with the vertex 14");
            Assert.AreEqual(11u, indices[51], "The last quad second triangle must repeat the vertex 11");
            Assert.AreEqual(15u, indices[52], "The last quad second triangle must use the vertex 15");
            Assert.AreEqual(14u, indices[53], "The last quad second triangle must repeat the vertex 14");

            var first = vertices[0].Position.Value;
            Assert.AreEqual(-3f, first.X, Tolerance, "The first vertex must be placed at the minimum X");
            Assert.AreEqual(5f, first.Y, Tolerance, "The height must be scaled by the cell height");
            Assert.AreEqual(-3f, first.Z, Tolerance, "The first vertex must be placed at the minimum Z");

            var last = vertices[15].Position.Value;
            Assert.AreEqual(3f, last.X, Tolerance, "The last vertex must be placed at the maximum X");
            Assert.AreEqual(3f, last.Z, Tolerance, "The last vertex must be placed at the maximum Z");

            Assert.AreEqual(0f, vertices[0].Texture.Value.X, Tolerance, "The texture must start at zero");
            Assert.AreEqual(0f, vertices[0].Texture.Value.Y, Tolerance, "The texture must start at zero on the second axis");
            Assert.AreEqual(1f, vertices[15].Texture.Value.X, Tolerance, "The texture must end at one");
            Assert.AreEqual(1f, vertices[15].Texture.Value.Y, Tolerance, "The texture must end at one on the second axis");

            Assert.AreEqual(Color4.White.Red, vertices[0].Color.Value.Red, Tolerance, "A height of one must blend to white");
            Assert.AreEqual(Color4.Black.Alpha, vertices[0].Color.Value.Alpha, Tolerance, "The blended color must stay opaque");

            Assert.AreEqual(Vector3.UnitY.X, vertices[0].Normal.Value.X, Tolerance, "The border normal must point up");
            Assert.AreEqual(Vector3.UnitX.X, vertices[0].Tangent.Value.X, Tolerance, "The border tangent must point to the right");
            Assert.AreEqual(Vector3.UnitZ.Z, vertices[0].BiNormal.Value.Z, Tolerance, "The border bi-normal must point forward");

            Assert.IsNotNull(vertices[5].Normal, "The inner vertices must have a computed normal");
            Assert.AreEqual(1f, vertices[5].Normal.Value.Length(), Tolerance, "The computed normal must be normalized");
        }

        /// <summary>
        /// A color map must drive the vertex colors
        /// </summary>
        [TestMethod()]
        public async Task BuildGeometry_WithColorMap_ShouldUseMapColors()
        {
            // Arrange
            var colors = new Color4[4, 4];
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    colors[y, x] = new Color4(y / 10f, x / 10f, 0.5f, 1f);
                }
            }

            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[4, 4], Colormap = colors });

            // Act
            var (vertices, _) = await map.BuildGeometry(1f, 1f, ConstantCurve(0f), 1f, Vector2.Zero, TestContext.CancellationToken);

            // Assert
            var color = vertices[5].Color.Value;
            Assert.AreEqual(0.1f, color.Red, Tolerance, "The vertex must take the color map row value");
            Assert.AreEqual(0.1f, color.Green, Tolerance, "The vertex must take the color map column value");
            Assert.AreEqual(0.5f, color.Blue, Tolerance, "The vertex must take the color map blue value");
            Assert.AreEqual(1f, color.Alpha, Tolerance, "The vertex must take the color map alpha value");
        }

        /// <summary>
        /// The texture scale and displacement must be applied to the vertex texture coordinates
        /// </summary>
        [TestMethod()]
        public async Task BuildGeometry_WithTextureScale_ShouldScaleTexture()
        {
            // Arrange
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[4, 4] });

            // Act
            var (vertices, _) = await map.BuildGeometry(2f, 1f, ConstantCurve(0f), 2f, new Vector2(1f, 1f), TestContext.CancellationToken);

            // Assert
            Assert.AreEqual(0.5f, vertices[0].Texture.Value.X, Tolerance, "The displacement must be scaled by the texture scale");
            Assert.AreEqual(0.5f, vertices[0].Texture.Value.Y, Tolerance, "The displacement must be scaled on the second axis");
            Assert.AreEqual(1f, vertices[15].Texture.Value.X, Tolerance, "The maximum texture coordinate must stay at one");
            Assert.AreEqual(1f, vertices[15].Texture.Value.Y, Tolerance, "The maximum texture coordinate must stay at one on the second axis");
        }

        /// <summary>
        /// The falloff map must subtract from the height and clamp it to the unit range
        /// </summary>
        [TestMethod()]
        public async Task BuildGeometry_WithFalloff_ShouldClampHeights()
        {
            // Arrange
            var heights = new float[4, 4];
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    heights[y, x] = 1f;
                }
            }

            var description = new HeightmapDescription { Heightmap = heights, UseFalloff = true, FalloffCurve = new Vector2(1f, 1f) };

            using var map = HeightMap.FromDescription(description);

            // Act
            var (vertices, _) = await map.BuildGeometry(1f, 4f, ConstantCurve(1f), 1f, Vector2.Zero, TestContext.CancellationToken);

            // Assert
            Assert.AreEqual(0f, vertices[0].Position.Value.Y, Tolerance, "The corner falloff must cancel the height");
            Assert.AreEqual(4f, vertices[10].Position.Value.Y, Tolerance, "The center falloff must keep the full height");

            foreach (var vertex in vertices)
            {
                Assert.IsGreaterThanOrEqualTo(0f, vertex.Position.Value.Y, "The falloff must clamp the height to a minimum of zero");
                Assert.IsLessThanOrEqualTo(4f, vertex.Position.Value.Y, "The falloff must clamp the height to the cell height");
            }
        }

        /// <summary>
        /// The falloff map must evaluate the curve function on every cell
        /// </summary>
        [TestMethod()]
        public void GenerateFalloff_ShouldEvaluateTheCurve()
        {
            // Act
            var falloff = HeightMap.GenerateFalloff(4, 4, 1f, 1f);

            // Assert
            Assert.AreEqual(4, falloff.GetLength(0), "The falloff must use the requested width");
            Assert.AreEqual(4, falloff.GetLength(1), "The falloff must use the requested height");
            Assert.AreEqual(1f, falloff[0, 0], Tolerance, "The corner falloff must be one");
            Assert.AreEqual(0f, falloff[2, 2], Tolerance, "The central falloff must be zero");
            Assert.AreEqual(0.5f, falloff[1, 1], Tolerance, "The intermediate falloff must be the distance value");
            Assert.AreEqual(0.5f, falloff[3, 3], Tolerance, "The distance must be symmetric");
        }

        /// <summary>
        /// The falloff values must stay within the unit range for any curve parameters
        /// </summary>
        [TestMethod()]
        public void GenerateFalloff_ShouldStayWithinBounds()
        {
            // Act
            var falloff = HeightMap.GenerateFalloff(4, 4, 2f, 2f);

            // Assert
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    Assert.IsGreaterThanOrEqualTo(0f, falloff[x, y], "The falloff must not be negative");
                    Assert.IsLessThanOrEqualTo(1f, falloff[x, y], "The falloff must not exceed one");
                }
            }

            Assert.AreEqual(1f, falloff[0, 0], Tolerance, "The corner falloff must be one");
            Assert.AreEqual(0f, falloff[2, 2], Tolerance, "The central falloff must be zero");
            Assert.AreEqual(0.2f, falloff[1, 1], Tolerance, "The falloff must weight the distance against the curve B term");
            Assert.IsGreaterThan(falloff[1, 1], falloff[0, 0], "The falloff must be smaller away from the corner");
            Assert.IsGreaterThan(falloff[2, 2], falloff[1, 1], "The falloff must grow towards the center");
        }

        /// <summary>
        /// The triangle count must shrink with each partition level
        /// </summary>
        [TestMethod()]
        public void CalcTrianglesPerNode_ShouldScaleWithPartitionLevel()
        {
            // Arrange
            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[4, 4] });

            // Act && Assert
            Assert.AreEqual(18, map.CalcTrianglesPerNode(0), "A full 4x4 map must generate 18 triangles per node");
            Assert.AreEqual(2, map.CalcTrianglesPerNode(1), "Halving the side must halve the triangles per side");
            Assert.AreEqual(0, map.CalcTrianglesPerNode(2), "A side shorter than one cell must not generate triangles");
        }

        /// <summary>
        /// Disposing the map must release the underlying data
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldReleaseMapData()
        {
            // Arrange
            var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[4, 4] });

            // Act
            map.Dispose();

            // Assert
            Assert.AreEqual(0L, map.Width, "The width must be zero after disposing");
            Assert.AreEqual(0L, map.Depth, "The depth must be zero after disposing");
            Assert.AreEqual(0L, map.DataLength, "The data length must be zero after disposing");

            // Disposing twice must be safe
            map.Dispose();
            Assert.AreEqual(0L, map.DataLength, "Disposing twice must keep the released state");
        }

        /// <summary>
        /// Building from file names must read the bitmaps from the content source
        /// </summary>
        [TestMethod()]
        public void FromDescription_WithFileNames_ShouldReadBitmaps()
        {
            // Arrange
            WriteBitmap("height.bmp", 4, 4, (x, y) => (byte)((x + y) * 16));
            WriteBitmap("colors.bmp", 4, 4, (x, y) => (byte)(x * 16));

            var description = new HeightmapDescription
            {
                ContentPath = contentDirectory,
                HeightmapFileName = "height.bmp",
                ColormapFileName = "colors.bmp",
            };

            // Act
            using var map = HeightMap.FromDescription(description);

            // Assert
            Assert.AreEqual(5L, map.Width, "The map must add one column to the bitmap width");
            Assert.AreEqual(5L, map.Depth, "The map must add one row to the bitmap height");
            Assert.AreEqual(25L, map.DataLength, "The data length must match the extended bitmap size");
            Assert.AreEqual(0f, map.Min, Tolerance, "The lowest pixel must produce the minimum height");
            Assert.IsGreaterThan(0f, map.Max, "The brightest pixel must produce a positive height");
        }

        /// <summary>
        /// A color map with a different size than the height map must throw
        /// </summary>
        [TestMethod()]
        public void FromDescription_WithDifferentSizedMaps_ShouldThrow()
        {
            // Arrange
            WriteBitmap("height.bmp", 4, 4, (x, y) => (byte)(x * 16));
            WriteBitmap("colors.bmp", 2, 3, (x, y) => (byte)(x * 16));

            var description = new HeightmapDescription
            {
                ContentPath = contentDirectory,
                HeightmapFileName = "height.bmp",
                ColormapFileName = "colors.bmp",
            };

            // Act && Assert
            Assert.Throws<EngineException>(() => HeightMap.FromDescription(description), "Height map and color map with different sizes must throw");
        }
    }
}