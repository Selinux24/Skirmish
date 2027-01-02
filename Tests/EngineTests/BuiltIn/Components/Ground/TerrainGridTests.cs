using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Common;
using Engine.Mathematics;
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
    /// Tests for the terrain map grid
    /// </summary>
    /// <remarks>
    /// The grid only queues buffer requests into the buffer manager, so a real game instance is used to
    /// allocate them and the drawing paths are exercised with a mocked drawer to avoid needing a device.
    /// Node mapping runs in a queued task, so the tests that need mapped nodes drive the private mapping
    /// method synchronously and only the queued update path is awaited with a bounded spin wait: the game
    /// form installs a windows synchronization context on the test thread, whose continuations are only
    /// delivered by a message loop that the test host never runs.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class TerrainGridTests
    {
        const int MappingTimeoutMs = 3000;
        const int CreateTimeoutMs = 30_000;

        static Game game;

        public TestContext TestContext { get; set; }

        [TestInitialize()]
        public void Setup()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused
            game ??= new Game("TerrainGrid unit testing game");
        }

        /// <summary>
        /// Builds a ramped map of the given cell count and cell size
        /// </summary>
        /// <remarks>
        /// The map must be wide enough to subdivide the drawing quad tree, otherwise the node
        /// neighbors used to build the lower level of detail chains do not exist
        /// </remarks>
        static VertexData[] BuildMap(int cells, float cellSize)
        {
            var vertices = new VertexData[cells * cells];

            for (int depth = 0; depth < cells; depth++)
            {
                for (int width = 0; width < cells; width++)
                {
                    vertices[depth * cells + width] = new VertexData
                    {
                        Position = new Vector3(depth * cellSize, (depth + width) * 0.5f, width * cellSize),
                        Normal = Vector3.UnitY,
                    };
                }
            }

            return vertices;
        }

        /// <summary>
        /// Creates a grid for the specified map
        /// </summary>
        /// <remarks>
        /// The creation runs on a thread pool item, where no synchronization context is captured, and the
        /// test thread only blocks on it with a bounded wait: awaiting it on the test thread would post the
        /// grid continuations to the windows context installed by the game form, and nothing pumps it here
        /// </remarks>
        TerrainGrid CreateGrid(int cells = 33, float cellSize = 1, int trianglesPerNode = 2)
        {
            var createTask = Task.Run(() => TerrainGrid.Create(
                game,
                "terrain-grid",
                BuildMap(cells, cellSize), trianglesPerNode,
                TestContext.CancellationToken));

            if (!createTask.Wait(CreateTimeoutMs, TestContext.CancellationToken))
            {
                Assert.Fail($"TerrainGrid.Create did not complete within {CreateTimeoutMs}ms");
            }

            return createTask.GetAwaiter().GetResult();
        }

        /// <summary>
        /// Gets the center of the default map
        /// </summary>
        static Vector3 MapCenter(int cells = 33, float cellSize = 1)
        {
            var span = (cells - 1) * cellSize;

            return new Vector3(span * 0.5f, span * 0.25f, span * 0.5f);
        }

        /// <summary>
        /// Creates a drawing context for the specified camera
        /// </summary>
        static DrawContext CreateContext(Camera camera)
        {
            return new DrawContext
            {
                Camera = camera,
                PassContext = new PassContext(),
            };
        }
        /// <summary>
        /// Creates a shadow drawing context for the specified camera
        /// </summary>
        static DrawContextShadows CreateShadowsContext(Camera camera)
        {
            return new DrawContextShadows
            {
                Camera = camera,
                PassContext = new PassContext(),
            };
        }
        /// <summary>
        /// Creates an orthographic camera looking at the map center
        /// </summary>
        static Camera CreateCamera()
        {
            var interest = MapCenter();
            var camera = Camera.CreateOrtho(interest + new Vector3(0, -50, 0), interest, 400, 400);

            camera.Update(game.GameTime);

            return camera;
        }

        /// <summary>
        /// Runs the queued mapping and waits for the full node to be assigned
        /// </summary>
        static bool WaitForMapping(Func<bool> mapping)
        {
            return SpinWait.SpinUntil(mapping, MappingTimeoutMs);
        }

        /// <summary>
        /// Maps the grid nodes without queueing the update task
        /// </summary>
        /// <remarks>
        /// The queued update cannot be awaited because the grid does not expose its task, so the tests
        /// assert the mapping results by running the mapping synchronously
        /// </remarks>
        static void MapNodes(TerrainGrid grid, Vector3 eyePosition)
        {
            var map = typeof(TerrainGrid).GetMethod("UpdateNodes", BindingFlags.Instance | BindingFlags.NonPublic);

            map.Invoke(grid, [eyePosition]);
        }

        /// <summary>
        /// A new grid must expose the documented level of detail collections
        /// </summary>
        [TestMethod()]
        public void Create_ShouldPopulateNodeCollections()
        {
            // Act
            using var grid = CreateGrid();

            // Assert
            Assert.HasCount(9, grid.NodesHigh, "The high resolution collection must hold nine nodes");
            Assert.HasCount(16, grid.NodesMedium, "The medium resolution collection must hold sixteen nodes");
            Assert.HasCount(24, grid.NodesLow, "The low resolution collection must hold twenty four nodes");
            Assert.HasCount(32, grid.NodesMinimum, "The minimum resolution collection must hold thirty two nodes");

            foreach (var node in grid.NodesHigh)
            {
                Assert.IsNotNull(node, "Every level of detail slot must be created");
                Assert.IsNull(node.Node, "A created grid must not map any quad-tree node yet");
                Assert.IsNull(node.IBDesc, "A created grid must not assign any index buffer yet");
            }
        }

        /// <summary>
        /// Updating the grid must map the closest quad-tree node into the level of detail nodes
        /// </summary>
        [TestMethod()]
        public void Update_ShouldMapNodesFromQuadTree()
        {
            // Arrange
            using var grid = CreateGrid();

            // Act
            //Wait for the whole mapping chain: UpdateNodes assigns High, Medium, Low and
            //Minimum levels in order, so only the last node guarantees every asserted level
            //has already been mapped by the background task
            Assert.IsTrue(WaitForMapping(() =>
            {
                grid.Update(MapCenter(), TestContext.CancellationToken);
                return grid.NodesHigh[8].Node != null
                    && grid.NodesMedium[0].Node != null
                    && grid.NodesLow[0].Node != null
                    && grid.NodesMinimum[31].Node != null;
            }), "The queued mapping must assign the full node");

            // Assert
            Assert.IsNotNull(grid.NodesHigh[8].Node, "The full node must be mapped to the closest quad-tree node");
            Assert.IsNotNull(grid.NodesHigh[8].VBDesc, "The mapped node must get the vertex buffer of its quad-tree node");
            Assert.IsNotNull(grid.NodesHigh[8].IBDesc, "The mapped node must get the index buffer of its shape");
            Assert.IsFalse(grid.NodesHigh[8].IBDesc.Ready, "Index buffers are only ready once the device processes them");

            foreach (var node in grid.NodesHigh)
            {
                Assert.IsNotNull(node.Node, "Every high resolution shape must map a quad-tree node");
            }

            Assert.IsNotNull(grid.NodesMedium[0].Node, "The medium resolution nodes must be derived from the high resolution ones");
            Assert.IsNotNull(grid.NodesLow[0].Node, "The low resolution nodes must be derived from the medium resolution ones");
            Assert.IsNotNull(grid.NodesMinimum[31].Node, "The minimum resolution nodes must be derived from the low resolution ones");
        }

        /// <summary>
        /// Updating with the eye inside the same node must keep the mapped nodes
        /// </summary>
        [TestMethod()]
        public void Update_ShouldKeepNodesWhileTheEyeStaysInTheSameNode()
        {
            // Arrange
            using var grid = CreateGrid();
            MapNodes(grid, MapCenter());

            var mappedNode = grid.NodesHigh[8].Node;
            var mappedBuffer = grid.NodesHigh[8].VBDesc;

            // Act
            grid.Update(mappedNode.BoundingBox.Center, TestContext.CancellationToken);

            // Assert
            Assert.AreSame(mappedNode, grid.NodesHigh[8].Node, "Staying in the same node must not remap the grid");
            Assert.AreSame(mappedBuffer, grid.NodesHigh[8].VBDesc, "Staying in the same node must not reassign the vertex buffer");
        }

        /// <summary>
        /// Drawing without mapped nodes must not draw anything
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldNotDrawWithoutMappedNodes()
        {
            // Arrange
            using var grid = CreateGrid();
            var drawer = new Mock<IDrawer>();

            // Act
            var drawn = grid.Draw(CreateContext(CreateCamera()), drawer.Object);

            // Assert
            Assert.IsFalse(drawn, "A grid without mapped nodes must report nothing drawn");
            drawer.Verify(d => d.Draw(It.IsAny<IEngineDeviceContext>(), It.IsAny<DrawOptions>()), Times.Never);
        }

        /// <summary>
        /// Drawing shadows without mapped nodes must not draw anything
        /// </summary>
        [TestMethod()]
        public void DrawShadows_ShouldNotDrawWithoutMappedNodes()
        {
            // Arrange
            using var grid = CreateGrid();
            var drawer = new Mock<IDrawer>();

            // Act
            var drawn = grid.DrawShadows(CreateShadowsContext(CreateCamera()), drawer.Object);

            // Assert
            Assert.IsFalse(drawn, "A grid without mapped nodes must report nothing drawn");
            drawer.Verify(d => d.Draw(It.IsAny<IEngineDeviceContext>(), It.IsAny<DrawOptions>()), Times.Never);
        }

        /// <summary>
        /// Mapped nodes must be skipped while their index buffers are not created by the device
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipNodesWithoutReadyBuffers()
        {
            // Arrange
            using var grid = CreateGrid();
            MapNodes(grid, MapCenter());

            var drawer = new Mock<IDrawer>();
            drawer.Setup(d => d.Draw(It.IsAny<IEngineDeviceContext>(), It.IsAny<DrawOptions>())).Returns(true);

            // Act
            var drawn = grid.Draw(CreateContext(CreateCamera()), drawer.Object);

            // Assert
            Assert.IsNotNull(grid.NodesHigh[8].Node, "The nodes must be mapped before drawing");
            Assert.IsFalse(drawn, "Nodes without an index buffer must not be drawn");
            drawer.Verify(d => d.Draw(It.IsAny<IEngineDeviceContext>(), It.IsAny<DrawOptions>()), Times.Never);
        }

        /// <summary>
        /// Disposing the grid must release its nodes
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldReleaseNodes()
        {
            // Arrange
            var grid = CreateGrid();

            // Act
            grid.Dispose();

            // Assert
            Assert.IsNull(grid.NodesHigh, "Disposing must release the high resolution nodes");
            Assert.IsNull(grid.NodesMedium, "Disposing must release the medium resolution nodes");
            Assert.IsNull(grid.NodesLow, "Disposing must release the low resolution nodes");
            Assert.IsNull(grid.NodesMinimum, "Disposing must release the minimum resolution nodes");
        }
    }
}