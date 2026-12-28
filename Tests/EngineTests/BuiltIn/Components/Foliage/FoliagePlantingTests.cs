using Engine;
using Engine.BuiltIn.Components.Foliage;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FoliageComponent = Engine.BuiltIn.Components.Foliage.Foliage;

namespace EngineTests.BuiltIn.Components.Foliage
{
    /// <summary>
    /// Tests for the foliage planting pipeline driven through the component update loop
    /// </summary>
    /// <remarks>
    /// The component launches its planting from a background task inside Update, so these tests pump
    /// the update loop until the fake pickable ground produces data and then let the synchronous
    /// visibility and write paths consume the planted patches. This covers the planting callback,
    /// the assign queue, the buffer lookup and the node visibility writes that the asset-less tests
    /// cannot reach.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FoliagePlantingTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the buffer manager used by the foliage buffer, so it is built once per class and reused
            game ??= new Game("Foliage planting unit testing game");

            //The scene is fresh to keep each test isolated
            scene = new Scene(game);
            scene.Camera.Update(game.GameTime);
        }

        /// <summary>
        /// The planting timeout window
        /// </summary>
        const int PlantingTimeoutMs = 30_000;

        /// <summary>
        /// Pumping the update loop until the background planting produces data for the visible patches
        /// </summary>
        /// <remarks>
        /// The pumping is synchronous on purpose: the planting launches nested thread pool work
        /// (Parallel.ForEachAsync over scene picking), so awaiting a delay here can be starved and
        /// never resume. A blocking sleep keeps the timeout reliable under that pressure.
        /// </remarks>
        static bool DrivePlanting(FoliageComponent foliage)
        {
            var stopwatch = Stopwatch.StartNew();

            //The planting runs in the background task launched by Update; pump updates until data appears
            while (stopwatch.ElapsedMilliseconds < PlantingTimeoutMs)
            {
                foliage.Update(new UpdateContext { GameTime = game.GameTime });

                if (foliage.GetPatches().Any(p => p.WithData))
                {
                    break;
                }

                Thread.Sleep(20);
            }

            //Keep pumping so a processing pass lands once the planting task releases the guard.
            //The guard only clears after every patch finishes planting, which is later than the
            //first data point, so a short burst of passes is not enough
            var settle = Stopwatch.StartNew();
            while (settle.ElapsedMilliseconds < 2000)
            {
                foliage.Update(new UpdateContext { GameTime = game.GameTime });

                if (foliage.GetPatches().Any(p => p.Ready))
                {
                    break;
                }

                Thread.Sleep(20);
            }

            return foliage.GetPatches().Any(p => p.WithData);
        }

        /// <summary>
        /// Updating with a pickable ground must plant the visible patches and write their data
        /// </summary>
        [TestMethod()]
        public async Task Update_ShouldPlantAndWriteTheVisiblePatches()
        {
            // Arrange
            var foliage = new FoliageComponent(scene, "foliage planting pipeline", "foliage planting pipeline");
            scene.Components.AddComponent(new FakeGround(
            [
                new Vector3(1f, 0f, 0f),
                new Vector3(2f, 0f, 0f),
                new Vector3(3f, 0f, 0f),
                new Vector3(4f, 0f, 0f),
            ]), SceneObjectUsages.Ground, 0);
            var description = new FoliageDescription
            {
                ChannelRed = new FoliageDescription.Channel
                {
                    Enabled = true,
                    EndRadius = 50f,
                    Density = 1f,
                },
            };
            await foliage.ReadAssets(description);
            await foliage.InitializeAssets();
            //The sorting window is closed so the node sorting runs on the first update
            foliage.NodeSortingSeconds = 0f;
            foliage.Visible = true;

            try
            {
                // Act
                var planted = DrivePlanting(foliage);

                // Assert
                Assert.IsTrue(planted, "The planting must produce data for the visible patches");
                Assert.IsNotEmpty(foliage.GetVisibleNodes(), "The camera must see the planting area nodes");
                Assert.Contains(p => p.WithData, foliage.GetPatches(), "The visible patches must be planted with data");
            }
            finally
            {
                foliage.Dispose();
            }
        }

        /// <summary>
        /// Drawing an initialized foliage with the visible flag off must be skipped
        /// </summary>
        [TestMethod()]
        public async Task Draw_WithoutVisibleFlag_ShouldBeSkipped()
        {
            // Arrange
            var foliage = new FoliageComponent(scene, "foliage invisible", "foliage invisible");
            var description = new FoliageDescription
            {
                ChannelRed = new FoliageDescription.Channel
                {
                    Enabled = true,
                    EndRadius = 50f,
                },
            };
            await foliage.ReadAssets(description);
            await foliage.InitializeAssets();
            foliage.Visible = false;

            try
            {
                // Act && Assert
                Assert.IsFalse(foliage.Draw(new DrawContext
                {
                    Camera = scene.Camera,
                    DrawerMode = DrawerModes.TransparentOnly,
                    PassContext = new PassContext(),
                }), "A foliage with the visible flag off draws nothing");
            }
            finally
            {
                foliage.Dispose();
            }
        }

        /// <summary>
        /// Pickable ground scene object cycling through fixed picking positions
        /// </summary>
        sealed class FakeGround(Vector3[] positions) : ISceneObject, IRayPickable<Triangle>
        {
            int next = 0;

            /// <inheritdoc/>
            public string Id { get; } = "planting fake ground";
            /// <inheritdoc/>
            public string Name { get; set; } = "planting fake ground";
            /// <inheritdoc/>
            public bool Active { get; set; } = true;
            /// <inheritdoc/>
            public Scene Scene { get; set; }
            /// <inheritdoc/>
            public SceneObjectUsages Usage { get; set; } = SceneObjectUsages.Ground;
            /// <inheritdoc/>
            public int VisionLayers { get; set; }
            /// <inheritdoc/>
            public int ProcessingLayer { get; set; }
            /// <inheritdoc/>
            public bool HasOwner => Owner != null;
            /// <inheritdoc/>
            public ISceneObject Owner { get; set; }

            /// <inheritdoc/>
            public PickingHullTypes PickingHull { get; set; } = PickingHullTypes.Default;
            /// <inheritdoc/>
            public PickingHullTypes PathFindingHull { get; set; } = PickingHullTypes.None;

            /// <inheritdoc/>
            public bool PickNearest(in PickingRay ray, out PickingResult<Triangle> result)
            {
                return PickFirst(in ray, out result);
            }
            /// <inheritdoc/>
            public bool PickFirst(in PickingRay ray, out PickingResult<Triangle> result)
            {
                int index = (Interlocked.Increment(ref next) - 1) % positions.Length;
                result = new PickingResult<Triangle>(positions[index], 1f, new Triangle(Vector3.Zero, Vector3.UnitX, Vector3.UnitZ));

                return true;
            }
            /// <inheritdoc/>
            public bool PickAll(in PickingRay ray, out PickingResult<Triangle>[] results)
            {
                results = [];

                return false;
            }
            /// <inheritdoc/>
            public BoundingSphere GetBoundingSphere(bool refresh = false)
            {
                return new BoundingSphere(Vector3.Zero, 20f);
            }
            /// <inheritdoc/>
            public BoundingBox GetBoundingBox(bool refresh = false)
            {
                return new BoundingBox(Vector3.One * -20f, Vector3.One * 20f);
            }
            /// <inheritdoc/>
            public OrientedBoundingBox GetOrientedBoundingBox(bool refresh = false)
            {
                return new OrientedBoundingBox(GetBoundingBox());
            }
            /// <inheritdoc/>
            public Triangle[] GetGeometry(PickingMode geometryType, bool refresh = false)
            {
                return [];
            }
            /// <inheritdoc/>
            public Triangle[] GetGeometry(bool refresh = false)
            {
                return [];
            }
            /// <inheritdoc/>
            public Vector3[] GetPoints(bool refresh = false)
            {
                return [];
            }
        }
    }
}