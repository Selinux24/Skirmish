using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the terrain asset reading path
    /// </summary>
    /// <remarks>
    /// These tests drive the terrain through a real height map, so they cover the
    /// geometry build, the picking quadtree, the grid creation, the material contract
    /// and the drawing guards once the terrain has assets.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class TerrainAssetsTests
    {
        static Game game;
        static Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Terrain assets unit testing game");

            scene = new Scene(game);
            scene.Camera.Update(game.GameTime);
        }

        static TerrainDescription CreateDescription(bool startsActive = true, bool startsVisible = true)
        {
            return new()
            {
                Heightmap = new HeightmapDescription
                {
                    Heightmap = new float[4, 4]
                    {
                        { 0.0f, 0.3f, 0.7f, 1.0f },
                        { 0.1f, 0.4f, 0.8f, 0.2f },
                        { 0.2f, 0.5f, 0.9f, 0.3f },
                        { 0.3f, 0.6f, 1.0f, 0.4f },
                    },
                    CellSize = 2f,
                    MaximumHeight = 1f,
                    //No texture description: the terrain must skip the texture reading
                    Textures = null,
                },
                Quadtree = new(1),
                StartsActive = startsActive,
                StartsVisible = startsVisible,
            };
        }

        //ReadAssets builds its geometry through Task.Run/Parallel.For. After the D3D device is
        //created, work items queued to the thread pool can be lost, so the read is launched in a
        //Task.Run and awaited with a blocking wait (async continuations would be scheduled on the
        //broken pool and never resume). The timeout keeps any residual hang from blocking the run
        const int ReadAssetsTimeoutMs = 30_000;

        static Terrain ReadTerrain(TerrainDescription description = null)
        {
            var terrain = new Terrain(scene, "terrain", "terrain");
            var readTask = Task.Run(() => terrain.ReadAssets(description ?? CreateDescription()));
            if (!readTask.Wait(ReadAssetsTimeoutMs))
            {
                terrain.Dispose();
                Assert.Fail($"ReadAssets did not complete within {ReadAssetsTimeoutMs}ms: the thread pool work items are not scheduled after the game creation");
            }

            readTask.GetAwaiter().GetResult();
            return terrain;
        }

        /// <summary>
        /// Reading assets must build the geometry, the quadtree and the grid
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldBuildGeometryAndGrid()
        {
            // Arrange & Act
            var terrain = ReadTerrain();

            try
            {
                // Assert
                Assert.IsTrue(terrain.Active, "The terrain must start active");
                Assert.IsTrue(terrain.Visible, "The terrain must start visible");

                //4x4 height map: 3x3 quads = 18 picking triangles; the quadtree stores the triangles
                //crossing the leaf borders in each leaf, so the leaf items exceed the triangle count
                Assert.HasCount(32, terrain.GetGeometry(), "The picking quadtree must hold the terrain triangles");
                Assert.HasCount(96, terrain.GetPoints(), "The points must come from the triangle list");

                var box = terrain.GetBoundingBox();
                Assert.IsTrue(box.Size.X > 0f && box.Size.Z > 0f, "The bounding box must cover the terrain");
            }
            finally
            {
                terrain.Dispose();
            }
        }

        /// <summary>
        /// Reading assets must follow the activation flags of the description
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldFollowTheDescriptionFlags()
        {
            // Arrange & Act
            var terrain = ReadTerrain(CreateDescription(startsActive: false, startsVisible: false));

            try
            {
                // Assert
                Assert.IsFalse(terrain.Active, "The terrain must stay inactive");
                Assert.IsFalse(terrain.Visible, "The terrain must stay hidden");
            }
            finally
            {
                terrain.Dispose();
            }
        }

        /// <summary>
        /// Culling must follow the picking quadtree bounding box
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldFollowTheQuadtreeBox()
        {
            // Arrange
            var terrain = ReadTerrain();

            try
            {
                var box = terrain.GetBoundingBox();
                var disjointVolume = new Mock<ICullingVolume>();
                disjointVolume.Setup(v => v.Contains(box)).Returns(ContainmentType.Disjoint);
                var insideVolume = new Mock<ICullingVolume>();
                insideVolume.Setup(v => v.Contains(box)).Returns(ContainmentType.Contains);

                // Act
                bool cull = terrain.Cull(0, disjointVolume.Object, out float distanceCulled);
                bool notCulled = terrain.Cull(0, insideVolume.Object, out float distanceInside);

                // Assert
                Assert.IsTrue(cull, "A disjoint volume must cull the terrain");
                Assert.AreEqual(float.MaxValue, distanceCulled, "The culled distance must stay at the maximum");
                Assert.IsFalse(notCulled, "A contained volume must not cull the terrain");
                Assert.AreEqual(0f, distanceInside, "The contained distance must be zero");
            }
            finally
            {
                terrain.Dispose();
            }
        }

        /// <summary>
        /// Updating must keep the terrain active and map the grid without exceptions
        /// </summary>
        [TestMethod()]
        public void Update_ShouldMapTheGrid()
        {
            // Arrange
            var terrain = ReadTerrain();
            var context = new UpdateContext { GameTime = game.GameTime };

            try
            {
                // Act
                terrain.Update(context);

                // Assert
                Assert.IsTrue(terrain.Active, "An active terrain must stay active while updating");
                Assert.HasCount(32, terrain.GetGeometry(), "The update must not change the picking geometry");
            }
            finally
            {
                terrain.Dispose();
            }
        }

        /// <summary>
        /// Drawing must respect the visibility, the drawer mode and the shadow map guards
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldRespectTheGuards()
        {
            // Arrange
            var terrain = ReadTerrain();

            try
            {
                // Act & Assert
                Assert.IsFalse(
                    terrain.Draw(new DrawContext { DrawerMode = DrawerModes.None }),
                    "A draw without a drawer mode must not draw");
                Assert.IsFalse(
                    terrain.DrawShadows(new DrawContextShadows()),
                    "A shadow draw without shadow map must not cast");

                terrain.Visible = false;
                Assert.IsFalse(terrain.Draw(new DrawContext { DrawerMode = DrawerModes.Forward }), "A hidden terrain must not draw");
                Assert.IsFalse(terrain.DrawShadows(new DrawContextShadows { Camera = scene.Camera }), "A hidden terrain must not cast shadows");
            }
            finally
            {
                terrain.Dispose();
            }
        }

        /// <summary>
        /// The terrain must expose its default material once the assets are read
        /// </summary>
        [TestMethod()]
        public void Materials_ShouldExposeTheDefaultMaterial()
        {
            // Arrange
            var terrain = ReadTerrain();

            try
            {
                // Assert
                Assert.HasCount(1, terrain.GetMaterialNames(), "The terrain must expose the default material name");
                Assert.AreEqual("default", terrain.GetMaterialNames()[0], "The material name must be the default one");
                Assert.IsNotNull(terrain.GetMaterial("default"), "The default material must be available");

                // Act
                var replacement = new Mock<IMeshMaterial>().Object;
                bool replaced = terrain.ReplaceMaterial("default", replacement);

                // Assert
                Assert.IsTrue(replaced, "The replacement must be reported");
                Assert.AreSame(replacement, terrain.GetMaterial("default"), "The replacement must be returned");
                Assert.IsFalse(terrain.ReplaceMaterial("default", replacement), "Replacing with the same material must be a no-op");
            }
            finally
            {
                terrain.Dispose();
            }
        }
    }
}
