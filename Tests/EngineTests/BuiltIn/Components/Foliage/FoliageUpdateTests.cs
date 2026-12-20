using Engine;
using Engine.BuiltIn.Components.Foliage;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Threading.Tasks;
using FoliageComponent = Engine.BuiltIn.Components.Foliage.Foliage;

namespace EngineTests.BuiltIn.Components.Foliage
{
    /// <summary>
    /// Tests for the foliage update, planting and draw paths
    /// </summary>
    /// <remarks>
    /// The planting runs through the scene picking, which completes without ground objects, so
    /// these tests drive a foliage component with a vegetation channel that needs no external
    /// texture files and cover the node visibility, the planting task, the write queue and the
    /// draw guards that the asset-less tests cannot reach.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FoliageUpdateTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Foliage update unit testing game");

            scene = new Scene(game);
            scene.Camera.Update(game.GameTime);
        }

        DrawContext CreateContext(DrawerModes drawerMode = DrawerModes.TransparentOnly)
        {
            return new DrawContext
            {
                Camera = scene.Camera,
                DrawerMode = drawerMode,
                PassContext = new PassContext(),
            };
        }

        /// <summary>
        /// A description with an enabled channel must create one patch per leaf node
        /// </summary>
        [TestMethod()]
        public async Task InitializeAssets_WithChannel_ShouldCreatePatches()
        {
            // Arrange
            var foliage = new FoliageComponent(scene, "foliage channel", "foliage channel");
            var description = new FoliageDescription
            {
                ChannelRed = new FoliageDescription.Channel
                {
                    Enabled = true,
                    EndRadius = 50f,
                },
            };
            await foliage.ReadAssets(description);

            try
            {
                // Act
                await foliage.InitializeAssets();

                // Assert
                Assert.IsNotEmpty(foliage.GetPatches(), "One patch per leaf node must be created for the enabled channel");
                Assert.AreEqual(200f, foliage.GetPlantingBounds().Size.X, "The planting area must keep the default scene bounds");
            }
            finally
            {
                foliage.Dispose();
            }
        }

        /// <summary>
        /// A channel with mismatched normal map count must be rejected on read
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_MismatchedNormalMaps_ShouldThrow()
        {
            // Arrange
            var foliage = new FoliageComponent(scene, "foliage mismatch", "foliage mismatch");
            var description = new FoliageDescription
            {
                ChannelRed = new FoliageDescription.Channel
                {
                    Enabled = true,
                    VegetationTextures = ["vegetation"],
                    VegetationNormalMaps = ["normal1", "normal2"],
                },
            };

            try
            {
                // Act && Assert
                var exception = await Assert.ThrowsExactlyAsync<EngineException>(async () => await foliage.ReadAssets(description));
                Assert.Contains("same slices", exception.Message, "The exception must report the normal map count mismatch");
            }
            finally
            {
                foliage.Dispose();
            }
        }

        /// <summary>
        /// Updating with the camera looking at the planting area must compute the visible nodes
        /// </summary>
        [TestMethod()]
        public async Task Update_ShouldComputeVisibleNodes()
        {
            // Arrange
            var foliage = new FoliageComponent(scene, "foliage update", "foliage update");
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
            //The sorting window is closed so the node sorting runs on the first update
            foliage.NodeSortingSeconds = 0f;

            try
            {
                // Act
                foliage.Update(new UpdateContext { GameTime = game.GameTime });

                // Assert
                Assert.IsNotEmpty(foliage.GetVisibleNodes(), "The camera must see the planting area nodes");
                Assert.AreEqual(scene.Camera.Position, foliage.PointOfView, "The camera position must be the point of view");
            }
            finally
            {
                foliage.Dispose();
            }
        }

        /// <summary>
        /// Updating with the camera looking away must keep no visible nodes
        /// </summary>
        [TestMethod()]
        public async Task Update_LookingAway_ShouldKeepNoVisibleNodes()
        {
            // Arrange
            var foliage = new FoliageComponent(scene, "foliage away", "foliage away");
            await foliage.ReadAssets(new FoliageDescription());
            await foliage.InitializeAssets();

            //The point of view is placed far behind the planting area, looking away from it
            var awayCamera = Camera.CreateOrtho(new Vector3(0, 0, 5000), new Vector3(0, 0, 6000), 800, 600);
            awayCamera.Update(game.GameTime);
            foliage.UseCameraAsPointOfView = false;
            foliage.PointOfView = awayCamera.Position;
            foliage.PointOfViewFrustum = awayCamera.Frustum;

            try
            {
                // Act
                foliage.Update(new UpdateContext { GameTime = game.GameTime });

                // Assert
                Assert.IsEmpty(foliage.GetVisibleNodes(), "A point of view looking away from the planting area sees no nodes");

                // Act && Assert
                Assert.IsFalse(foliage.Draw(CreateContext()), "A foliage without visible nodes draws nothing");
            }
            finally
            {
                awayCamera.Dispose();
                foliage.Dispose();
            }
        }

        /// <summary>
        /// Drawing a foliage with visible nodes but no ready patch must be skipped
        /// </summary>
        [TestMethod()]
        public async Task Draw_WithoutReadyPatches_ShouldBeSkipped()
        {
            // Arrange
            var foliage = new FoliageComponent(scene, "foliage draw", "foliage draw");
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
            foliage.Visible = true;
            foliage.Update(new UpdateContext { GameTime = game.GameTime });

            try
            {
                // Act && Assert
                Assert.IsFalse(foliage.Draw(CreateContext(DrawerModes.TransparentOnly)), "A foliage without ready patches draws nothing");
                Assert.IsFalse(foliage.Draw(CreateContext(DrawerModes.OpaqueOnly)), "The opaque stage must reject the alpha foliage blend");
                Assert.IsFalse(foliage.Draw(CreateContext(DrawerModes.Forward)), "A stage without a blend contract must reject the draw");
            }
            finally
            {
                foliage.Dispose();
            }
        }

        /// <summary>
        /// The planting task must run without exceptions when the scene has no ground
        /// </summary>
        [TestMethod()]
        public async Task Update_ShouldRunPlantingWithoutGround()
        {
            // Arrange
            var foliage = new FoliageComponent(scene, "foliage planting", "foliage planting");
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
            foliage.NodeSortingSeconds = 0f;

            try
            {
                // Act
                foliage.Update(new UpdateContext { GameTime = game.GameTime });

                // Assert
                Assert.IsNotEmpty(foliage.GetVisibleNodes(), "The update must keep the visible nodes while planting");
                Assert.IsFalse(foliage.IsWriteError, "A planting without ground must not mark a write error");
            }
            finally
            {
                foliage.Dispose();
            }
        }
    }
}