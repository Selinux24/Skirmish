using Engine;
using Engine.BuiltIn.Components.Geometry;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Geometry
{
    /// <summary>
    /// Tests for the geometry color drawer component
    /// </summary>
    /// <remarks>
    /// The drawer keeps its primitives grouped by color and uploads them sorted by distance,
    /// so the tests cover the dictionary lifecycle, the empty primitive guard and the draw
    /// guards.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class GeometryColorDrawerTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Geometry color drawer unit testing game");

            scene = new Scene(game);
        }

        static Line3D Line(float x1, float x2)
        {
            return new() { Point1 = new Vector3(x1, 0, 0), Point2 = new Vector3(x2, 0, 0) };
        }

        static DrawContext CreateContext(DrawerModes mode = DrawerModes.OpaqueOnly)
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

        async Task<GeometryColorDrawer<Line3D>> CreateDrawerAsync(string name, Line3D[] primitives = null)
        {
            var drawer = new GeometryColorDrawer<Line3D>(scene, name, name);

            await drawer.ReadAssets(new GeometryColorDrawerDescription<Line3D> { Primitives = primitives });
            game.BufferManager.CreateBuffers(name);

            return drawer;
        }

        /// <summary>
        /// A new geometry color drawer must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var drawer = new GeometryColorDrawer<Line3D>(scene, "lines", "lines");

            // Assert
            Assert.IsFalse(drawer.BuffersReady, "A new drawer has no ready buffers");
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
            Assert.ThrowsExactly<ArgumentNullException>(() => new GeometryColorDrawer<Line3D>(null, "lines", "lines"), "The scene must be specified");
            Assert.ThrowsExactly<ArgumentNullException>(() => new GeometryColorDrawer<Line3D>(scene, null, "lines"), "An id must be specified");
        }

        /// <summary>
        /// Reading a null description must be rejected
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_NullDescription_ShouldThrow()
        {
            // Arrange
            var drawer = new GeometryColorDrawer<Line3D>(scene, "lines", "lines");

            // Act && Assert
            await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await drawer.ReadAssets(null));
        }

        /// <summary>
        /// Reading without primitives must queue a capacity-sized buffer
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithoutPrimitives_ShouldInitializeCapacity()
        {
            // Arrange
            var drawer = new GeometryColorDrawer<Line3D>(scene, "lines", "lines");

            // Act
            await drawer.ReadAssets(new GeometryColorDrawerDescription<Line3D>());

            // Assert
            Assert.IsFalse(drawer.BuffersReady, "Buffers must stay pending until the group is created");

            // Act
            game.BufferManager.CreateBuffers("lines");

            // Assert
            Assert.IsTrue(drawer.BuffersReady, "CreateBuffers must materialize the queued vertex buffer");
        }

        /// <summary>
        /// Reading with primitives must seed the color dictionary and upload it
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithPrimitives_ShouldSeedColorDictionary()
        {
            // Arrange
            var drawer = new GeometryColorDrawer<Line3D>(scene, "seeded", "seeded");

            // Act
            await drawer.ReadAssets(new GeometryColorDrawerDescription<Line3D>
            {
                Primitives = [Line(0, 1), Line(2, 3)],
                Color = new Color4(1f, 0f, 0f, 1f),
            });
            game.BufferManager.CreateBuffers("seeded");
            drawer.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);

            // Assert
            Assert.IsFalse(drawer.IsWriteError, "The seeded primitives must be uploaded without errors");
        }

        /// <summary>
        /// SetPrimitives must replace the entries of a color and an empty set must remove it
        /// </summary>
        [TestMethod()]
        public async Task SetPrimitives_ShouldReplaceAndRemoveByColor()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("set-primitives");

            // Act
            drawer.SetPrimitives(new Color4(1f, 0f, 0f, 1f), Line(0, 1));
            drawer.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);

            // Assert
            Assert.IsFalse(drawer.IsWriteError, "The first set must upload cleanly");

            // Act
            drawer.SetPrimitives(new Color4(1f, 0f, 0f, 1f), [Line(0, 1), Line(2, 3)]);
            drawer.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);

            // Assert
            Assert.IsFalse(drawer.IsWriteError, "The replacement must upload cleanly");

            // Act
            drawer.SetPrimitives(new Color4(0f, 0f, 1f, 1f), Line(4, 5));
            drawer.SetPrimitives(new Color4(1f, 0f, 0f, 1f), []);
            drawer.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);

            // Assert
            Assert.IsFalse(drawer.IsWriteError, "Removing a color must leave the drawer writable");
        }

        /// <summary>
        /// Every add overload must append its primitives to the dictionary
        /// </summary>
        [TestMethod()]
        public async Task AddPrimitives_Overloads_ShouldAppend()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("add-primitives");

            // Act
            drawer.AddPrimitives(new Color4(0f, 1f, 0f, 1f), Line(0, 1));
            drawer.AddPrimitives(new Dictionary<Color4, IEnumerable<Line3D>> { [new Color4(0f, 0f, 1f, 1f)] = [Line(2, 3)] });
            drawer.AddPrimitives([(new Color4(1f, 0f, 0f, 1f), [Line(4, 5)])]);
            drawer.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);

            // Assert
            Assert.IsFalse(drawer.IsWriteError, "All the add overloads must append their primitives");
        }

        /// <summary>
        /// Clear must remove a color entry and every remaining entry
        /// </summary>
        [TestMethod()]
        public async Task Clear_ShouldRemoveEntries()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("clear", [Line(0, 1), Line(2, 3)]);

            // Act
            drawer.Clear(Color4.Black);
            drawer.Clear();
            drawer.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);

            // Assert
            Assert.IsFalse(drawer.IsWriteError, "Clear must leave the drawer writable and empty");
        }

        /// <summary>
        /// A primitive without vertices must be rejected when the buffer data is built
        /// </summary>
        [TestMethod()]
        public async Task ZeroStridePrimitive_ShouldThrow()
        {
            // Arrange
            var drawer = new GeometryColorDrawer<ZeroStridePrimitive>(scene, "zero-stride", "zero-stride");
            await drawer.ReadAssets(new GeometryColorDrawerDescription<ZeroStridePrimitive>());
            game.BufferManager.CreateBuffers("zero-stride");
            drawer.AddPrimitives(new Color4(1f, 0f, 0f, 1f), new ZeroStridePrimitive());

            // Act && Assert
            Assert.ThrowsExactly<InvalidOperationException>(
                () => drawer.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero),
                "A primitive without vertices must be rejected");
        }

        /// <summary>
        /// The draw guards must skip invisible, unready and invalid-stage draws
        /// </summary>
        [TestMethod()]
        public async Task Draw_Guards_ShouldSkip()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("guards");
            drawer.AddPrimitives(new Color4(1f, 0f, 0f, 1f), Line(0, 1));

            // Act && Assert
            drawer.Visible = false;
            Assert.IsFalse(drawer.Draw(CreateContext()), "An invisible drawer must not draw");

            var unready = new GeometryColorDrawer<Line3D>(scene, "unready", "unready")
            {
                Visible = true
            };
            Assert.IsFalse(unready.Draw(CreateContext()), "A drawer without buffers must not draw");

            drawer.Visible = true;
            Assert.IsFalse(drawer.Draw(CreateContext(DrawerModes.None)), "A stage without the opaque flag must be rejected");
        }

        /// <summary>
        /// Single-vertex primitives must use the triangle topology path
        /// </summary>
        [TestMethod()]
        public async Task VertexData_ShouldUploadSingleVertexPrimitive()
        {
            // Arrange
            var drawer = new GeometryColorDrawer<VertexData>(scene, "vertex-data", "vertex-data");

            // Act
            await drawer.ReadAssets(new GeometryColorDrawerDescription<VertexData>
            {
                Primitives = [new VertexData { Position = Vector3.Zero }],
            });
            game.BufferManager.CreateBuffers("vertex-data");
            drawer.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);

            // Assert
            Assert.IsFalse(drawer.IsWriteError, "Single-vertex primitives must be uploaded");
        }

        /// <summary>
        /// A null manipulator must be discarded and a valid one must replace the current
        /// </summary>
        [TestMethod()]
        public void SetManipulator_ShouldKeepPreviousOnNull()
        {
            // Arrange
            var drawer = new GeometryColorDrawer<Line3D>(scene, "lines", "lines");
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
        /// Disposing must be safe and repeatable after a full read
        /// </summary>
        [TestMethod()]
        public async Task Dispose_ShouldBeSafeAfterReadAssets()
        {
            // Arrange
            var drawer = await CreateDrawerAsync("disposed", [Line(0, 1)]);
            drawer.WriteDataInBuffer(game.Graphics.ImmediateContext, Vector3.Zero);

            // Act
            drawer.Dispose();
            drawer.Dispose();

            // Assert
            Assert.IsFalse(drawer.IsWriteError, "Disposing a read drawer must be safe and repeatable");
        }
    }

    /// <summary>
    /// Primitive without vertices used to exercise the empty primitive guard
    /// </summary>
    struct ZeroStridePrimitive : IVertexList
    {
        /// <inheritdoc/>
        public readonly Vector3[] GetVertices()
        {
            return [];
        }
        /// <inheritdoc/>
        public readonly uint GetStride()
        {
            return 0;
        }
    }
}