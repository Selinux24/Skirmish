using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the heightmap description
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class HeightmapDescriptionTests
    {
        const float Tolerance = 1e-3f;

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        /// <summary>
        /// Creates a small deterministic noise map
        /// </summary>
        static NoiseMap CreateMap(uint width = 4, uint height = 4)
        {
            return NoiseMap.CreateNoiseMap(new NoiseMapDescriptor
            {
                MapWidth = width,
                MapHeight = height,
                Scale = 1f,
                Octaves = 1,
                Seed = 7,
            });
        }

        /// <summary>
        /// Creates a description backed by an in-memory height map
        /// </summary>
        static HeightmapDescription CreateDescription(float size = 4f)
        {
            var heights = new float[(int)size, (int)size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    heights[y, x] = 0.5f;
                }
            }

            return new() { Heightmap = heights };
        }

        /// <summary>
        /// A default description must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var description = new HeightmapDescription();

            // Assert
            Assert.AreEqual("Resources", description.ContentPath, "The content path must default to Resources");
            Assert.IsNull(description.Heightmap, "The height map data must default to null");
            Assert.IsNull(description.HeightmapFileName, "The height map file name must default to null");
            Assert.IsNull(description.Colormap, "The color map must default to null");
            Assert.IsNull(description.ColormapFileName, "The color map file name must default to null");
            Assert.AreEqual(1f, description.CellSize, Tolerance, "The cell size must default to one");
            Assert.AreEqual(1f, description.MaximumHeight, Tolerance, "The maximum height must default to one");
            Assert.IsNotNull(description.HeightCurve, "The height curve must be created");
            Assert.HasCount(2, description.HeightCurve.Keys, "The height curve must start with two keys");
            Assert.AreEqual(0f, description.HeightCurve.Keys[0].Position, Tolerance, "The first key must be at zero");
            Assert.AreEqual(0f, description.HeightCurve.Keys[0].Value, Tolerance, "The first key value must be zero");
            Assert.AreEqual(1f, description.HeightCurve.Keys[1].Position, Tolerance, "The second key must be at one");
            Assert.AreEqual(1f, description.HeightCurve.Keys[1].Value, Tolerance, "The second key value must be one");
            Assert.IsNotNull(description.Textures, "The textures description must be created");
            Assert.IsFalse(description.UseFalloff, "The falloff must be disabled by default");
            Assert.AreEqual(new Vector2(2f, 2.7f), description.FalloffCurve, "The falloff curve must default to (2, 2.7)");
            Assert.IsTrue(description.Transform.IsIdentity, "The transform must default to identity");
        }

        /// <summary>
        /// Building from a map must copy every input value
        /// </summary>
        [TestMethod()]
        public void FromMap_ShouldCopyAllInputs()
        {
            // Arrange
            var map = CreateMap();
            var curve = new Curve();
            var textures = new HeightmapTexturesDescription { ContentPath = "Terrain" };

            // Act
            var description = HeightmapDescription.FromMap(map, 2.5f, 10f, curve, textures);

            // Assert
            Assert.AreSame(map.Map, description.Heightmap, "The height map data must be the noise map data");
            Assert.AreEqual(2.5f, description.CellSize, Tolerance, "The cell size must carry through");
            Assert.AreEqual(10f, description.MaximumHeight, Tolerance, "The maximum height must carry through");
            Assert.AreSame(curve, description.HeightCurve, "The height curve must carry through");
            Assert.AreSame(textures, description.Textures, "The textures must carry through");
        }

        /// <summary>
        /// Reading content must build geometry and register the default material
        /// </summary>
        [TestMethod()]
        public async Task ReadContentData_WithoutTextures_ShouldBuildGeometry()
        {
            // Arrange
            var description = CreateDescription();

            // Act
            var content = await description.ReadContentData(TestContext.CancellationToken);

            // Assert
            Assert.IsNotNull(content, "The content must be created");
            Assert.IsTrue(content.ContainsMaterialContent("material"), "The material content must be registered");
            Assert.IsTrue(content.ContainsGeometryContent("geometry"), "The geometry content must be registered");

            var geometry = content.GetGeometryContent("geometry");
            var mesh = geometry["material"];

            Assert.HasCount(16, mesh.Vertices, "A 4x4 map must produce 16 vertices");
            Assert.HasCount(54, mesh.Indices, "A 4x4 map must produce 54 indices");
            Assert.IsNull(content.GetTextureContent("diffuse"), "No diffuse texture must be added");
            Assert.IsNull(content.GetTextureContent("normal"), "No normal map must be added");
        }

        /// <summary>
        /// Low resolution textures must register a diffuse texture content
        /// </summary>
        [TestMethod()]
        public async Task ReadContentData_WithLowResolutionTextures_ShouldAddDiffuse()
        {
            // Arrange
            var description = CreateDescription();
            description.Textures = new HeightmapTexturesDescription { TexturesLR = ["Font.png"] };

            // Act
            var content = await description.ReadContentData(TestContext.CancellationToken);

            // Assert
            Assert.IsTrue(content.ContainsTextureContent("diffuse"), "The diffuse texture content must be registered");
            var material = (MaterialBlinnPhongContent)content.GetMaterialContent("material");
            Assert.AreEqual("diffuse", material.DiffuseTexture, "The material must reference the diffuse texture");
        }

        /// <summary>
        /// Normal maps must register a normal texture content
        /// </summary>
        [TestMethod()]
        public async Task ReadContentData_WithNormalMaps_ShouldAddNormal()
        {
            // Arrange
            var description = CreateDescription();
            description.Textures = new HeightmapTexturesDescription { NormalMaps = ["Font.png"] };

            // Act
            var content = await description.ReadContentData(TestContext.CancellationToken);

            // Assert
            Assert.IsTrue(content.ContainsTextureContent("normal"), "The normal texture content must be registered");
            var material = (MaterialBlinnPhongContent)content.GetMaterialContent("material");
            Assert.AreEqual("normal", material.NormalMapTexture, "The material must reference the normal map");
        }

        /// <summary>
        /// A non-identity transform must be applied to the generated vertices
        /// </summary>
        [TestMethod()]
        public async Task ReadContentData_WithTransform_ShouldTransformVertices()
        {
            // Arrange
            var untransformed = await CreateDescription().ReadContentData(TestContext.CancellationToken);
            var transformed = CreateDescription();
            transformed.Transform = Matrix4x4.Translation(new Vector3(0f, 5f, 0f));

            // Act
            var content = await transformed.ReadContentData(TestContext.CancellationToken);

            // Assert
            var mesh = content.GetGeometryContent("geometry")["material"];
            Assert.HasCount(16, mesh.Vertices, "The vertex count must be preserved");
            Assert.AreEqual(
                untransformed.GetGeometryContent("geometry")["material"].Vertices[0].Position.Value.Y + 5f,
                mesh.Vertices[0].Position.Value.Y,
                Tolerance,
                "The translation must be applied to the vertices");
        }

        /// <summary>
        /// The falloff map must clamp the generated heights
        /// </summary>
        [TestMethod()]
        public async Task ReadContentData_WithFalloff_ShouldClampHeights()
        {
            // Arrange
            var description = CreateDescription();
            description.UseFalloff = true;
            description.MaximumHeight = 20f;

            // Act
            var content = await description.ReadContentData(TestContext.CancellationToken);

            // Assert
            var mesh = content.GetGeometryContent("geometry")["material"];
            foreach (var vertex in mesh.Vertices)
            {
                Assert.IsGreaterThanOrEqualTo(0f, vertex.Position.Value.Y, "The falloff must clamp the height to a minimum of zero");
                Assert.IsLessThanOrEqualTo(description.MaximumHeight, vertex.Position.Value.Y, "The falloff must not exceed the maximum height");
            }
        }
    }
}