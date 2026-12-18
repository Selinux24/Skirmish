using Engine;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace EngineTests.Content
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SubMeshContentTests
    {
        public TestContext TestContext { get; set; }

        static BoundingBox cubeBig;
        static BoundingBox cubeMedium;
        static BoundingBox cubeSmall;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            Vector3 vBig = Vector3.One * 2f;
            Vector3 vMedium = Vector3.One;
            Vector3 vSmall = Vector3.One * 0.5f;

            cubeBig = new BoundingBox(-vBig, vBig);
            cubeMedium = new BoundingBox(-vMedium, vMedium);
            cubeSmall = new BoundingBox(-vSmall, vSmall);
        }
        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod()]
        public void ConstructorTest()
        {
            var desc = GeometryUtil.CreateBox(Topology.TriangleList, cubeMedium);
            var data = VertexData.FromDescriptor(desc);

            SubMeshContent content1 = new(Topology.TriangleList, null, false, false, Matrix4x4.Identity);
            content1.SetVertices(data);
            var tris1 = content1.GetTriangles();
            var points1 = tris1.SelectMany(t => t.GetVertices()).ToArray();
            var bounds1 = BoundingBox.FromPoints(points1);
            Assert.AreEqual(cubeMedium, bounds1);

            SubMeshContent content2 = new(Topology.TriangleList, null, false, false, Matrix4x4.Scaling(2));
            content2.SetVertices(data);
            var tris2 = content2.GetTriangles();
            var points2 = tris2.SelectMany(t => t.GetVertices()).ToArray();
            var bounds2 = BoundingBox.FromPoints(points2);
            Assert.AreEqual(cubeBig, bounds2);

            SubMeshContent content3 = new(Topology.TriangleList, null, false, false, Matrix4x4.Scaling(0.5f));
            content3.SetVertices(data);
            var tris3 = content3.GetTriangles();
            var points3 = tris3.SelectMany(t => t.GetVertices()).ToArray();
            var bounds3 = BoundingBox.FromPoints(points3);
            Assert.AreEqual(cubeSmall, bounds3);
        }

        /// <summary>
        /// Builds a vertex with a position and a derived texture coordinate.
        /// </summary>
        private static VertexData V(float x, float y, float z) => new()
        {
            Position = new Vector3(x, y, z),
            Texture = new Vector2(x / 10f, y / 10f),
        };

        /// <summary>
        /// Builds a single triangle of vertices around the given offset.
        /// </summary>
        private static VertexData[] TriangleVertices(float offset) =>
        [
            V(offset, 0f, 0f),
            V(offset + 1f, 0f, 0f),
            V(offset, 1f, 0f),
        ];

        private static SubMeshContent Create(Topology topology = Topology.TriangleList, Matrix4x4? transform = null) =>
            new(topology, "mat", true, false, transform ?? Matrix4x4.Identity);

        private static void AssertVec(Vector3 expected, Vector3 actual, string message)
        {
            Assert.AreEqual(expected.X, actual.X, 0.0001, message);
            Assert.AreEqual(expected.Y, actual.Y, 0.0001, message);
            Assert.AreEqual(expected.Z, actual.Z, 0.0001, message);
        }

        #region SubMeshContent data

        [TestMethod()]
        public void Constructor_WithValues_ShouldKeepThem()
        {
            var transform = Matrix4x4.Translation(Vector3.UnitY);
            var content = new SubMeshContent(Topology.TriangleStrip, "skin", true, true, transform);

            Assert.AreEqual(Topology.TriangleStrip, content.Topology, "The topology must be kept");
            Assert.AreEqual("skin", content.Material, "The material name must be kept");
            Assert.IsTrue(content.Textured, "The textured flag must be kept");
            Assert.IsTrue(content.IsHull, "The hull flag must be kept");
            Assert.AreEqual(transform, content.Transform, "The transform must be kept");
            Assert.IsEmpty(content.Vertices, "No vertex must be assigned by default");
            Assert.IsEmpty(content.Indices, "No index must be assigned by default");
        }

        [TestMethod()]
        public void Setters_ShouldReplaceTheMetadata()
        {
            var content = Create();

            content.Topology = Topology.PointList;
            content.Material = "other";
            content.IsHull = true;

            Assert.AreEqual(Topology.PointList, content.Topology, "The topology must be replaced");
            Assert.AreEqual("other", content.Material, "The material must be replaced");
            Assert.IsTrue(content.IsHull, "The hull flag must be replaced");
        }

        [TestMethod()]
        public void SetVertices_ShouldCopyTheVertexArray()
        {
            var content = Create();
            var vertices = TriangleVertices(0f);

            content.SetVertices(vertices);
            vertices[0] = V(50f, 50f, 50f);

            Assert.HasCount(3, content.Vertices, "The assigned vertices must be kept");
            Assert.AreEqual(0f, content.Vertices[0].Position.Value.X, 0.0001f, "The vertex data must be copied, not shared");

            content.SetVertices(null);

            Assert.IsEmpty(content.Vertices, "A null vertex list must be reported as empty");
        }

        [TestMethod()]
        public void SetIndices_ShouldCopyTheIndexArray()
        {
            var content = Create();
            var indices = new uint[] { 0u, 1u, 2u };

            content.SetIndices(indices);
            indices[0] = 9u;

            Assert.HasCount(3, content.Indices, "The assigned indices must be kept");
            Assert.AreEqual(0u, content.Indices[0], "The index data must be copied, not shared");

            content.SetIndices(null);

            Assert.IsEmpty(content.Indices, "A null index list must be reported as empty");
        }

        [TestMethod()]
        public void SetTextured_ShouldUpdateTheFlag()
        {
            var content = Create();

            content.SetTextured(false);

            Assert.IsFalse(content.Textured, "The textured flag must be updated");

            content.SetTextured(true);

            Assert.IsTrue(content.Textured, "The textured flag must be updated back");
        }

        [TestMethod()]
        public void ToString_ShouldReportItsData()
        {
            var content = Create();

            content.SetVertices(TriangleVertices(0f));
            content.SetIndices([0u, 1u, 2u]);

            Assert.AreEqual("Vertices: 3; Indices: 3; Material: mat", content.ToString(), "The vertex, index and material counts must be reported");
        }

        #endregion

        #region ComputeTangents

        [TestMethod()]
        public void ComputeTangents_WithoutVertices_ShouldDoNothing()
        {
            var content = Create();

            content.ComputeTangents();

            Assert.IsEmpty(content.Vertices, "An empty submesh must stay empty");
        }

        [TestMethod()]
        public void ComputeTangents_WithCompleteData_ShouldKeepTheExistingValues()
        {
            var content = Create();

            content.SetVertices(
            [
                new() { Position = Vector3.Zero, Texture = Vector2.Zero, Normal = Vector3.UnitX, Tangent = Vector3.UnitY, BiNormal = Vector3.UnitZ },
                V(1f, 0f, 0f),
                V(0f, 1f, 0f),
            ]);

            content.ComputeTangents();

            Assert.IsNull(content.Vertices[1].Normal, "The tangent space must not be recomputed once the first vertex is complete");
            Assert.IsNull(content.Vertices[1].Tangent, "The tangent space must not be recomputed once the first vertex is complete");
            Assert.IsNull(content.Vertices[1].BiNormal, "The tangent space must not be recomputed once the first vertex is complete");
            AssertVec(Vector3.UnitX, content.Vertices[0].Normal.Value, "The existing normal must be kept");
        }

        [TestMethod()]
        public void ComputeTangents_WithIndices_ShouldComputeTheTangentSpace()
        {
            var content = Create();

            content.SetVertices(TriangleVertices(0f));
            content.SetIndices([0u, 1u, 2u]);

            content.ComputeTangents();

            AssertVec(Vector3.UnitZ, content.Vertices[0].Normal.Value, "The face normal must be computed");
            AssertVec(Vector3.UnitX, content.Vertices[0].Tangent.Value, "The tangent must be computed");
            AssertVec(Vector3.UnitY, content.Vertices[0].BiNormal.Value, "The binormal must be computed");
            Assert.IsNotNull(content.Vertices[2].Normal, "Every indexed vertex must be updated");
        }

        [TestMethod()]
        public void ComputeTangents_WithoutIndices_ShouldComputeTheTangentSpace()
        {
            var content = Create();

            content.SetVertices(TriangleVertices(0f));

            content.ComputeTangents();

            AssertVec(Vector3.UnitZ, content.Vertices[0].Normal.Value, "The face normal must be computed");
            AssertVec(Vector3.UnitX, content.Vertices[2].Tangent.Value, "Every vertex must be updated");
        }

        [TestMethod()]
        public void ComputeTangents_ShouldOnlyFillTheMissingData()
        {
            var content = Create();

            content.SetVertices(
            [
                new() { Position = Vector3.Zero, Texture = Vector2.Zero, Tangent = Vector3.UnitY, BiNormal = Vector3.UnitZ },
                new() { Position = Vector3.UnitX, Texture = new Vector2(0.1f, 0f), Tangent = Vector3.UnitY, BiNormal = Vector3.UnitZ },
                new() { Position = Vector3.UnitY, Texture = new Vector2(0f, 0.1f), Tangent = Vector3.UnitY, BiNormal = Vector3.UnitZ },
            ]);

            content.ComputeTangents();

            AssertVec(Vector3.UnitZ, content.Vertices[0].Normal.Value, "The missing normal must be computed");
            AssertVec(Vector3.UnitY, content.Vertices[0].Tangent.Value, "The existing tangent must be kept");
            AssertVec(Vector3.UnitZ, content.Vertices[0].BiNormal.Value, "The existing binormal must be kept");
        }

        #endregion

        #region GetVertices and GetTriangles

        [TestMethod()]
        public void GetVertices_WithIdentityTransform_ShouldReturnACopy()
        {
            var content = Create();

            content.SetVertices(TriangleVertices(0f));

            var vertices = content.GetVertices();

            Assert.AreNotSame(content.Vertices, vertices, "The vertex data must be copied");
            Assert.HasCount(3, vertices, "The vertex data must be complete");
            AssertVec(Vector3.UnitX, vertices[1].Position.Value, "The vertex data must be unchanged");
        }

        [TestMethod()]
        public void GetVertices_WithTransform_ShouldTransformTheVertices()
        {
            var content = Create(transform: Matrix4x4.Translation(Vector3.UnitX));

            content.SetVertices(TriangleVertices(0f));

            var vertices = content.GetVertices();

            Assert.AreEqual(1f, vertices[0].Position.Value.X, 0.0001f, "The transform must be applied");
            Assert.AreEqual(0f, vertices[0].Position.Value.Y, 0.0001f, "The other coordinates must be kept");
            Assert.AreEqual(0f, content.Vertices[0].Position.Value.X, 0.0001f, "The stored vertices must stay untransformed");
        }

        [TestMethod()]
        public void GetTriangles_ShouldRejectUnsupportedTopologies()
        {
            var content = Create(Topology.TriangleStrip);

            var exception = Assert.Throws<InvalidOperationException>(() => content.GetTriangles());

            Assert.Contains("TriangleStrip", exception.Message, "The rejected topology must be reported");
        }

        [TestMethod()]
        public void GetTriangles_WithIndices_ShouldUseTheIndexedOrder()
        {
            var content = Create();

            content.SetVertices(TriangleVertices(0f));
            content.SetIndices([2u, 1u, 0u]);

            var triangles = content.GetTriangles();

            Assert.HasCount(1, triangles, "A single triangle must be built");
            AssertVec(Vector3.UnitY, triangles[0].Point1, "The first indexed vertex must be used first");
            AssertVec(Vector3.UnitX, triangles[0].Point2, "The second indexed vertex must be used second");
            AssertVec(Vector3.Zero, triangles[0].Point3, "The last indexed vertex must be used last");
        }

        [TestMethod()]
        public void GetTriangles_WithoutIndices_ShouldUseTheVertexOrder()
        {
            var content = Create();

            content.SetVertices([.. TriangleVertices(0f), .. TriangleVertices(10f)]);

            var triangles = content.GetTriangles();

            Assert.HasCount(2, triangles, "Every vertex group must build a triangle");
            Assert.AreEqual(10f, triangles[1].Point1.X, 0.0001f, "The second triangle must use the second vertex group");
        }

        [TestMethod()]
        public void GetTriangles_ShouldCacheTheResultUntilTheGeometryChanges()
        {
            var content = Create();

            content.SetVertices(TriangleVertices(0f));

            var triangles = content.GetTriangles();

            Assert.AreSame(triangles, content.GetTriangles(), "The triangle list must be cached");

            content.SetVertices(TriangleVertices(1f));

            Assert.AreNotSame(triangles, content.GetTriangles(), "The cache must be dropped when the vertices change");

            content.SetIndices([0u, 1u, 2u]);

            Assert.HasCount(1, content.GetTriangles(), "The cache must be dropped when the indices change");

            content.SetTransform(Matrix4x4.Translation(Vector3.UnitZ));

            Assert.HasCount(1, content.GetTriangles(), "The cache must be dropped when the transform changes");
        }

        #endregion

        #region Transform

        [TestMethod()]
        public void BakeTransform_WithIdentity_ShouldKeepTheVertices()
        {
            var content = Create();

            content.SetVertices(TriangleVertices(0f));

            var triangles = content.GetTriangles();

            content.BakeTransform(Matrix4x4.Identity);

            AssertVec(Vector3.Zero, content.Vertices[0].Position.Value, "The vertices must stay untransformed");
            Assert.IsTrue(content.Transform.IsIdentity, "The transform must stay the identity");
            Assert.AreSame(triangles, content.GetTriangles(), "The cached triangle list must be kept");
        }

        [TestMethod()]
        public void BakeTransform_ShouldTransformTheVerticesAndResetTheTransform()
        {
            var transform = Matrix4x4.Translation(Vector3.UnitZ);
            var content = Create(transform: transform);

            content.SetVertices(TriangleVertices(0f));
            content.BakeTransform(transform);

            Assert.AreEqual(1f, content.Vertices[0].Position.Value.Z, 0.0001f, "The vertices must be transformed in place");
            Assert.IsTrue(content.Transform.IsIdentity, "The internal transform must be reset");
        }

        [TestMethod()]
        public void SetTransform_ShouldReplaceTheTransform()
        {
            var content = Create();

            content.SetTransform(Matrix4x4.Translation(Vector3.UnitY));

            Assert.AreEqual(Matrix4x4.Translation(Vector3.UnitY), content.Transform, "The transform must be replaced");
            Assert.IsFalse(content.Transform.IsIdentity, "A non identity transform must be kept");
        }

        #endregion

        #region ProcessVertexData

        [TestMethod()]
        public async Task ProcessVertexData_WithoutConstraint_ShouldNotModifyTheStoredData()
        {
            var content = Create();

            content.SetVertices(TriangleVertices(0f));
            content.SetIndices([0u, 1u, 2u]);

            var (vertices, indices) = await content.ProcessVertexData(true, null);

            Assert.HasCount(3, vertices, "The vertex data must be returned without a constraint");
            Assert.HasCount(3, indices, "The stored indices must be returned");
            Assert.IsNotNull(vertices[0].Normal, "The tangent space must be computed on demand");
            Assert.IsNull(content.Vertices[0].Normal, "The stored vertex data must stay untouched");
        }

        [TestMethod()]
        public async Task ProcessVertexData_WithConstraint_ShouldNotModifyTheStoredData()
        {
            var content = Create();

            content.SetVertices(TriangleVertices(0f));
            content.SetIndices([0u, 1u, 2u]);

            var (vertices, indices) = await content.ProcessVertexData(true, new BoundingBox(new Vector3(-1f, -1f, -1f), Vector3.One));

            Assert.HasCount(3, vertices, "The contained triangle must be kept");
            Assert.HasCount(3, indices, "The surviving indices must be remapped");
            Assert.IsNotNull(vertices[0].Normal, "The tangent space must be computed on demand");
            Assert.IsNull(content.Vertices[0].Normal, "The stored vertex data must stay untouched");
        }

        [TestMethod()]
        public async Task ProcessVertexData_WithoutTangents_ShouldReturnTheStoredVertices()
        {
            var content = Create();

            content.SetVertices(TriangleVertices(0f));
            content.SetIndices([0u, 1u, 2u]);

            var (vertices, indices) = await content.ProcessVertexData(false, null);

            Assert.AreSame(content.Vertices, vertices, "The stored vertices must be returned when they are not processed");
            Assert.HasCount(3, indices, "The stored indices must be returned");
            Assert.IsNull(content.Vertices[0].Normal, "The stored vertex data must stay untouched");
        }

        [TestMethod()]
        public async Task ProcessVertexData_WithIndices_ShouldConstrainBothArrays()
        {
            var content = Create();

            content.SetVertices([.. TriangleVertices(0f), .. TriangleVertices(10f)]);
            content.SetIndices([0u, 1u, 2u, 3u, 4u, 5u]);

            var (vertices, indices) = await content.ProcessVertexData(false, new BoundingBox(new Vector3(-1f, -1f, -1f), Vector3.One));

            Assert.HasCount(3, vertices, "The disjoint triangle must be removed");
            Assert.HasCount(3, indices, "The surviving indices must be remapped");
            Assert.AreEqual(0u, indices[0], "The first index must stay at the origin");
            Assert.HasCount(6, content.Indices, "The stored data must stay unchanged");
        }

        [TestMethod()]
        public async Task ProcessVertexData_WithoutIndices_ShouldConstrainTheVertices()
        {
            var content = Create();

            content.SetVertices([.. TriangleVertices(0f), .. TriangleVertices(10f)]);

            var (vertices, indices) = await content.ProcessVertexData(false, new BoundingBox(new Vector3(-1f, -1f, -1f), Vector3.One));

            Assert.HasCount(3, vertices, "The disjoint triangle must be removed");
            Assert.IsEmpty(indices, "A non indexed submesh has no index data");
        }

        #endregion

        #region OptimizeMeshes

        [TestMethod()]
        public void OptimizeMeshes_ShouldRejectNull()
        {
            Assert.Throws<ArgumentNullException>(() => SubMeshContent.OptimizeMeshes(null, out _));
        }

        [TestMethod()]
        public void OptimizeMeshes_WithoutMeshes_ShouldFail()
        {
            var result = SubMeshContent.OptimizeMeshes([], out var optimizedMesh);

            Assert.IsFalse(result, "An empty mesh array cannot be optimized");
            Assert.IsNull(optimizedMesh, "No optimized mesh must be reported");
        }

        [TestMethod()]
        public void OptimizeMeshes_WithASingleMesh_ShouldReuseIt()
        {
            var content = Create();

            content.SetVertices(TriangleVertices(0f));

            var result = SubMeshContent.OptimizeMeshes([content], out var optimizedMesh);

            Assert.IsTrue(result, "A single mesh is already optimized");
            Assert.AreSame(content, optimizedMesh, "The single mesh must be reused");
        }

        [TestMethod()]
        public void OptimizeMeshes_WithDifferentTopologies_ShouldFail()
        {
            var first = Create();
            first.SetVertices(TriangleVertices(0f));

            var second = Create(Topology.TriangleStrip);
            second.SetVertices(TriangleVertices(10f));

            var result = SubMeshContent.OptimizeMeshes([first, second], out var optimizedMesh);

            Assert.IsFalse(result, "Meshes with different topologies cannot be merged");
            Assert.IsNull(optimizedMesh, "No optimized mesh must be reported");
        }

        [TestMethod()]
        public void OptimizeMeshes_WithDifferentVertexFormats_ShouldFail()
        {
            var first = Create();
            first.SetVertices(TriangleVertices(0f));

            var second = Create();
            second.SetVertices([new() { Position = Vector3.Zero }, new() { Position = Vector3.UnitX }, new() { Position = Vector3.UnitY }]);

            var result = SubMeshContent.OptimizeMeshes([first, second], out var optimizedMesh);

            Assert.IsFalse(result, "Meshes with different vertex formats cannot be merged");
            Assert.IsNull(optimizedMesh, "No optimized mesh must be reported");
        }

        [TestMethod()]
        public void OptimizeMeshes_ShouldMergeMeshesWithOffsetIndices()
        {
            var first = Create();
            first.SetVertices(TriangleVertices(0f));
            first.SetIndices([0u, 1u, 2u]);

            var second = Create(transform: Matrix4x4.Translation(Vector3.UnitX));
            second.SetVertices(TriangleVertices(0f));
            second.SetIndices([0u, 1u, 2u]);

            var result = SubMeshContent.OptimizeMeshes([first, second], out var optimizedMesh);

            Assert.IsTrue(result, "The meshes must be merged");
            Assert.IsNotNull(optimizedMesh, "The merged mesh must be reported");
            Assert.AreEqual("mat", optimizedMesh.Material, "The first mesh material must be kept");
            Assert.IsTrue(optimizedMesh.Textured, "The first mesh texture flag must be kept");
            Assert.IsFalse(optimizedMesh.IsHull, "The merged mesh must not be a hull");
            Assert.IsTrue(optimizedMesh.Transform.IsIdentity, "The merged transform must be the identity");
            Assert.HasCount(6, optimizedMesh.Vertices, "The vertex lists must be concatenated");
            Assert.HasCount(6, optimizedMesh.Indices, "The indices must be concatenated");
            Assert.AreEqual(3u, optimizedMesh.Indices[3], "The second mesh indices must be offset by the accumulated vertex count");
            Assert.AreEqual(1f, optimizedMesh.Vertices[3].Position.Value.X, 0.0001f, "The baked transform must be applied to the second mesh");
            Assert.IsTrue(second.Transform.IsIdentity, "The source mesh transform must be baked");
        }

        [TestMethod()]
        public void OptimizeMeshes_WithAnEmptyMesh_ShouldSkipIt()
        {
            var filled = Create();
            filled.SetVertices(TriangleVertices(0f));

            var empty = Create();

            var result = SubMeshContent.OptimizeMeshes([filled, empty], out var optimizedMesh);

            Assert.IsTrue(result, "An empty mesh must not prevent the optimization");
            Assert.IsNotNull(optimizedMesh, "The merged mesh must be reported");
            Assert.HasCount(3, optimizedMesh.Vertices, "Only the mesh with vertices must be merged");
            Assert.IsEmpty(optimizedMesh.Indices, "The empty mesh must not contribute indices");
        }

        #endregion
    }
}