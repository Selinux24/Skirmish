using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Content;
using Engine.Content.Persistence;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EngineTests
{
    /// <summary>
    /// Tests for the cancellation token threading across the engine asynchronous work
    /// </summary>
    /// <remarks>
    /// Every background entry point must accept a token so a disposed owner (game or scene) abandons the
    /// pending work instead of touching engine resources that were already released. The tokens used here
    /// are pre-cancelled, so none of these tests reaches the graphics device.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class CancellationTokenThreadingTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        static VertexData[] SampleVertices(int count = 2)
        {
            var vertices = new VertexData[count];

            for (int i = 0; i < count; i++)
            {
                vertices[i] = new VertexData { Position = new Vector3(i, i, i), VertexIndex = i };
            }

            return vertices;
        }

        /// <summary>
        /// The plain vertex conversions must be cancellable
        /// </summary>
        [TestMethod()]
        [Timeout(30000, CooperativeCancellation = true)]
        public async Task VertexConvert_WithCancelledToken_ShouldThrow()
        {
            using var source = new CancellationTokenSource();
            source.Cancel();
            var vertices = SampleVertices();

            await Assert.ThrowsAsync<OperationCanceledException>(() => VertexPosition.Convert(vertices, source.Token));
            await Assert.ThrowsAsync<OperationCanceledException>(() => VertexPositionNormalTexture.Convert(vertices, source.Token));
            await Assert.ThrowsAsync<OperationCanceledException>(() => VertexTerrain.Convert(vertices, source.Token));
            await Assert.ThrowsAsync<OperationCanceledException>(() =>
                VertexSkinnedPosition.Convert(vertices, [new Weight { VertexIndex = 0, Joint = "root", WeightValue = 1f }], ["root"], source.Token));
        }

        /// <summary>
        /// Calling the conversions without a token must keep the previous behaviour
        /// </summary>
        [TestMethod()]
        [Timeout(30000, CooperativeCancellation = true)]
        public async Task VertexConvert_WithoutToken_ShouldConvert()
        {
            var vertices = SampleVertices();

            var positions = await VertexPosition.Convert(vertices, TestContext.CancellationToken);
            var terrain = await VertexTerrain.Convert(vertices, TestContext.CancellationToken);
            var skinned = await VertexSkinnedPosition.Convert(vertices, [new Weight { VertexIndex = 0, Joint = "root", WeightValue = 1f }], ["root"], TestContext.CancellationToken);

            Assert.HasCount(2, positions);
            Assert.HasCount(2, terrain);
            Assert.HasCount(2, skinned);
            Assert.AreEqual(new Vector3(1f, 1f, 1f), positions[1].Position, "The position must round trip");
            Assert.AreEqual(1f, skinned[0].Weight1, 1e-4f, "The weight of the first vertex must be applied");
        }

        /// <summary>
        /// The height map geometry build must be cancellable
        /// </summary>
        [TestMethod()]
        [Timeout(30000, CooperativeCancellation = true)]
        public async Task HeightMap_BuildGeometry_WithCancelledToken_ShouldThrow()
        {
            using var source = new CancellationTokenSource();
            source.Cancel();

            using var map = HeightMap.FromDescription(new HeightmapDescription { Heightmap = new float[4, 4] });

            await Assert.ThrowsAsync<OperationCanceledException>(() =>
                map.BuildGeometry(2f, 5f, new Curve(), 1f, Vector2.Zero, source.Token));
        }

        /// <summary>
        /// The height map description must forward the token down to the geometry build
        /// </summary>
        [TestMethod()]
        [Timeout(30000, CooperativeCancellation = true)]
        public async Task HeightmapDescription_ReadContentData_WithCancelledToken_ShouldThrow()
        {
            using var source = new CancellationTokenSource();
            source.Cancel();

            var description = new HeightmapDescription { Heightmap = new float[4, 4] };

            await Assert.ThrowsAsync<OperationCanceledException>(() => description.ReadContentData(source.Token));
        }

        /// <summary>
        /// The content reading chain must return nothing as soon as the token is cancelled
        /// </summary>
        [TestMethod()]
        [Timeout(30000, CooperativeCancellation = true)]
        public async Task ContentReading_ShouldReturnNothingOnCancelledToken()
        {
            using var source = new CancellationTokenSource();
            source.Cancel();

            Assert.IsEmpty(await ContentDataFile.ReadContentData(string.Empty, "model.fbx", source.Token));
            Assert.IsEmpty(await ContentDataFile.ReadContentData(string.Empty, new ContentDataFile(), source.Token));
            Assert.IsEmpty(await new ContentDescription().ReadContentData(source.Token));
            Assert.IsEmpty(await new TestGroundDescription().ReadContentData(source.Token));
            Assert.IsNull((await new TestGroundDescription().ReadContentLibrary(source.Token)).GetContentDataByName("any"));
        }

        /// <summary>
        /// The drawing data read must abandon the load of a disposed owner
        /// </summary>
        /// <remarks>
        /// The content is read without a game, as reading the geometry of a plain content does not require
        /// the graphics device. The cancelled read must not populate any collection.
        /// </remarks>
        [TestMethod()]
        [Timeout(60000, CooperativeCancellation = true)]
        public async Task DrawingData_Read_WithCancelledToken_ShouldLoadNothing()
        {
            using var source = new CancellationTokenSource();
            source.Cancel();

            var drawingData = await DrawingData.Read(null, CreateGeometryContent(), new DrawingDataDescription(), source.Token);

            Assert.IsNull(drawingData.SkinningData, "The skinning data must not be read");
            Assert.IsEmpty(drawingData.GetMaterials(), "The materials must not be read");
            Assert.IsEmpty(drawingData.GetMeshesByName("default"), "The meshes must not be read");
            Assert.IsEmpty(drawingData.GetHullMesh(), "The hull mesh must not be read");
            Assert.IsEmpty(drawingData.GetLights(), "The lights must not be read");
            Assert.IsEmpty(drawingData.GetTriangles(), "The triangles must be empty");
        }

        /// <summary>
        /// The same content read without cancellation must be populated, proving the cancelled read above
        /// is not passing trivially
        /// </summary>
        [TestMethod()]
        [Timeout(60000, CooperativeCancellation = true)]
        public async Task DrawingData_Read_WithoutToken_ShouldLoadContent()
        {
            var drawingData = await DrawingData.Read(null, CreateGeometryContent(), new DrawingDataDescription(), TestContext.CancellationToken);

            Assert.HasCount(1, drawingData.GetMeshesByName("default"), "The geometry content must be read");
            Assert.IsNotEmpty(drawingData.GetTriangles(), "The box must provide triangles");
        }

        /// <summary>
        /// Builds the geometry content used by the drawing data test
        /// </summary>
        static ContentData CreateGeometryContent()
        {
            var descriptor = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.Zero, Vector3.One));
            var data = VertexData.FromDescriptor(descriptor);
            var subMesh = new SubMeshContent(Topology.TriangleList, "defaultMat", false, false, Matrix4x4.Identity);
            subMesh.SetVertices(data);

            var content = new ContentData();
            content.AddGeometryContent("default", new Dictionary<string, SubMeshContent> { ["cube"] = subMesh });

            return content;
        }

        /// <summary>
        /// The ground description is abstract, so a minimal concrete instance is used
        /// </summary>
        sealed class TestGroundDescription : GroundDescription
        {
        }
    }
}