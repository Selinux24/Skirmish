using Engine;
using Engine.BuiltIn.Components.Foliage;
using Engine.Collections;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Foliage
{
    /// <summary>
    /// Tests for the foliage patch
    /// </summary>
    /// <remarks>
    /// The patch population needs terrain picking, so a fake pickable ground drives the planting
    /// pipeline without geometry; the tests cover the construction, the planting with and without
    /// ground and with and without map, the data accessors, the sorting, the buffer attachment and
    /// the summary string.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FoliagePatchTests
    {
        static Game game;
        Scene scene;
        public TestContext TestContext { get; set; }

        [TestInitialize()]
        public void Setup()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            WindowsExtensions.Startup();

            //The game owns the buffer manager used by the foliage buffer, so it is built once per class and reused
            game ??= new Game("Foliage patch unit testing game");

            //The scene is fresh to keep each test isolated
            scene = new Scene(game);
        }

        /// <summary>
        /// A new patch must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange
            var node = new QuadTreeNode(null);

            // Act
            var patch = new FoliagePatch(node);

            // Assert
            Assert.IsGreaterThan(0, patch.Id, "The patch id must be positive");
            Assert.AreSame(node, patch.Node, "The node must be the one given to the constructor");
            Assert.AreEqual(-1, patch.Channel, "The channel must default to minus one");
            Assert.IsFalse(patch.Planted, "A new patch is not planted");
            Assert.IsFalse(patch.Planting, "A new patch is not planting");
            Assert.IsFalse(patch.HasData, "A new patch has no data");
            Assert.IsNull(patch.Buffer, "A new patch has no buffer");
            Assert.IsFalse(patch.ReadyForDrawing, "A new patch is not ready for drawing");
        }

        /// <summary>
        /// Every patch must receive a unique id
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldAssignUniqueIds()
        {
            // Act
            var first = new FoliagePatch(new QuadTreeNode(null));
            var second = new FoliagePatch(new QuadTreeNode(null));

            // Assert
            Assert.AreNotEqual(first.Id, second.Id, "Each patch must own a unique id");
        }

        /// <summary>
        /// A missing node must be rejected
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldThrowWithoutNode()
        {
            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new FoliagePatch(null), "A missing node must be rejected");
        }

        /// <summary>
        /// The data accessor must return an empty array without planted data
        /// </summary>
        [TestMethod()]
        public void GetData_ShouldBeEmptyWithoutData()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));

            // Act
            var data = patch.GetData();

            // Assert
            Assert.IsEmpty(data, "A patch without planting must return no data");
        }

        /// <summary>
        /// Sorting must be safe without planted data
        /// </summary>
        [TestMethod()]
        public void SortData_ShouldBeSafeWithoutData()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));

            // Act && Assert
            patch.SortData(Vector3.Zero, false);
            patch.SortData(Vector3.Zero, true);
            Assert.IsFalse(patch.HasData, "Sorting must not invent data");
        }

        /// <summary>
        /// Writing without a buffer must report success
        /// </summary>
        [TestMethod()]
        public void WriteData_ShouldSucceedWithoutBuffer()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));

            // Act
            var written = patch.WriteData(game.Graphics.ImmediateContext);

            // Assert
            Assert.IsTrue(written, "A patch without buffer reports success");
        }

        /// <summary>
        /// Attaching a buffer must clear it and skip the empty writes
        /// </summary>
        [TestMethod()]
        public void SetBuffer_ShouldClearAndSkipEmptyWrites()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));
            var buffer = new FoliageBuffer(game, "FoliagePatchTests buffer");

            try
            {
                // Act
                patch.SetBuffer(buffer);
                var written = patch.WriteData(game.Graphics.ImmediateContext);

                // Assert
                Assert.AreSame(buffer, patch.Buffer, "The buffer must round trip");
                Assert.IsFalse(buffer.Ready, "A fresh buffer is not ready until the data is written");
                Assert.IsTrue(written, "An empty write must report success");
                Assert.IsFalse(patch.ReadyForDrawing, "An unplanted patch is not ready for drawing");
            }
            finally
            {
                buffer.Dispose();
            }
        }

        /// <summary>
        /// The summary string must expose the patch state
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldSummarizeTheState()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));

            // Act
            var summary = patch.ToString();

            // Assert
            Assert.Contains("Channel_-1", summary, "The summary must expose the channel");
            Assert.Contains("Planted: False", summary, "The summary must expose the planted flag");
            Assert.Contains("HasData: False", summary, "The summary must expose the data flag");
        }

        /// <summary>
        /// Planting without a map must plant every point over the ground hits
        /// </summary>
        [TestMethod()]
        public async Task Plant_WithoutMap_ShouldPlantTheGroundHits()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));
            scene.Components.AddComponent(new FakeGround(
            [
                new Vector3(1f, 0f, 0f),
                new Vector3(2f, 0f, 0f),
                new Vector3(3f, 0f, 0f),
                new Vector3(4f, 0f, 0f),
            ]), SceneObjectUsages.Ground, 0);
            using var channel = CreateChannel(1, 0.01f);
            int callbacks = 0;

            // Act
            await RunPlanting(patch.Plant(scene, null, channel, GlobalBox, NodeBox, () => callbacks++, TestContext.CancellationToken));

            // Assert
            Assert.AreEqual(1, patch.Channel, "The channel must take the description index");
            Assert.IsFalse(patch.Planting, "The patch must stop planting when the task completes");
            Assert.IsTrue(patch.Planted, "The patch must be planted when the task completes");
            Assert.IsTrue(patch.HasData, "The ground hits must produce data");

            var data = patch.GetData();
            Assert.HasCount(FoliagePatch.MAX, data, "The data accessor must expose the full foliage array");

            //The planted billboards are copied to the front of the array, the rest keep the default zero position
            var planted = data.Where(b => b.Position != Vector3.Zero).ToList();
            Assert.HasCount(40, planted, "The density must produce forty planted points");
            foreach (var billboard in planted)
            {
                Assert.IsTrue(billboard.Size.X >= channel.MinSize.X && billboard.Size.X <= channel.MaxSize.X, "The billboard width must stay within the channel sizes");
                Assert.IsTrue(billboard.Size.Y >= channel.MinSize.Y && billboard.Size.Y <= channel.MaxSize.Y, "The billboard height must stay within the channel sizes");
            }

            Assert.AreEqual(1, callbacks, "The planted callback must run once");
        }

        /// <summary>
        /// Planting over a scene without ground must complete without data
        /// </summary>
        [TestMethod()]
        public async Task Plant_WithoutGround_ShouldPlantNoData()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));
            using var channel = CreateChannel(0, 0.01f);
            int callbacks = 0;

            // Act
            await RunPlanting(patch.Plant(scene, null, channel, GlobalBox, NodeBox, () => callbacks++, TestContext.CancellationToken));

            // Assert
            Assert.IsTrue(patch.Planted, "The planting must complete without ground");
            Assert.IsFalse(patch.HasData, "A scene without ground must plant nothing");
            Assert.IsEmpty(patch.GetData(), "A planting without ground must expose no data");
            Assert.AreEqual(1, callbacks, "The planted callback must run even without hits");
        }

        /// <summary>
        /// Planting with a full map channel must plant every point, even without a callback
        /// </summary>
        [TestMethod()]
        public async Task Plant_WithFullMap_ShouldPlantEveryPoint()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));
            using var map = CreateMap(255);
            using var channel = CreateChannel(0, 0.01f);
            scene.Components.AddComponent(new FakeGround([new Vector3(1f, 0f, 0f)]), SceneObjectUsages.Ground, 0);

            // Act
            await RunPlanting(patch.Plant(scene, map, channel, GlobalBox, NodeBox, null, TestContext.CancellationToken));

            // Assert
            Assert.IsTrue(patch.Planted, "A full map must plant every point");
            Assert.HasCount(40, patch.GetData().Where(b => b.Position != Vector3.Zero), "A full map channel must plant every ray point");
        }

        /// <summary>
        /// Planting with an empty map channel must skip every point
        /// </summary>
        [TestMethod()]
        public async Task Plant_WithEmptyMap_ShouldPlantNoPoints()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));
            using var map = CreateMap(0);
            using var channel = CreateChannel(0, 0.01f);
            scene.Components.AddComponent(new FakeGround([new Vector3(1f, 0f, 0f)]), SceneObjectUsages.Ground, 0);
            int callbacks = 0;

            // Act
            await RunPlanting(patch.Plant(scene, map, channel, GlobalBox, NodeBox, () => callbacks++, TestContext.CancellationToken));

            // Assert
            Assert.IsTrue(patch.Planted, "An empty map must still complete the planting");
            Assert.IsFalse(patch.HasData, "An empty map channel must skip every point");
            Assert.AreEqual(1, callbacks, "The planted callback must run after the empty planting");
        }

        /// <summary>
        /// Planting with a sampler ground must plant at the sampled surface heights without ray tests
        /// </summary>
        [TestMethod()]
        public async Task Plant_WithSamplerGround_ShouldPlantAtTheSampledHeights()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));
            scene.Components.AddComponent(new FakeSamplerGround(7.5f, 10f), SceneObjectUsages.Ground, 0);
            using var channel = CreateChannel(0, 0.01f);
            int callbacks = 0;

            // Act
            await RunPlanting(patch.Plant(scene, null, channel, GlobalBox, NodeBox, () => callbacks++, TestContext.CancellationToken));

            // Assert
            Assert.IsTrue(patch.Planted, "The sampler planting must complete");

            var planted = patch.GetData().Where(b => b.Position != Vector3.Zero).ToList();
            Assert.HasCount(40, planted, "The sampler must plant every density point inside the map");
            foreach (var billboard in planted)
            {
                Assert.AreEqual(7.5f, billboard.Position.Y, 1e-4f, "The planted billboards must land on the sampled surface height");
            }

            Assert.AreEqual(1, callbacks, "The planted callback must run once");
        }

        /// <summary>
        /// A sampler ground must take precedence over a pickable ground in the same scene
        /// </summary>
        [TestMethod()]
        public async Task Plant_WithSamplerAndPickableGround_ShouldPreferTheSampler()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));
            scene.Components.AddComponent(new FakeGround([new Vector3(1f, 0f, 0f)]), SceneObjectUsages.Ground, 0);
            scene.Components.AddComponent(new FakeSamplerGround(7.5f, 10f), SceneObjectUsages.Ground, 0);
            using var channel = CreateChannel(0, 0.01f);

            // Act
            await RunPlanting(patch.Plant(scene, null, channel, GlobalBox, NodeBox, null, TestContext.CancellationToken));

            // Assert
            var planted = patch.GetData().Where(b => b.Position != Vector3.Zero).ToList();
            Assert.HasCount(40, planted, "The sampler must plant every density point");
            foreach (var billboard in planted)
            {
                Assert.AreEqual(7.5f, billboard.Position.Y, 1e-4f, "The sampler heights must win over the pickable ground hits");
            }
        }

        /// <summary>
        /// An overlapping planting request must be skipped while the patch is planting
        /// </summary>
        [TestMethod()]
        public async Task Plant_WhilePlanting_ShouldBeSkipped()
        {
            // Arrange
            var patch = new PlantingFoliagePatch(new QuadTreeNode(null));
            patch.ForcePlanting(true);
            scene.Components.AddComponent(new FakeSamplerGround(7.5f, 10f), SceneObjectUsages.Ground, 0);
            using var channel = CreateChannel(0, 0.01f);
            int callbacks = 0;

            // Act
            await RunPlanting(patch.Plant(scene, null, channel, GlobalBox, NodeBox, () => callbacks++, TestContext.CancellationToken));

            // Assert
            Assert.AreEqual(0, callbacks, "A skipped planting must not run the callback");
            Assert.IsFalse(patch.Planted, "A skipped planting must not mark the patch as planted");
            Assert.IsFalse(patch.HasData, "A skipped planting must not produce data");
            Assert.IsTrue(patch.Planting, "A skipped planting must leave the planting flag untouched");
        }

        /// <summary>
        /// The data sorting must order the billboards by the eye distance
        /// </summary>
        [TestMethod()]
        public async Task SortData_ShouldOrderByTheEyeDistance()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));
            scene.Components.AddComponent(new FakeGround(
            [
                new Vector3(1f, 0f, 0f),
                new Vector3(2f, 0f, 0f),
                new Vector3(3f, 0f, 0f),
                new Vector3(4f, 0f, 0f),
            ]), SceneObjectUsages.Ground, 0);
            using var channel = CreateChannel(0, 0.01f);

            await RunPlanting(patch.Plant(scene, null, channel, GlobalBox, NodeBox, null, TestContext.CancellationToken));

            var eye = Vector3.Zero;

            // Act
            patch.SortData(eye, false);

            // Assert
            var data = patch.GetData();
            for (int i = 1; i < data.Length; i++)
            {
                Assert.IsLessThanOrEqualTo(Vector3.DistanceSquared(data[i].Position, eye), Vector3.DistanceSquared(data[i - 1].Position, eye), "The opaque sort must go from near to far");
            }

            // Act
            patch.SortData(eye, true);

            // Assert
            data = patch.GetData();
            for (int i = 1; i < data.Length; i++)
            {
                Assert.IsGreaterThanOrEqualTo(Vector3.DistanceSquared(data[i].Position, eye), Vector3.DistanceSquared(data[i - 1].Position, eye), "The transparent sort must go from far to near");
            }
        }

        /// <summary>
        /// Writing planted data must fill the buffer and make the patch ready for drawing
        /// </summary>
        [TestMethod()]
        public async Task WriteData_WithPlantedData_ShouldFillTheBuffer()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));
            scene.Components.AddComponent(new FakeGround([new Vector3(1f, 0f, 0f)]), SceneObjectUsages.Ground, 0);
            using var channel = CreateChannel(0, 0.01f);
            using var buffer = new FoliageBuffer(game, "FoliagePatchTests write buffer");
            await RunPlanting(patch.Plant(scene, null, channel, GlobalBox, NodeBox, null, TestContext.CancellationToken));

            try
            {
                // Act
                patch.SetBuffer(buffer);

                //The buffer descriptor is created on the main thread, so the pending creation must be processed before the write
                game.ProcessBufferCreation();
                var written = patch.WriteData(game.Graphics.ImmediateContext);

                // Assert
                Assert.IsTrue(written, "The planted data must write into the buffer");
                Assert.IsTrue(buffer.Ready, "The buffer must be ready after the planted write");
                Assert.IsTrue(patch.ReadyForDrawing, "A planted patch with a ready buffer must be ready for drawing");

                // Act
                buffer.Clear();

                // Assert
                Assert.IsFalse(patch.ReadyForDrawing, "A cleared buffer must drop the drawing readiness");
            }
            finally
            {
                buffer.Dispose();
            }
        }

        /// <summary>
        /// The planting timeout window
        /// </summary>
        const int PlantingTimeoutMs = 30_000;

        static readonly BoundingBox GlobalBox = new(new Vector3(-10f, -1f, -10f), new Vector3(10f, 1f, 10f));
        static readonly BoundingBox NodeBox = new(new Vector3(-5f, 0f, -5f), new Vector3(5f, 1f, 5f));

        /// <summary>
        /// Awaiting a planting task with a timeout guard against the thread pool scheduling
        /// </summary>
        static async Task RunPlanting(Task planting)
        {
            var completed = await Task.WhenAny(planting, Task.Delay(PlantingTimeoutMs));
            Assert.AreSame(planting, completed, $"The planting did not complete within {PlantingTimeoutMs}ms: the thread pool work items are not scheduled after the game creation");
            await planting;
        }

        /// <summary>
        /// Building a planting channel with the given index and density
        /// </summary>
        static FoliageMapChannel CreateChannel(int index, float density)
        {
            return new FoliageMapChannel
            {
                Index = index,
                Seed = 1234,
                Density = density,
                MinSize = new Vector2(1f, 1f),
                MaxSize = new Vector2(2f, 3f),
            };
        }

        /// <summary>
        /// Building a solid-color foliage map from an in-memory bitmap with the given channel value
        /// </summary>
        static FoliageMap CreateMap(byte channelValue)
        {
            const int width = 2;
            const int height = 2;
            const int headerSize = 54;
            int rowSize = (width * 3 + 3) / 4 * 4;
            var bytes = new byte[headerSize + rowSize * height];

            bytes[0] = (byte)'B';
            bytes[1] = (byte)'M';
            WriteInt32(bytes, 2, bytes.Length);
            WriteInt32(bytes, 10, headerSize);
            WriteInt32(bytes, 14, 40);
            WriteInt32(bytes, 18, width);
            WriteInt32(bytes, 22, height);
            bytes[26] = 1;
            WriteInt16(bytes, 28, 24);
            WriteInt32(bytes, 34, rowSize * height);

            for (int y = 0; y < height; y++)
            {
                //Bitmap rows are stored bottom up
                int row = headerSize + (height - 1 - y) * rowSize;

                for (int x = 0; x < width; x++)
                {
                    bytes[row + x * 3] = channelValue;
                    bytes[row + x * 3 + 1] = channelValue;
                    bytes[row + x * 3 + 2] = channelValue;
                }
            }

            return FoliageMap.FromStream(new MemoryStream(bytes));
        }

        static void WriteInt32(byte[] buffer, int index, int value)
        {
            buffer[index] = (byte)value;
            buffer[index + 1] = (byte)(value >> 8);
            buffer[index + 2] = (byte)(value >> 16);
            buffer[index + 3] = (byte)(value >> 24);
        }

        static void WriteInt16(byte[] buffer, int index, int value)
        {
            buffer[index] = (byte)value;
            buffer[index + 1] = (byte)(value >> 8);
        }

        /// <summary>
        /// Pickable ground scene object cycling through fixed picking positions
        /// </summary>
        sealed class FakeGround(Vector3[] positions) : ISceneObject, IRayPickable<Triangle>
        {
            int next = 0;

            /// <inheritdoc/>
            public string Id { get; } = "patch fake ground";
            /// <inheritdoc/>
            public string Name { get; set; } = "patch fake ground";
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

        /// <summary>
        /// Sampler ground scene object answering with a constant surface height inside the extent
        /// </summary>
        sealed class FakeSamplerGround(float height, float extent) : ISceneObject, IGroundSampler
        {
            /// <inheritdoc/>
            public string Id { get; } = "patch sampler ground";
            /// <inheritdoc/>
            public string Name { get; set; } = "patch sampler ground";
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
            public bool TryGetSurfaceHeight(in Vector3 p, out float y)
            {
                return TryGetSurfaceHeight(p.X, p.Z, out y);
            }
            /// <inheritdoc/>
            public bool TryGetSurfaceHeight(in Vector2 xz, out float y)
            {
                return TryGetSurfaceHeight(xz.X, xz.Y, out y);
            }
            /// <inheritdoc/>
            public bool TryGetSurfaceHeight(float x, float z, out float y)
            {
                y = height;

                return MathF.Abs(x) <= extent && MathF.Abs(z) <= extent;
            }
            /// <inheritdoc/>
            public bool TryGetSurfaceNormal(in Vector3 p, out Vector3 normal)
            {
                return TryGetSurfaceNormal(p.X, p.Z, out normal);
            }
            /// <inheritdoc/>
            public bool TryGetSurfaceNormal(in Vector2 xz, out Vector3 normal)
            {
                return TryGetSurfaceNormal(xz.X, xz.Y, out normal);
            }
            /// <inheritdoc/>
            public bool TryGetSurfaceNormal(float x, float z, out Vector3 normal)
            {
                normal = Vector3.UnitY;

                return TryGetSurfaceHeight(x, z, out _);
            }
        }

        /// <summary>
        /// Foliage patch exposing the planting flag to force the overlapping request state
        /// </summary>
        sealed class PlantingFoliagePatch(QuadTreeNode node) : FoliagePatch(node)
        {
            /// <summary>
            /// Forces the planting flag
            /// </summary>
            public void ForcePlanting(bool value)
            {
                Planting = value;
            }
        }
    }
}