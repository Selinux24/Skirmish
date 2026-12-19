using Engine;
using Engine.BuiltIn.Components.Foliage;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Foliage
{
    /// <summary>
    /// Tests for the foliage component
    /// </summary>
    /// <remarks>
    /// The planting and drawing paths need vegetation content, so the tests cover the state,
    /// materials, queries and guards reachable with the default description, which needs no
    /// external assets.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FoliageTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Foliage unit testing game");

            scene = new Scene(game);
        }

        Engine.BuiltIn.Components.Foliage.Foliage CreateFoliage(string name = "foliage")
        {
            return new Engine.BuiltIn.Components.Foliage.Foliage(scene, name, name);
        }

        /// <summary>
        /// A new foliage component must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var foliage = CreateFoliage();

            // Assert
            Assert.IsTrue(foliage.UseCameraAsPointOfView, "The camera is the default point of view");
            Assert.AreEqual(5f, foliage.NodeSortingSeconds, "The default node sorting time is 5 seconds");
            Assert.AreEqual(0f, foliage.WindStrength, "The default wind strength is zero");
            Assert.IsEmpty(foliage.GetVisibleNodes(), "A new foliage component has no visible nodes");
        }

        /// <summary>
        /// The constructor must reject an invalid scene or id
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldRejectInvalidArguments()
        {
            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new Engine.BuiltIn.Components.Foliage.Foliage(null, "foliage", "foliage"), "The scene must be specified");
            Assert.ThrowsExactly<ArgumentNullException>(() => new Engine.BuiltIn.Components.Foliage.Foliage(scene, null, "foliage"), "An id must be specified");
        }

        /// <summary>
        /// Setting the wind must store the direction and strength
        /// </summary>
        [TestMethod()]
        public void SetWind_ShouldStoreValues()
        {
            // Arrange
            var foliage = CreateFoliage();

            // Act
            foliage.SetWind(new Vector3(1, 0, 0), 2.5f);

            // Assert
            Assert.AreEqual(new Vector3(1, 0, 0), foliage.WindDirection, "The wind direction must be stored");
            Assert.AreEqual(2.5f, foliage.WindStrength, "The wind strength must be stored");
        }

        /// <summary>
        /// Without assets the foliage component exposes no materials
        /// </summary>
        [TestMethod()]
        public void Materials_WithoutAssets_ShouldBeEmpty()
        {
            // Arrange
            var foliage = CreateFoliage();
            var replacement = new Mock<IMeshMaterial>().Object;

            // Act && Assert
            Assert.IsEmpty(foliage.GetMaterialNames(), "No material names must be reported");
            Assert.IsEmpty(foliage.GetMaterials(), "No materials must be reported");
            Assert.IsNull(foliage.GetMaterial("default"), "No default material must exist");

            Assert.IsTrue(foliage.ReplaceMaterial("default", replacement), "The replacement must be accepted");
            Assert.AreEqual(replacement, foliage.GetMaterial("default"), "The replaced material must be reported");
            Assert.IsFalse(foliage.ReplaceMaterial("default", replacement), "Replacing with the same material must be rejected");
        }

        /// <summary>
        /// Updating without assets must be ignored
        /// </summary>
        [TestMethod()]
        public void Update_WithoutAssets_ShouldBeIgnored()
        {
            // Arrange
            var foliage = CreateFoliage();

            // Act
            foliage.Update(new UpdateContext { GameTime = game.GameTime });

            // Assert
            Assert.IsEmpty(foliage.GetVisibleNodes(), "An uninitialized foliage component keeps no visible nodes");
        }

        /// <summary>
        /// Drawing without assets must be skipped
        /// </summary>
        [TestMethod()]
        public void Draw_WithoutAssets_ShouldBeSkipped()
        {
            // Arrange
            var foliage = CreateFoliage();
            var camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600);
            camera.Update(game.GameTime);
            var context = new DrawContext
            {
                Camera = camera,
                PassContext = new PassContext(),
            };

            // Act && Assert
            Assert.IsFalse(foliage.Draw(context), "An uninitialized foliage component draws nothing");
        }

        /// <summary>
        /// Culling without a quad tree must never cull
        /// </summary>
        [TestMethod()]
        public void Cull_WithoutQuadTree_ShouldNotCull()
        {
            // Arrange
            var foliage = CreateFoliage();
            var volume = new IntersectionVolumeSphere(Vector3.Zero, 10);

            // Act
            var culled = foliage.Cull(0, volume, out float distance);

            // Assert
            Assert.IsFalse(culled, "A foliage component without quad tree never culls");
            Assert.AreEqual(float.MaxValue, distance, "The distance must stay at the maximum value");
        }

        /// <summary>
        /// Reading a null description must be rejected
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_NullDescription_ShouldThrow()
        {
            // Arrange
            var foliage = CreateFoliage();

            // Act && Assert
            await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await foliage.ReadAssets(null));
        }

        /// <summary>
        /// Reading the default description must initialize the component without external assets
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_ShouldInitializeMaterialsAndQueries()
        {
            // Arrange
            var foliage = CreateFoliage();

            // Act
            await foliage.ReadAssets(new FoliageDescription());

            // Assert
            Assert.AreSequenceEqual(["default"], foliage.GetMaterialNames(), "The default material name must be reported");
            Assert.HasCount(1, foliage.GetMaterials(), "The default material must be reported");
            Assert.IsNotNull(foliage.GetMaterial("default"), "The default material must exist");
            Assert.IsEmpty(foliage.GetVisibleNodes(), "No node is visible before updating");
        }

        /// <summary>
        /// The planting queries must follow the quad tree created at initialization
        /// </summary>
        [TestMethod()]
        public async Task InitializeAssets_ShouldBuildQuadTreeQueries()
        {
            // Arrange
            var foliage = CreateFoliage();
            await foliage.ReadAssets(new FoliageDescription());

            // Act
            await foliage.InitializeAssets();
            var bounds = foliage.GetPlantingBounds();
            var nodes = foliage.GetAllNodes();
            var patches = foliage.GetPatches();

            // Assert
            Assert.AreEqual(new Vector3(-100, -100, -100), bounds.Minimum, "The empty scene bounds the planting area to the default box");
            Assert.AreEqual(new Vector3(100, 100, 100), bounds.Maximum, "The empty scene bounds the planting area to the default box");
            Assert.IsNotEmpty(nodes, "The quad tree must expose leaf nodes");
            Assert.IsEmpty(patches, "Without enabled channels no patch is created");
        }

        /// <summary>
        /// Culling must follow the planting bounds once the quad tree exists
        /// </summary>
        [TestMethod()]
        public async Task Cull_ShouldFollowPlantingBounds()
        {
            // Arrange
            var foliage = CreateFoliage();
            await foliage.ReadAssets(new FoliageDescription());
            await foliage.InitializeAssets();

            // Act
            var culledInside = foliage.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 1000), out float insideDistance);
            var culledOutside = foliage.Cull(0, new IntersectionVolumeSphere(new Vector3(10000, 0, 0), 1), out float outsideDistance);

            // Assert
            Assert.IsFalse(culledInside, "A volume containing the planting area must not cull");
            Assert.AreEqual(0f, insideDistance, "A visible foliage reports no cull distance");
            Assert.IsTrue(culledOutside, "A disjoint volume must cull");
            Assert.AreEqual(float.MaxValue, outsideDistance, "A culled foliage keeps the maximum distance");
        }

        /// <summary>
        /// Drawing an initialized foliage without visible nodes must be skipped
        /// </summary>
        [TestMethod()]
        public async Task Draw_ShouldSkipWithoutVisibleNodes()
        {
            // Arrange
            var foliage = CreateFoliage();
            await foliage.ReadAssets(new FoliageDescription());
            await foliage.InitializeAssets();
            var camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600);
            camera.Update(game.GameTime);
            var context = new DrawContext
            {
                Camera = camera,
                PassContext = new PassContext(),
            };

            // Act && Assert
            Assert.IsFalse(foliage.Draw(context), "An invisible foliage draws nothing");

            foliage.Visible = true;
            Assert.IsFalse(foliage.Draw(context), "A foliage without visible nodes draws nothing");
        }

        /// <summary>
        /// Disposing must be safe and repeatable after a full read
        /// </summary>
        [TestMethod()]
        public async Task Dispose_ShouldBeSafeAfterReadAssets()
        {
            // Arrange
            var foliage = CreateFoliage();
            await foliage.ReadAssets(new FoliageDescription());

            // Act
            foliage.Dispose();
            foliage.Dispose();

            // Assert
            Assert.IsEmpty(foliage.GetVisibleNodes(), "Disposing a read foliage component is safe and repeatable");
        }
    }
}