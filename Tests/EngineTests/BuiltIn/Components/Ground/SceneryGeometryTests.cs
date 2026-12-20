using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.BuiltIn.Components.ShadowMapping;
using Engine.BuiltIn.Drawers;
using Engine.Collections;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the scenery patch and drawing paths
    /// </summary>
    /// <remarks>
    /// These tests drive a scenery through a real box mesh built from scratch, so they cover the
    /// patch creation, the node visibility, the culling and the drawing paths that the asset-less
    /// tests cannot reach. The successful draw is kept out of the parallel run because the built
    /// in drawer shaders are cached process-wide per game.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    [DoNotParallelize]
    public class SceneryGeometryTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Scenery geometry unit testing game");

            //The shaders, constant buffers and drawers are cached process-wide and created with
            //the static BuiltInShaders graphics; point the shaders at this class's game and drop
            //the cache so this game owns every resource it draws with
            BuiltInShaders.Initialize(game);
            BuiltInShaders.DisposeResources();

            scene = new Scene(game);
            scene.Camera.Update(game.GameTime);
        }

        [ClassCleanup()]
        public static void Cleanup()
        {
            //Leave the process-wide shader cache empty so the next drawing class recreates its
            //resources against its own game instead of inheriting the resources of this game
            BuiltInShaders.DisposeResources();
        }

        //ReadAssets builds its patches through awaits over GPU work. After the D3D device is
        //created, thread pool work items queued from the main thread can be lost, so the read is
        //launched in a Task.Run and awaited with a blocking wait. The timeout keeps any residual
        //hang from blocking the run
        const int ReadAssetsTimeoutMs = 30_000;

        Scenery ReadScenery(string name = "scenery")
        {
            var box = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
            var description = new SceneryDescription
            {
                Quadtree = new QuadTreeOptions(1),
                Content = ContentDescription.FromContentData(VertexData.FromDescriptor(box), box.Indices, MaterialPhongContent.Default),
            };

            var scenery = new Scenery(scene, name, name);
            var readTask = Task.Run(() => scenery.ReadAssets(description));
            if (!readTask.Wait(ReadAssetsTimeoutMs))
            {
                scenery.Dispose();
                Assert.Fail($"ReadAssets did not complete within {ReadAssetsTimeoutMs}ms: the thread pool work items are not scheduled after the game creation");
            }

            readTask.GetAwaiter().GetResult();
            return scenery;
        }

        /// <summary>
        /// Reading assets must create one patch per leaf node and expose the content lights
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldCreatePatchesAndLights()
        {
            // Arrange && Act
            var scenery = ReadScenery();

            try
            {
                // Assert
                Assert.IsNotNull(scenery.Lights, "The content lights must be retrieved on read");
                Assert.IsTrue(scenery.Active, "A scenery with patches must be active");
                Assert.IsTrue(scenery.Visible, "A scenery with patches must be visible");

                var names = scenery.GetMaterialNames();
                var materials = scenery.GetMaterials();
                Assert.IsNotEmpty(names, "The scenery patches must expose their material names");
                Assert.IsNotEmpty(materials, "The scenery patches must expose their materials");
                Assert.IsNotNull(scenery.GetMaterial(names[0]), "A known material name must resolve to a material");
                Assert.IsTrue(scenery.ReplaceMaterial(names[0], materials[0]), "Replacing a known material must report the change");
                Assert.IsNull(scenery.GetMaterial("unknown material"), "An unknown material name must not resolve");
            }
            finally
            {
                scenery.Dispose();
            }
        }

        /// <summary>
        /// Updating with the camera looking at the scenery must mark the nodes as visible patches
        /// </summary>
        [TestMethod()]
        public void Update_ShouldComputeVisiblePatches()
        {
            // Arrange
            var scenery = ReadScenery();

            try
            {
                // Act
                scenery.Update(new UpdateContext { GameTime = game.GameTime });

                // Assert
                Assert.IsGreaterThan(0, scenery.VisiblePatchesCount, "The camera must see the scenery nodes");
            }
            finally
            {
                scenery.Dispose();
            }
        }

        /// <summary>
        /// Culling with a volume containing the scenery must report the nearest node distance
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldReportTheNearestNodeDistance()
        {
            // Arrange
            var scenery = ReadScenery();

            try
            {
                // Act
                var culled = scenery.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 50), out float distance);

                // Assert
                Assert.IsFalse(culled, "A volume containing the scenery must not cull it");
                Assert.IsGreaterThanOrEqualTo(0f, distance, "The cull distance must be the distance to the nearest node");
            }
            finally
            {
                scenery.Dispose();
            }
        }

        /// <summary>
        /// Culling with a disjoint volume must cull the scenery
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldCullADisjointVolume()
        {
            // Arrange
            var scenery = ReadScenery();

            try
            {
                // Act
                var culled = scenery.Cull(0, new IntersectionVolumeSphere(new Vector3(0, 0, 5000), 1), out float distance);

                // Assert
                Assert.IsTrue(culled, "A disjoint volume must cull the scenery");
                Assert.AreEqual(float.MaxValue, distance, "A culled scenery must keep the maximum distance");
            }
            finally
            {
                scenery.Dispose();
            }
        }

        /// <summary>
        /// Drawing shadows without a shadow map must not draw any patch
        /// </summary>
        [TestMethod()]
        public void DrawShadows_WithoutShadowMap_ShouldNotDraw()
        {
            // Arrange
            var scenery = ReadScenery();
            scenery.Update(new UpdateContext { GameTime = game.GameTime });

            try
            {
                // Act
                //The built-in shader statics are shared across the game instances of the suite, so a
                //real device context could bind a buffer of another device and fault; a mocked
                //context keeps the draw order-independent
                var device = new Mock<IEngineDeviceContext>();
                var drawn = scenery.DrawShadows(new DrawContextShadows
                {
                    Camera = scene.Camera,
                    PassContext = new PassContext { DeviceContext = device.Object },
                });

                // Assert
                Assert.IsFalse(drawn, "A scenery without a shadow map must not draw shadows");
            }
            finally
            {
                scenery.Dispose();
            }
        }

        /// <summary>
        /// Drawing a scenery with visible patches and a real device context must draw them
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldDrawThePatches()
        {
            // Arrange
            var scenery = ReadScenery();
            //The patch meshes stay unready until their buffers are processed
            game.BufferManager.CreateBuffers("scenery geometry tests draw");
            scenery.Update(new UpdateContext { GameTime = game.GameTime });

            try
            {
                // Act
                //A mocked device context keeps the draw order-independent across the suite's games
                var device = new Mock<IEngineDeviceContext>();
                var drawn = scenery.Draw(new DrawContext
                {
                    Camera = scene.Camera,
                    DrawerMode = DrawerModes.Forward | DrawerModes.OpaqueOnly,
                    PassContext = new PassContext { DeviceContext = device.Object },
                });

                // Assert
                Assert.IsTrue(drawn, "The visible scenery patches must draw");
            }
            finally
            {
                scenery.Dispose();
            }
        }

        /// <summary>
        /// Drawing shadows with a shadow map must draw the scenery patch shadows
        /// </summary>
        [TestMethod()]
        public void DrawShadows_WithAShadowMap_ShouldDrawThePatches()
        {
            // Arrange
            var scenery = ReadScenery();
            //The patch meshes stay unready until their buffers are processed
            game.BufferManager.CreateBuffers("scenery geometry tests shadow draw");
            scenery.Update(new UpdateContext { GameTime = game.GameTime });
            using var shadowMap = new ShadowMapSpot(scene, "scenery geometry spot", 256, 256, 2);
            shadowMap.LightSource = new Mock<ISceneLight>().Object;

            try
            {
                // Act
                //A mocked device context keeps the draw order-independent across the suite's games
                var device = new Mock<IEngineDeviceContext>();
                var drawn = scenery.DrawShadows(new DrawContextShadows
                {
                    Camera = scene.Camera,
                    ShadowMap = shadowMap,
                    PassContext = new PassContext { DeviceContext = device.Object },
                });

                // Assert
                Assert.IsTrue(drawn, "The scenery patches must cast their shadows with a shadow map");
            }
            finally
            {
                scenery.Dispose();
            }
        }
    }
}