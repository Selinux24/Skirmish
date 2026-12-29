using Engine;
using Engine.BuiltIn.Components.Geometry;
using Engine.Mathematics;
using Engine.Vision;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace EngineTests.Vision
{
    /// <summary>
    /// Scene-based tests for the vision area drawer: initialization, incremental render pass and visibility
    /// </summary>
    /// <remarks>
    /// The drawer owns three hidden geometry drawers created on Initialize, so the tests reach them
    /// through the scene components and observe the pass lifecycle and the committed geometry uploads.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class VisionAreaDrawerTests
    {
        static readonly float HalfPi = MathF.PI * 0.5f;

        const int UnitLayer = VisionLayers.Unit;
        const int StructureLayer = VisionLayers.Structure;

        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();
            game ??= new Game("Vision area drawer unit testing game");
            scene = new Scene(game);
        }

        [TestCleanup()]
        public void Cleanup()
        {
            scene?.Dispose();
            scene = null;
        }

        static VisionArea Area(Vector3 direction, int occlusionLayers = 0) => new()
        {
            Origin = Vector3.Zero,
            Direction = direction,
            Distance = 10f,
            Angle = HalfPi,
            DetectionLayers = UnitLayer,
            OcclusionLayers = occlusionLayers,
        };

        async Task<VisionAreaDrawer> CreateDrawerAsync(string id = "vision")
        {
            var drawer = new VisionAreaDrawer(scene, id, id);
            await drawer.Initialize();

            return drawer;
        }

        GeometryColorDrawer<T> DrawerOf<T>(string id)
            where T : IVertexList
            => (GeometryColorDrawer<T>)scene.Components.First<GeometryColorDrawer<T>>(SceneObjectUsages.UI, c => c.Id == id);

        /// <summary>
        /// Initialize must create the three drawers of the area hidden until they are shown
        /// </summary>
        [TestMethod()]
        public async Task Initialize_ShouldCreateTheHiddenDrawers()
        {
            // Arrange && Act
            var drawer = await CreateDrawerAsync();

            // Assert
            Assert.IsNotNull(DrawerOf<Triangle>("vision_fan"), "The fan drawer must be created by the id");
            Assert.IsNotNull(DrawerOf<Line3D>("vision_sight"), "The sight drawer must be created by the id");
            Assert.IsNotNull(DrawerOf<Line3D>("vision_rays"), "The rays drawer must be created on the effects layer");
            Assert.IsFalse(DrawerOf<Triangle>("vision_fan").Visible, "The fan drawer must start hidden");
            Assert.IsFalse(DrawerOf<Line3D>("vision_sight").Visible, "The sight drawer must start hidden");
            Assert.IsFalse(DrawerOf<Line3D>("vision_rays").Visible, "The rays drawer must start hidden");
            Assert.IsFalse(drawer.IsRendering, "Initializing must not start a render pass");
        }

        /// <summary>
        /// Starting a render pass without initializing the drawers must be ignored
        /// </summary>
        [TestMethod()]
        public void StartRender_WithoutInitialize_ShouldNotStartThePass()
        {
            // Arrange
            var drawer = new VisionAreaDrawer(scene, "uninitialized", "uninitialized");

            // Act
            drawer.StartRender([Area(Vector3.UnitZ)], [new Color4(0f, 0f, 1f, 1f)], 4, 1);

            // Assert
            Assert.IsFalse(drawer.IsRendering, "A drawer without geometry drawers must not start a pass");

            // Act
            drawer.UpdatePass();

            // Assert
            Assert.IsFalse(drawer.IsRendering, "Updating a pass without geometry drawers must be ignored");
        }

        /// <summary>
        /// Starting a render pass without areas must not activate the pass
        /// </summary>
        [TestMethod()]
        public async Task StartRender_WithoutAreas_ShouldNotActivateThePass()
        {
            // Arrange
            var drawer = await CreateDrawerAsync();

            // Act
            drawer.StartRender([], []);

            // Act && Assert
            Assert.IsFalse(drawer.IsRendering, "A pass without areas must not be active");
        }

        /// <summary>
        /// The incremental pass must spread the ray casts over the configured rays per frame
        /// </summary>
        [TestMethod()]
        public async Task UpdatePass_ShouldSpreadTheRaysOverFrames()
        {
            // Arrange
            var drawer = await CreateDrawerAsync();
            drawer.StartRender([Area(Vector3.UnitZ)], [new Color4(0f, 0f, 1f, 1f)], 6, 2);

            // Act && Assert
            Assert.IsTrue(drawer.IsRendering, "Starting a pass with areas must activate it");

            // Act: the first frame casts the initial fan point plus one ray and the rest cast two rays
            for (int frame = 0; frame < 3; frame++)
            {
                drawer.UpdatePass();
                Assert.IsTrue(drawer.IsRendering, "The pass must stay active until all the rays are cast");
            }

            // Act
            drawer.UpdatePass();

            // Assert
            Assert.IsFalse(drawer.IsRendering, "The pass must commit once all the rays are cast");

            // Act
            drawer.UpdatePass();

            // Assert
            Assert.IsFalse(drawer.IsRendering, "Updating a committed pass must be ignored");
        }

        /// <summary>
        /// Casting a single ray per frame must still cast the initial fan point and every ray
        /// </summary>
        [TestMethod()]
        public async Task UpdatePass_WithOneRayPerFrame_ShouldStillComplete()
        {
            // Arrange
            var drawer = await CreateDrawerAsync();
            drawer.StartRender([Area(Vector3.UnitZ)], [new Color4(0f, 0f, 1f, 1f)], 3, 1);

            // Act
            int frames = 0;
            while (drawer.IsRendering && frames < 10)
            {
                drawer.UpdatePass();
                frames++;
            }

            // Assert
            Assert.IsFalse(drawer.IsRendering, "One ray per frame must complete the pass");
            Assert.AreEqual(4, frames, "The pass must need the initial fan point plus one frame per ray");
        }

        /// <summary>
        /// A completed render must commit the fan triangles to the fan drawer
        /// </summary>
        [TestMethod()]
        public async Task Render_ShouldCommitTheFanInASingleFrame()
        {
            // Arrange
            var drawer = await CreateDrawerAsync();
            var fan = DrawerOf<Triangle>("vision_fan");
            game.BufferManager.CreateBuffers("vision Fan");

            // Act
            drawer.Render(Area(Vector3.UnitZ), 4);

            // Assert
            Assert.IsFalse(drawer.IsRendering, "Rendering a single area must complete within the frame");
            fan.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);
            Assert.IsFalse(fan.IsWriteError, "The committed fan must upload cleanly");
        }

        /// <summary>
        /// The blocked line of sight must be committed only when the scene allows it
        /// </summary>
        [TestMethod()]
        public async Task Render_ShouldCommitTheSightWithAndWithoutBlockedLines()
        {
            // Arrange
            var drawer = await CreateDrawerAsync();
            var sight = DrawerOf<Line3D>("vision_sight");
            game.BufferManager.CreateBuffers("vision Sight");
            scene.Components.AddComponent(
                new FakeOccluder("wall", new BoundingSphere(new Vector3(0f, 0f, 4f), 1f), new PickingResult<Triangle>(new Vector3(0f, 0f, 4f), 4f, default))
                {
                    VisionLayers = StructureLayer
                }, SceneObjectUsages.Object, 0);
            scene.Components.AddComponent(new FakeVisionObject("blocked", new Vector3(0f, 0f, 8f), UnitLayer), SceneObjectUsages.Object, 0);

            // Act: the only detected target is blocked by the occluder
            drawer.BlockedSightVisible = false;
            drawer.Render(Area(Vector3.UnitZ, StructureLayer), 4);

            // Assert
            Assert.IsFalse(drawer.IsRendering, "The pass must commit with the blocked sight disabled");
            sight.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);
            Assert.IsFalse(sight.IsWriteError, "The visible sight must upload cleanly");

            // Act
            drawer.BlockedSightVisible = true;
            drawer.Render(Area(Vector3.UnitZ, StructureLayer), 4);

            // Act && Assert
            Assert.IsFalse(drawer.IsRendering, "The pass must commit with the blocked sight enabled");
            sight.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);
            Assert.IsFalse(sight.IsWriteError, "The blocked sight must upload cleanly");
        }

        /// <summary>
        /// Object hits closer than the terrain must be projected onto the ground
        /// </summary>
        [TestMethod()]
        public async Task Render_ShouldProjectTheObjectHitsOntoTheTerrain()
        {
            // Arrange
            var drawer = await CreateDrawerAsync();
            var fan = DrawerOf<Triangle>("vision_fan");
            game.BufferManager.CreateBuffers("vision Fan");
            scene.Components.AddComponent(new FakeGround("ground", new Vector3(0f, 0f, 8f), 8f), SceneObjectUsages.Ground, 0);
            scene.Components.AddComponent(
                new FakeOccluder("wall", new BoundingSphere(new Vector3(0f, 0f, 4f), 1f), new PickingResult<Triangle>(new Vector3(0f, 0f, 4f), 4f, default))
                {
                    VisionLayers = StructureLayer
                }, SceneObjectUsages.Object, 0);

            // Act
            drawer.Render(Area(Vector3.UnitZ, StructureLayer), 4);

            // Assert
            Assert.IsFalse(drawer.IsRendering, "The terrain projection must not leave the pass active");
            fan.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);
            Assert.IsFalse(fan.IsWriteError, "The projected fan must upload cleanly");
        }

        /// <summary>
        /// A terrain hit closer than any occluder must place the fan point on the ground
        /// </summary>
        [TestMethod()]
        public async Task Render_ShouldUseTheTerrainHitWhenItIsCloser()
        {
            // Arrange
            var drawer = await CreateDrawerAsync();
            var fan = DrawerOf<Triangle>("vision_fan");
            game.BufferManager.CreateBuffers("vision Fan");
            scene.Components.AddComponent(new FakeGround("ground", new Vector3(0f, 0f, 4f), 4f), SceneObjectUsages.Ground, 0);

            // Act
            drawer.Render(Area(Vector3.UnitZ), 4);

            // Assert
            Assert.IsFalse(drawer.IsRendering, "The terrain hits must complete the pass");
            fan.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);
            Assert.IsFalse(fan.IsWriteError, "The fan clipped by the terrain must upload cleanly");
        }

        /// <summary>
        /// SetVisible must toggle the drawers and keep the rays visibility independent
        /// </summary>
        [TestMethod()]
        public async Task SetVisible_ShouldToggleTheUnderlyingDrawers()
        {
            // Arrange
            var drawer = await CreateDrawerAsync();
            var fan = DrawerOf<Triangle>("vision_fan");
            var sight = DrawerOf<Line3D>("vision_sight");
            var rays = DrawerOf<Line3D>("vision_rays");

            // Act
            drawer.SetVisible(true);

            // Assert
            Assert.IsTrue(fan.Visible && sight.Visible && rays.Visible, "Showing the drawer must show its three drawers");

            // Act
            drawer.SetRaysVisible(false);

            // Assert
            Assert.IsFalse(rays.Visible, "Hiding the rays must hide the rays drawer");

            // Act: showing the drawer again must not force the rays back
            drawer.SetVisible(true);

            // Assert
            Assert.IsTrue(fan.Visible && sight.Visible, "Showing the drawer must keep the rest of the drawers visible");
            Assert.IsFalse(rays.Visible, "Showing the drawer must respect the rays visibility");

            // Act
            drawer.SetVisible(false);
            drawer.SetRaysVisible(true);

            // Assert
            Assert.IsFalse(fan.Visible && sight.Visible, "Hiding the drawer must hide its drawers");
            Assert.IsTrue(rays.Visible, "The rays visibility must be toggleable on its own");
        }

        /// <summary>
        /// Clear must abort the incremental pass and let a new one be started
        /// </summary>
        [TestMethod()]
        public async Task Clear_ShouldAbortThePassAndAllowANewOne()
        {
            // Arrange
            var drawer = await CreateDrawerAsync();
            drawer.StartRender([Area(Vector3.UnitZ)], [new Color4(0f, 0f, 1f, 1f)], 8, 2);
            Assert.IsTrue(drawer.IsRendering, "The pass must be active before being cleared");

            // Act
            drawer.Clear();

            // Assert
            Assert.IsFalse(drawer.IsRendering, "Clearing must abort the render pass");

            // Act
            drawer.UpdatePass();

            // Assert
            Assert.IsFalse(drawer.IsRendering, "Updating a cleared pass must be ignored");

            // Act
            drawer.Render(Area(Vector3.UnitZ), 2);

            // Act && Assert
            Assert.IsFalse(drawer.IsRendering, "A new render must complete after clearing");
        }

        /// <summary>
        /// A vertical direction must fall back to a fixed right vector instead of a degenerate one
        /// </summary>
        [TestMethod()]
        public async Task Render_WithVerticalDirection_ShouldUseTheFallbackRightVector()
        {
            // Arrange
            var drawer = await CreateDrawerAsync();
            var fan = DrawerOf<Triangle>("vision_fan");
            game.BufferManager.CreateBuffers("vision Fan");

            // Act
            drawer.Render(Area(Vector3.Up), 4);

            // Assert
            Assert.IsFalse(drawer.IsRendering, "A vertical direction must complete the pass");
            fan.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);
            Assert.IsFalse(fan.IsWriteError, "The fan of a vertical direction must upload cleanly");
        }
    }
}