using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Content;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the terrain description
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class TerrainDescriptionTests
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
        static NoiseMap CreateMap()
        {
            return NoiseMap.CreateNoiseMap(new NoiseMapDescriptor
            {
                MapWidth = 4,
                MapHeight = 4,
                Octaves = 1,
                Seed = 7,
            });
        }

        /// <summary>
        /// The base ground description must expose its documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var description = new TerrainDescription();

            // Assert
            Assert.IsNull(description.Heightmap, "The heightmap must default to null");
            Assert.IsNull(description.Content, "The content must default to null");
            Assert.IsNull(description.ContentList, "The content list must default to null");
            Assert.IsNotNull(description.Quadtree, "The quadtree must be created by default");
            Assert.AreEqual(4, description.Quadtree.Value.MaxDepth, "The quadtree must default to depth four");
            Assert.IsTrue(description.UseAnisotropic, "Anisotropic filtering must be enabled by default");
            Assert.AreEqual(BlendModes.Opaque, description.BlendMode, "The blend mode must default to opaque");
        }

        /// <summary>
        /// Building from a noise map must copy the map and the quadtree depth
        /// </summary>
        [TestMethod()]
        public void FromHeightmap_ShouldBuildHeightmapDescription()
        {
            // Arrange
            var map = CreateMap();
            var curve = new Curve();
            var textures = new HeightmapTexturesDescription();

            // Act
            var description = TerrainDescription.FromHeightmap(map, 2f, 8f, curve, textures, 5);

            // Assert
            Assert.IsNotNull(description.Heightmap, "The heightmap description must be created");
            Assert.AreSame(map.Map, description.Heightmap.Heightmap, "The height map data must carry through");
            Assert.AreEqual(2f, description.Heightmap.CellSize, Tolerance, "The cell size must carry through");
            Assert.AreEqual(8f, description.Heightmap.MaximumHeight, Tolerance, "The maximum height must carry through");
            Assert.AreSame(curve, description.Heightmap.HeightCurve, "The height curve must carry through");
            Assert.AreSame(textures, description.Heightmap.Textures, "The textures must carry through");
            Assert.AreEqual(5, description.Quadtree.Value.MaxDepth, "The quadtree depth must carry through");
            Assert.IsNull(description.Content, "The content must remain null");
        }

        /// <summary>
        /// The quadtree depth must default to three when building from a noise map
        /// </summary>
        [TestMethod()]
        public void FromHeightmap_DefaultQuadtreeDepth_ShouldBeThree()
        {
            // Act
            var description = TerrainDescription.FromHeightmap(CreateMap(), 1f, 1f, new Curve(), new HeightmapTexturesDescription());

            // Assert
            Assert.AreEqual(3, description.Quadtree.Value.MaxDepth, "The quadtree depth must default to three");
        }

        /// <summary>
        /// Building from an heightmap description must reuse the given instance
        /// </summary>
        [TestMethod()]
        public void FromHeightmapDescription_ShouldReuseDescription()
        {
            // Arrange
            var heightmap = new HeightmapDescription { CellSize = 3f };

            // Act
            var description = TerrainDescription.FromHeightmapDescription(heightmap, 2);

            // Assert
            Assert.AreSame(heightmap, description.Heightmap, "The heightmap description must be reused");
            Assert.AreEqual(2, description.Quadtree.Value.MaxDepth, "The quadtree depth must carry through");
        }

        /// <summary>
        /// The quadtree depth must default to three when building from a heightmap description
        /// </summary>
        [TestMethod()]
        public void FromHeightmapDescription_DefaultQuadtreeDepth_ShouldBeThree()
        {
            // Act
            var description = TerrainDescription.FromHeightmapDescription(new HeightmapDescription());

            // Assert
            Assert.AreEqual(3, description.Quadtree.Value.MaxDepth, "The quadtree depth must default to three");
        }

        /// <summary>
        /// Building from a file must store the content location
        /// </summary>
        [TestMethod()]
        public void FromFile_ShouldStoreContentLocation()
        {
            // Act
            var description = TerrainDescription.FromFile("Terrain", "terrain.json", 4);

            // Assert
            Assert.IsNotNull(description.Content, "The content description must be created");
            Assert.AreEqual("Terrain", description.Content.ContentFolder, "The content folder must carry through");
            Assert.AreEqual("terrain.json", description.Content.ContentFilename, "The content file name must carry through");
            Assert.IsNull(description.Heightmap, "The heightmap must remain null");
            Assert.AreEqual(4, description.Quadtree.Value.MaxDepth, "The quadtree depth must carry through");
        }

        /// <summary>
        /// Reading content must delegate to the heightmap description when present
        /// </summary>
        [TestMethod()]
        public async Task ReadContentData_WithHeightmap_ShouldDelegateToHeightmap()
        {
            // Arrange
            var description = TerrainDescription.FromHeightmapDescription(new HeightmapDescription
            {
                Heightmap = new float[4, 4],
            });

            // Act
            var content = await description.ReadContentData(TestContext.CancellationToken);

            // Assert
            Assert.HasCount(1, content, "The heightmap must produce a single content data");
            Assert.IsTrue(content[0].ContainsGeometryContent("geometry"), "The geometry must be built from the heightmap");
        }

        /// <summary>
        /// Reading content must delegate to the base implementation when no heightmap is set
        /// </summary>
        [TestMethod()]
        public async Task ReadContentData_WithoutHeightmap_ShouldDelegateToBase()
        {
            // Arrange
            var contentData = new ContentData();
            var description = new TerrainDescription
            {
                Content = ContentDescription.FromContentData(contentData),
            };

            // Act
            var content = await description.ReadContentData(TestContext.CancellationToken);

            // Assert
            Assert.HasCount(1, content, "The base content must be read");
            Assert.AreSame(contentData, content[0], "The stored content data must be returned");
        }

        /// <summary>
        /// Reading content without any geometry must fail
        /// </summary>
        [TestMethod()]
        public async Task ReadContentData_WithoutGeometry_ShouldThrow()
        {
            // Arrange
            var description = new TerrainDescription();

            // Act && Assert
            await Assert.ThrowsExactlyAsync<EngineException>(
                () => description.ReadContentData(TestContext.CancellationToken),
                "Reading content without geometry must throw");
        }
    }
}