using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Content;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the scenery description
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SceneryDescriptionTests
    {
        const float Tolerance = 1e-3f;

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        /// <summary>
        /// A default description must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var description = new SceneryDescription();

            // Assert
            Assert.IsNull(description.Heightmap, "The heightmap must default to null");
            Assert.IsNull(description.Content, "The content must default to null");
            Assert.IsNotNull(description.Quadtree, "The quadtree must be created by default");
            Assert.AreEqual(4, description.Quadtree.Value.MaxDepth, "The quadtree must default to depth four");
        }

        /// <summary>
        /// Building from a noise map must copy the map and the quadtree depth
        /// </summary>
        [TestMethod()]
        public void FromHeightmap_ShouldBuildHeightmapDescription()
        {
            // Arrange
            var map = NoiseMap.CreateNoiseMap(new NoiseMapDescriptor
            {
                MapWidth = 4,
                MapHeight = 4,
                Octaves = 1,
                Seed = 7,
            });
            var textures = new HeightmapTexturesDescription();

            // Act
            var description = SceneryDescription.FromHeightmap(map, 3f, 12f, new(), textures, 6);

            // Assert
            Assert.IsNotNull(description.Heightmap, "The heightmap description must be created");
            Assert.AreSame(map.Map, description.Heightmap.Heightmap, "The height map data must carry through");
            Assert.AreEqual(3f, description.Heightmap.CellSize, Tolerance, "The cell size must carry through");
            Assert.AreEqual(12f, description.Heightmap.MaximumHeight, Tolerance, "The maximum height must carry through");
            Assert.AreSame(textures, description.Heightmap.Textures, "The textures must carry through");
            Assert.AreEqual(6, description.Quadtree.Value.MaxDepth, "The quadtree depth must carry through");
        }

        /// <summary>
        /// The quadtree depth must default to three when building from a noise map
        /// </summary>
        [TestMethod()]
        public void FromHeightmap_DefaultQuadtreeDepth_ShouldBeThree()
        {
            // Act
            var map = NoiseMap.CreateNoiseMap(new NoiseMapDescriptor { MapWidth = 2, MapHeight = 2, Octaves = 1 });
            var description = SceneryDescription.FromHeightmap(map, 1f, 1f, new(), new HeightmapTexturesDescription());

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
            var heightmap = new HeightmapDescription { CellSize = 5f };

            // Act
            var description = SceneryDescription.FromHeightmapDescription(heightmap, 1);

            // Assert
            Assert.AreSame(heightmap, description.Heightmap, "The heightmap description must be reused");
            Assert.AreEqual(1, description.Quadtree.Value.MaxDepth, "The quadtree depth must carry through");
        }

        /// <summary>
        /// Building from a file must store the content location
        /// </summary>
        [TestMethod()]
        public void FromFile_ShouldStoreContentLocation()
        {
            // Act
            var description = SceneryDescription.FromFile("Scenery", "scenery.json");

            // Assert
            Assert.IsNotNull(description.Content, "The content description must be created");
            Assert.AreEqual("Scenery", description.Content.ContentFolder, "The content folder must carry through");
            Assert.AreEqual("scenery.json", description.Content.ContentFilename, "The content file name must carry through");
            Assert.IsNull(description.Heightmap, "The heightmap must remain null");
            Assert.AreEqual(3, description.Quadtree.Value.MaxDepth, "The quadtree depth must default to three");
        }

        /// <summary>
        /// Reading content must delegate to the heightmap description when present
        /// </summary>
        [TestMethod()]
        public async Task ReadContentData_WithHeightmap_ShouldDelegateToHeightmap()
        {
            // Arrange
            var description = SceneryDescription.FromHeightmapDescription(new HeightmapDescription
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
            var description = new SceneryDescription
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
            var description = new SceneryDescription();

            // Act && Assert
            await Assert.ThrowsAsync<EngineException>(
                () => description.ReadContentData(TestContext.CancellationToken),
                "Reading content without geometry must throw");
        }
    }
}