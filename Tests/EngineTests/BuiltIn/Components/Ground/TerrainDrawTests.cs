using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.BuiltIn.Components.ShadowMapping;
using Engine.BuiltIn.Drawers;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the terrain drawing paths and the texture reading
    /// </summary>
    /// <remarks>
    /// The terrain draws through the built in drawer singletons, which are cached process-wide with
    /// the game that first requested them; the cache is cleared and the class is kept out of the
    /// parallel run so the drawers always belong to this class's game. The draws use a mocked device
    /// context, which is deterministic for the buffer bindings.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    [DoNotParallelize]
    public class TerrainDrawTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Terrain draw unit testing game");

            //The drawers are cached process-wide and created with the static BuiltInShaders game, and
            //a drawer of another device fails the buffer bindings; point the shaders at this class's
            //game and clear the cache so this game owns the drawers it draws with
            BuiltInShaders.Initialize(game);
            var drawers = typeof(BuiltInShaders)
                .GetField("drawers", BindingFlags.NonPublic | BindingFlags.Static)
                .GetValue(null);
            drawers.GetType().GetMethod("Clear", Type.EmptyTypes).Invoke(drawers, null);

            scene = new Scene(game);
            scene.Camera.Update(game.GameTime);
        }

        const int ReadAssetsTimeoutMs = 30_000;

        static void RunSync(Task task)
        {
            if (!task.Wait(ReadAssetsTimeoutMs))
            {
                Assert.Fail($"The operation did not complete within {ReadAssetsTimeoutMs}ms: the thread pool work items are not scheduled after the game creation");
            }

            task.GetAwaiter().GetResult();
        }

        static TerrainDescription CreateDescription(bool startsActive = true, HeightmapTexturesDescription textures = null)
        {
            return new()
            {
                Heightmap = new HeightmapDescription
                {
                    //A 25x25 map is the smallest that yields a grid node with at least one triangle
                    //at the grid LOD levels, so the index buffer descriptors are not discarded empty
                    Heightmap = BuildHeightmap(25),
                    CellSize = 2f,
                    MaximumHeight = 1f,
                    Textures = textures,
                },
                Quadtree = new(1),
                StartsActive = startsActive,
            };
        }

        static float[,] BuildHeightmap(int size)
        {
            var map = new float[size, size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    map[y, x] = (x + y) % 4 / 3f;
                }
            }

            return map;
        }

        Terrain ReadTerrain(TerrainDescription description = null, bool mapNodes = false)
        {
            var terrain = new Terrain(scene, "terrain", "terrain");
            RunSync(Task.Run(() => terrain.ReadAssets(description ?? CreateDescription()), TestContext.CancellationToken));

            //The grid buffer descriptors must be processed for the drawer bindings to succeed
            game.BufferManager.CreateBuffers("terrain draw unit tests");

            if (mapNodes)
            {
                //The grid nodes are mapped by an asynchronous update work item; poll until the
                //high LOD nodes carry their index buffer descriptor so the draw is deterministic
                terrain.Update(new UpdateContext { GameTime = game.GameTime });
                WaitUntilNodesMapped(terrain);
            }

            return terrain;
        }

        static bool IsNodeMapped(object terrain)
        {
            var mapGrid = typeof(Terrain).GetField("mapGrid", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(terrain);
            if (mapGrid == null)
            {
                return false;
            }

            var nodesHigh = (Array)typeof(TerrainGrid).GetField("NodesHigh", BindingFlags.Public | BindingFlags.Instance).GetValue(mapGrid);
            for (int i = 0; i < nodesHigh.Length; i++)
            {
                var ib = nodesHigh.GetValue(i).GetType().GetField("IBDesc").GetValue(nodesHigh.GetValue(i));
                if (ib == null)
                {
                    return false;
                }
            }

            return true;
        }

        static void WaitUntilNodesMapped(object terrain)
        {
            for (int attempt = 0; attempt < 100; attempt++)
            {
                if (IsNodeMapped(terrain))
                {
                    return;
                }

                Thread.Sleep(25);
            }

            Assert.Fail("The terrain grid nodes were not mapped within the wait window");
        }

        /// <summary>
        /// Reading a terrain without a height map description must fail
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithoutHeightmap_ShouldThrow()
        {
            // Arrange
            var description = CreateDescription();
            description.Heightmap = null;

            // Act && Assert
            var exception = Assert.ThrowsExactly<AggregateException>(
                () => RunSync(Task.Run(() => new Terrain(scene, "terrain", "terrain").ReadAssets(description), TestContext.CancellationToken)),
                "A terrain without a height map must fail the read");

            Assert.IsInstanceOfType<EngineException>(exception.InnerException, "The read must fail with an engine exception");
        }

        /// <summary>
        /// Reading the slope and the alpha map textures must complete and keep the terrain usable
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithTextures_ShouldReadTheSlopeAndAlphaMaps()
        {
            // Arrange
            var textures = new HeightmapTexturesDescription
            {
                //The texture folder is relative to the height map content path, which defaults to Resources
                ContentPath = "",
                NormalMaps = ["Font.png"],
                UseSlopes = true,
                TexturesLR = ["Font.png"],
                TexturesHR = ["Font.png"],
                UseAlphaMapping = true,
                ColorTextures = ["Font.png"],
                AlphaMap = "Font.png",
            };

            // Act
            var terrain = ReadTerrain(CreateDescription(textures: textures));

            try
            {
                // Assert
                Assert.IsTrue(terrain.Active, "The textured terrain must start active");
                Assert.IsTrue(terrain.Visible, "The textured terrain must start visible");
                Assert.HasCount(1, terrain.GetMaterialNames(), "The textured terrain must expose the material");
            }
            finally
            {
                terrain.Dispose();
            }
        }

        /// <summary>
        /// An inactive terrain must skip the grid update
        /// </summary>
        [TestMethod()]
        public void Update_WhenInactive_ShouldSkip()
        {
            // Arrange
            var terrain = ReadTerrain(CreateDescription(startsActive: false));

            try
            {
                // Act
                terrain.Update(new UpdateContext { GameTime = game.GameTime });

                // Assert
                Assert.IsFalse(terrain.Active, "An inactive terrain must stay inactive after the update");
            }
            finally
            {
                terrain.Dispose();
            }
        }

        /// <summary>
        /// The forward drawer mode must draw the visible terrain grid
        /// </summary>
        [TestMethod()]
        public void Draw_Forward_ShouldDrawTheTerrain()
        {
            // Arrange
            var terrain = ReadTerrain(mapNodes: true);
            var device = new Mock<IEngineDeviceContext>();

            try
            {
                // Act
                var drawn = terrain.Draw(new DrawContext
                {
                    Camera = scene.Camera,
                    DrawerMode = DrawerModes.Forward | DrawerModes.OpaqueOnly,
                    PassContext = new PassContext { DeviceContext = device.Object },
                    Lights = scene.Lights,
                });

                // Assert
                Assert.IsTrue(drawn, "The terrain grid must draw in the forward stage");
            }
            finally
            {
                terrain.Dispose();
            }
        }

        /// <summary>
        /// The deferred drawer mode must draw the visible terrain grid
        /// </summary>
        [TestMethod()]
        public void Draw_Deferred_ShouldDrawTheTerrain()
        {
            // Arrange
            var terrain = ReadTerrain(mapNodes: true);
            var device = new Mock<IEngineDeviceContext>();

            try
            {
                // Act
                var drawn = terrain.Draw(new DrawContext
                {
                    Camera = scene.Camera,
                    DrawerMode = DrawerModes.Deferred | DrawerModes.OpaqueOnly,
                    PassContext = new PassContext { DeviceContext = device.Object },
                    Lights = scene.Lights,
                });

                // Assert
                Assert.IsTrue(drawn, "The terrain grid must draw in the deferred stage");
            }
            finally
            {
                terrain.Dispose();
            }
        }

        /// <summary>
        /// A visible terrain with a shadow map must draw its shadow casters
        /// </summary>
        [TestMethod()]
        public void DrawShadows_WithAShadowMap_ShouldDraw()
        {
            // Arrange
            using var shadowMap = new ShadowMapSpot(scene, "terrain spot", 256, 256, 2);
            shadowMap.LightSource = new Mock<ISceneLight>().Object;
            var terrain = ReadTerrain(mapNodes: true);
            var device = new Mock<IEngineDeviceContext>();

            try
            {
                // Act
                var drawn = terrain.DrawShadows(new DrawContextShadows
                {
                    Camera = scene.Camera,
                    ShadowMap = shadowMap,
                    PassContext = new PassContext { DeviceContext = device.Object },
                });

                // Assert
                Assert.IsTrue(drawn, "The terrain must draw its shadows with a shadow map");
            }
            finally
            {
                terrain.Dispose();
            }
        }

        public TestContext TestContext { get; set; }
    }
}