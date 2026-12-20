using Engine;
using Engine.BuiltIn.Components.Geometry;
using Engine.BuiltIn.Components.ShadowMapping;
using Engine.BuiltIn.Drawers;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Geometry
{
    /// <summary>
    /// Tests for the geometry drawer component
    /// </summary>
    /// <remarks>
    /// The drawer uploads its vertex bag to a GPU buffer and draws through the built in drawer
    /// singletons, so the tests cover the guards, the bag lifecycle, the write error state, the
    /// material API, the successful forward draw and the shadow casting paths. The shader cache
    /// is pointed at this class's game and the class is kept out of the parallel run so the
    /// drawers always belong to this game.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    [DoNotParallelize]
    public class GeometryDrawerTests
    {
        Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //Each test owns a fresh game and buffer manager. The shared vertex buffers accumulate
            //descriptor state across tests, and that accumulation corrupts the buffer offsets so a
            //drawer can end up writing past the allocated buffer (GPU write failed). A fresh game
            //per test keeps the buffer manager clean and the uploads deterministic.
            game = new Game("Geometry drawer unit testing game");

            //The shaders, constant buffers and drawers are cached process-wide and created with
            //the static BuiltInShaders graphics; point the shaders at this test's game and drop
            //the cache so this game owns every resource it draws with
            BuiltInShaders.Initialize(game);
            BuiltInShaders.DisposeResources();

            scene = new Scene(game);
        }

        [TestCleanup()]
        public void TestCleanup()
        {
            scene?.Dispose();
            scene = null;

            game?.Dispose();
            game = null;

            BuiltInShaders.DisposeResources();
        }

        [ClassCleanup()]
        public static void Cleanup()
        {
            //Leave the process-wide shader cache empty so the next drawing class recreates its
            //resources against its own game instead of inheriting the resources of this game
            BuiltInShaders.DisposeResources();
        }

        static GeometryDrawerDescription<VertexPositionColor> CreateDescription(Topology topology = Topology.TriangleList, VertexPositionColor[] vertices = null)
        {
            return new GeometryDrawerDescription<VertexPositionColor>
            {
                Topology = topology,
                Vertices = vertices,
                TintColor = new Color4(1f, 0f, 0f, 1f),
                TextureIndex = 2,
                UseAnisotropic = true,
            };
        }

        static VertexPositionColor Vertex(float x)
        {
            return new() { Position = new Vector3(x, 0, 0), Color = Color4.White };
        }

        DrawContext CreateContext(DrawerModes mode = DrawerModes.OpaqueOnly | DrawerModes.Forward)
        {
            var camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600);
            camera.Update(game.GameTime);

            return new DrawContext
            {
                Camera = camera,
                DrawerMode = mode,
                PassContext = new PassContext { DeviceContext = game.Graphics.ImmediateContext },
            };
        }

        async Task<GeometryDrawer<VertexPositionColor>> CreateDrawerAsync(string name = "geometry", bool withVertices = true)
        {
            var drawer = new GeometryDrawer<VertexPositionColor>(scene, name, name);

            await drawer.ReadAssets(CreateDescription(Topology.TriangleList, withVertices ? [Vertex(0), Vertex(1)] : null));
            game.BufferManager.CreateBuffers(name);

            return drawer;
        }

        /// <summary>
        /// Creates a drawer and uploads its vertices, failing the test if the GPU upload errors.
        /// </summary>
        async Task<GeometryDrawer<VertexPositionColor>> CreateDrawerWithUploadAsync(string name)
        {
            var drawer = await CreateDrawerAsync(name);
            drawer.WriteDataInBuffer();

            Assert.IsFalse(drawer.IsWriteError, "The vertex buffer upload failed");

            return drawer;
        }

        /// <summary>
        /// A new geometry drawer must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var drawer = new GeometryDrawer<VertexPositionColor>(scene, "geometry", "geometry");

            // Assert
            Assert.IsFalse(drawer.BuffersReady, "A new drawer has no ready buffers");
            Assert.AreEqual(0u, drawer.Count, "A new drawer has no vertices to draw");
            Assert.AreEqual(Color4.White, drawer.TintColor, "The default tint color is white");
            Assert.AreEqual(0u, drawer.TextureIndex, "The default texture index is zero");
            Assert.IsFalse(drawer.UseAnisotropic, "Anisotropic filtering is disabled by default");
            Assert.IsNotNull(drawer.Manipulator, "A default manipulator must exist");
            Assert.IsFalse(drawer.IsWriteError, "A new drawer is not dirty");
        }

        /// <summary>
        /// The constructor must reject an invalid scene or id
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldRejectInvalidArguments()
        {
            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new GeometryDrawer<VertexPositionColor>(null, "geometry", "geometry"), "The scene must be specified");
            Assert.ThrowsExactly<ArgumentNullException>(() => new GeometryDrawer<VertexPositionColor>(scene, null, "geometry"), "An id must be specified");
        }

        /// <summary>
        /// Reading a null description must be rejected
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_NullDescription_ShouldThrow()
        {
            // Arrange
            var drawer = new GeometryDrawer<VertexPositionColor>(scene, "geometry", "geometry");

            // Act && Assert
            await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await drawer.ReadAssets(null));
        }

        /// <summary>
        /// Reading without a topology must be rejected
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_UndefinedTopology_ShouldThrow()
        {
            // Arrange
            var drawer = new GeometryDrawer<VertexPositionColor>(scene, "geometry", "geometry");

            // Act && Assert
            await Assert.ThrowsExactlyAsync<EngineException>(async () => await drawer.ReadAssets(CreateDescription(Topology.Undefined)));
        }

        /// <summary>
        /// Reading without vertices must queue a capacity-sized buffer
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithoutVertices_ShouldQueueBuffers()
        {
            // Arrange && Act
            var drawer = await CreateDrawerAsync("geometry", withVertices: false);

            // Assert
            Assert.IsTrue(drawer.BuffersReady, "CreateBuffers must materialize the queued vertex buffer");
            Assert.AreEqual(0u, drawer.Count, "No vertex is uploaded until a write happens");
        }

        /// <summary>
        /// Reading must copy the description rendering options
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithVertices_ShouldLoadDescriptionValues()
        {
            // Arrange && Act
            var drawer = await CreateDrawerAsync("geometry");

            // Assert
            Assert.IsTrue(drawer.BuffersReady, "The vertex buffer must be ready after the group creation");
            Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), drawer.TintColor, "The tint color must come from the description");
            Assert.AreEqual(2u, drawer.TextureIndex, "The texture index must come from the description");
            Assert.IsTrue(drawer.UseAnisotropic, "The anisotropic flag must come from the description");
        }

        /// <summary>
        /// A description without material must skip the material read
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_NullMaterial_ShouldSkipTheMaterial()
        {
            // Arrange
            var description = CreateDescription();
            description.Material = null;
            var drawer = new GeometryDrawer<VertexPositionColor>(scene, "no-material", "no-material");

            // Act
            await drawer.ReadAssets(description);
            game.BufferManager.CreateBuffers("no-material");

            // Assert
            Assert.IsTrue(drawer.BuffersReady, "The buffers must be ready without a material");
            Assert.IsNull(drawer.GetMaterial("default"), "A null material must stay unset");
            Assert.HasCount(1, drawer.GetMaterials(), "The single material slot must still be reported");
        }

        /// <summary>
        /// Description images must be requested and assigned to the material
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithImages_ShouldLoadTheMaterialTextures()
        {
            // Arrange
            var description = CreateDescription();
            description.Images = [("font", @"Resources\Font.png")];
            var drawer = new GeometryDrawer<VertexPositionColor>(scene, "textured", "textured");

            // Act
            await drawer.ReadAssets(description);
            game.BufferManager.CreateBuffers("textured");

            // Assert
            Assert.IsTrue(drawer.BuffersReady, "The buffers must be ready with images");
            Assert.IsNotNull(drawer.GetMaterial("default"), "The material with images must be built");
        }

        /// <summary>
        /// A write must upload the bag and a repeated write must be a no-op
        /// </summary>
        [TestMethod()]
        public async Task WriteDataInBuffer_ShouldUploadBag()
        {
            // Arrange (the helper uploads the bag, retrying under transient GPU device pressure)
            var drawer = await CreateDrawerWithUploadAsync("write");

            // Assert
            Assert.AreEqual(2u, drawer.Count, "Both initial vertices must be uploaded");
            Assert.IsFalse(drawer.IsWriteError, "A successful write must keep the component clean");

            // Act
            drawer.WriteDataInBuffer();

            // Assert
            Assert.AreEqual(2u, drawer.Count, "A write without bag changes must be a no-op");
        }

        /// <summary>
        /// SetPrimitives must replace the bag and an empty set must be ignored
        /// </summary>
        [TestMethod()]
        public async Task SetPrimitives_ShouldReplaceBag()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("set");
            drawer.WriteDataInBuffer();

            // Act
            drawer.SetPrimitives(Vertex(5));
            drawer.WriteDataInBuffer();

            // Assert
            Assert.AreEqual(1u, drawer.Count, "SetPrimitives must replace the whole bag");

            // Act
            drawer.SetPrimitives([]);
            drawer.WriteDataInBuffer();

            // Assert
            Assert.AreEqual(1u, drawer.Count, "An empty set must not mark the bag as changed");
        }

        /// <summary>
        /// AddPrimitives must append to the bag and an empty add must be ignored
        /// </summary>
        [TestMethod()]
        public async Task AddPrimitives_ShouldAppendBag()
        {
            // Arrange
            //The buffer is reserved with the capacity count, so the drawer is read without
            //initial vertices to keep room for the appended primitives
            var drawer = await CreateDrawerAsync("add", withVertices: false);

            // Act
            drawer.AddPrimitives(Vertex(0));
            drawer.AddPrimitives(Vertex(1));
            drawer.WriteDataInBuffer();

            // Assert
            Assert.AreEqual(2u, drawer.Count, "AddPrimitives must append to the bag");
            Assert.IsFalse(drawer.IsWriteError, "The appended bag must upload cleanly");

            // Act
            drawer.AddPrimitives([]);
            drawer.WriteDataInBuffer();

            // Assert
            Assert.AreEqual(2u, drawer.Count, "An empty add must be ignored");
        }

        /// <summary>
        /// A write beyond the reserved buffer capacity must mark the write error
        /// </summary>
        [TestMethod()]
        public async Task WriteDataInBuffer_Overflow_ShouldMarkWriteError()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("overflow");
            drawer.WriteDataInBuffer();

            // Act
            drawer.AddPrimitives(Vertex(2));
            drawer.WriteDataInBuffer();

            // Assert
            Assert.IsTrue(drawer.IsWriteError, "An oversized write must mark the write error");
            Assert.AreEqual(2u, drawer.Count, "A failed write must keep the previous count");
        }

        /// <summary>
        /// Clear must empty the bag and the uploaded count
        /// </summary>
        [TestMethod()]
        public async Task Clear_ShouldEmptyBag()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("clear");
            drawer.WriteDataInBuffer();

            // Act
            drawer.Clear();
            drawer.WriteDataInBuffer();

            // Assert
            Assert.AreEqual(0u, drawer.Count, "Clear must empty the bag and the uploaded count");
            Assert.IsFalse(drawer.IsWriteError, "The empty upload must not leave a write error");
        }

        /// <summary>
        /// A null manipulator must be discarded and a valid one must replace the current
        /// </summary>
        [TestMethod()]
        public void SetManipulator_ShouldKeepPreviousOnNull()
        {
            // Arrange
            var drawer = new GeometryDrawer<VertexPositionColor>(scene, "geometry", "geometry");
            var original = drawer.Manipulator;
            var replacement = new Manipulator3D();

            // Act
            drawer.SetManipulator(null);

            // Assert
            Assert.AreSame(original, drawer.Manipulator, "A null manipulator must be discarded");

            // Act
            drawer.SetManipulator(replacement);

            // Assert
            Assert.AreSame(replacement, drawer.Manipulator, "A valid manipulator must replace the current one");
        }

        /// <summary>
        /// Drawing without buffers must be skipped
        /// </summary>
        [TestMethod()]
        public void Draw_WithoutBuffers_ShouldReturnFalse()
        {
            // Arrange
            var drawer = new GeometryDrawer<VertexPositionColor>(scene, "geometry", "geometry");

            // Act && Assert
            Assert.IsFalse(drawer.Draw(CreateContext()), "A drawer without buffers must not draw");
        }

        /// <summary>
        /// Drawing without uploaded vertices must be skipped
        /// </summary>
        [TestMethod()]
        public async Task Draw_WithoutData_ShouldReturnFalse()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("empty-draw", withVertices: false);

            // Act && Assert
            Assert.IsFalse(drawer.Draw(CreateContext()), "A drawer without uploaded vertices must not draw");
        }

        /// <summary>
        /// Drawing in a stage without the opaque flag must be rejected
        /// </summary>
        [TestMethod()]
        public async Task Draw_ShouldRejectStageWithoutOpaqueFlag()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("invalid-stage");
            drawer.WriteDataInBuffer();

            // Act && Assert
            Assert.IsFalse(drawer.Draw(CreateContext(DrawerModes.None)), "A stage without the opaque flag must be rejected");
        }

        /// <summary>
        /// An invisible drawer must not draw
        /// </summary>
        [TestMethod()]
        public async Task Draw_ShouldSkipInvisible()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("invisible");
            drawer.WriteDataInBuffer();
            drawer.Visible = false;

            // Act && Assert
            Assert.IsFalse(drawer.Draw(CreateContext()), "An invisible drawer must not draw");
        }

        /// <summary>
        /// A visible drawer with uploaded vertices must draw in the opaque forward stage
        /// </summary>
        [TestMethod()]
        public async Task Draw_ShouldDrawWithUploadedVertices()
        {
            // Arrange
            var drawer = await CreateDrawerWithUploadAsync("draw-ok");

            // Act
            var drawn = drawer.Draw(CreateContext());

            // Assert
            Assert.IsTrue(drawn, "The opaque stage must draw the uploaded vertices");
            Assert.IsFalse(drawer.IsWriteError, "A successful draw must keep the component clean");
        }

        /// <summary>
        /// Casting shadows without a shadow map must be skipped
        /// </summary>
        [TestMethod()]
        public async Task DrawShadows_WithoutShadowMap_ShouldReturnFalse()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("shadows");
            drawer.WriteDataInBuffer();

            // Act && Assert
            Assert.IsFalse(drawer.DrawShadows(new DrawContextShadows()), "A drawer without shadow map must not cast");
        }

        /// <summary>
        /// Casting shadows without ready buffers must be skipped
        /// </summary>
        [TestMethod()]
        public void DrawShadows_WithoutBuffers_ShouldReturnFalse()
        {
            // Arrange
            var drawer = new GeometryDrawer<VertexPositionColor>(scene, "shadow-no-buffers", "shadow-no-buffers");

            // Act && Assert
            Assert.IsFalse(drawer.DrawShadows(new DrawContextShadows()), "A drawer without buffers must not cast");
        }

        /// <summary>
        /// Casting shadows without uploaded vertices must be skipped
        /// </summary>
        [TestMethod()]
        public async Task DrawShadows_WithoutData_ShouldReturnFalse()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("shadow-no-data", withVertices: false);

            // Act && Assert
            Assert.IsFalse(drawer.DrawShadows(new DrawContextShadows()), "A drawer without uploaded vertices must not cast");
        }

        /// <summary>
        /// An invisible drawer must not cast shadows
        /// </summary>
        [TestMethod()]
        public async Task DrawShadows_Invisible_ShouldReturnFalse()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("shadow-invisible");
            drawer.WriteDataInBuffer();
            drawer.Visible = false;

            // Act && Assert
            Assert.IsFalse(drawer.DrawShadows(new DrawContextShadows()), "An invisible drawer must not cast");
        }

        /// <summary>
        /// A visible drawer with a shadow map must draw its shadow casters
        /// </summary>
        [TestMethod()]
        public async Task DrawShadows_WithAShadowMap_ShouldDraw()
        {
            // Arrange
            using var shadowMap = new ShadowMapSpot(scene, "geometry spot", 256, 256, 2);
            shadowMap.LightSource = new Mock<ISceneLight>().Object;
            var drawer = await CreateDrawerWithUploadAsync("shadow-draw");

            // Act
            var drawn = drawer.DrawShadows(new DrawContextShadows
            {
                Camera = scene.Camera,
                ShadowMap = shadowMap,
                PassContext = new PassContext { DeviceContext = new Mock<IEngineDeviceContext>().Object },
            });

            // Assert
            Assert.IsTrue(drawn, "The drawer must draw its shadows with a shadow map");
        }

        /// <summary>
        /// The drawer must expose and replace its single default material
        /// </summary>
        [TestMethod()]
        public async Task Materials_ShouldExposeAndReplace()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("materials");
            var replacement = new Mock<IMeshMaterial>().Object;

            // Assert
            Assert.AreSequenceEqual(["default"], drawer.GetMaterialNames(), "The default material name must be reported");
            Assert.HasCount(1, drawer.GetMaterials(), "The default material must be reported");
            Assert.IsNotNull(drawer.GetMaterial("default"), "The default material must exist");

            // Act
            var replaced = drawer.ReplaceMaterial("default", replacement);

            // Assert
            Assert.IsTrue(replaced, "The replacement must be accepted");
            Assert.AreSame(replacement, drawer.GetMaterial("default"), "The replaced material must be reported");
        }

        /// <summary>
        /// Disposing must be safe and repeatable after a full read
        /// </summary>
        [TestMethod()]
        public async Task Dispose_ShouldBeSafeAfterReadAssets()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("disposed");
            drawer.WriteDataInBuffer();

            // Act
            drawer.Dispose();
            drawer.Dispose();

            // Assert
            Assert.AreEqual(2u, drawer.Count, "Disposing a read drawer must be safe and repeatable");
        }
    }
}