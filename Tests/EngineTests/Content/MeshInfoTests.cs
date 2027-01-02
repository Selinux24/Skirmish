using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace EngineTests.Content
{
    /// <summary>
    /// Tests for the mesh information builder and its vertex format variants.
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class MeshInfoTests
    {
        /// <summary>
        /// Builds a vertex with the given channels.
        /// </summary>
        private static VertexData Vertex(Vector3? position = null, Vector3? normal = null, Vector3? tangent = null, Vector2? texture = null, Color4? color = null, int vertexIndex = 0) => new()
        {
            Position = position,
            Normal = normal,
            Tangent = tangent,
            Texture = texture,
            Color = color,
            VertexIndex = vertexIndex,
        };

        /// <summary>
        /// Builds a submesh holding the given vertices.
        /// </summary>
        private static SubMeshContent Geometry(string material = null, bool textured = false, params VertexData[] vertices)
        {
            var content = new SubMeshContent(Topology.TriangleList, material, textured, false, Matrix4x4.Identity);

            content.SetVertices(vertices);

            return content;
        }

        /// <summary>
        /// Builds a skinning information with a single bone.
        /// </summary>
        private static SkinningInfo Skinning(Matrix4x4 bindShapeMatrix) => new()
        {
            BindShapeMatrix = bindShapeMatrix,
            BoneNames = ["root"],
            Weights =
            [
                new() { VertexIndex = 0, Joint = "root", WeightValue = 1f },
                new() { VertexIndex = 1, Joint = "root", WeightValue = 1f },
                new() { VertexIndex = 2, Joint = "root", WeightValue = 1f },
            ],
        };

        /// <summary>
        /// Asserts that a mesh information was reported and unwraps it.
        /// </summary>
        private static MeshInfo Reported(MeshInfo? info)
        {
            Assert.IsNotNull(info, "The mesh information must be reported");

            return info!.Value;
        }

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod()]
        public async Task CreateMesh_WithoutVertices_ShouldReturnNull()
        {
            var info = await MeshInfo.CreateMesh("mesh", Geometry(), false, null, null, null, TestContext.CancellationToken);

            Assert.IsNull(info, "A submesh without vertices must not build a mesh");
        }

        [TestMethod()]
        public async Task CreateMesh_WithAFullyDisjointConstraint_ShouldReturnNull()
        {
            var info = await MeshInfo.CreateMesh("mesh", Geometry("mat", false,
                Vertex(Vector3.UnitX * 50f), Vertex(Vector3.UnitY * 50f), Vertex(Vector3.UnitZ * 50f)), false, null, null,
                new BoundingBox(Vector3.One * -1f, Vector3.One), TestContext.CancellationToken);

            Assert.IsNull(info, "A constraint removing every vertex must not build a mesh");
        }

        [TestMethod()]
        public async Task CreateMesh_WithAConstraintAndPositionlessVertices_ShouldNotThrow()
        {
            var info = await MeshInfo.CreateMesh("mesh", Geometry(null, false,
                Vertex(), Vertex(), Vertex(Vector3.UnitX * 0.5f)), false, null, null,
                new BoundingBox(Vector3.One * -1f, Vector3.One), TestContext.CancellationToken);

            Assert.IsNotNull(info, "The mesh information must be reported");
            Assert.IsNull(info!.Value.Mesh, "A first vertex without position must not build a mesh");
        }

        [TestMethod()]
        public async Task CreateMesh_WithPositionsOnly_ShouldBuildAPositionMesh()
        {
            var info = Reported(await MeshInfo.CreateMesh("mesh", Geometry(null, false,
                Vertex(Vector3.Zero), Vertex(Vector3.UnitX), Vertex(Vector3.UnitY)), false, null, null, null, TestContext.CancellationToken));

            Assert.IsInstanceOfType<Mesh<VertexPosition>>(info.Mesh, "The position only format must be used");
            Assert.AreEqual("mesh", ((Mesh<VertexPosition>)info.Mesh).Name, "The mesh name must be kept");
            Assert.AreEqual(ContentData.NoMaterial, info.MaterialName, "A missing material must fall back to the unspecified material");
        }

        [TestMethod()]
        public async Task CreateMesh_WithTextures_ShouldPreferTheTexturedFormat()
        {
            var info = Reported(await MeshInfo.CreateMesh("mesh", Geometry("mat", true,
                Vertex(Vector3.Zero, texture: Vector2.Zero),
                Vertex(Vector3.UnitX, texture: new Vector2(1f, 0f)),
                Vertex(Vector3.UnitY, texture: new Vector2(0f, 1f))), false, null, null, null, TestContext.CancellationToken));

            Assert.IsInstanceOfType<Mesh<VertexPositionTexture>>(info.Mesh, "The textured format must be preferred");
            Assert.AreEqual("mat", info.MaterialName, "The submesh material must be kept");
        }

        [TestMethod()]
        public async Task CreateMesh_WithColors_ShouldUseTheColoredFormat()
        {
            var info = Reported(await MeshInfo.CreateMesh("mesh", Geometry(null, false,
                Vertex(Vector3.Zero, color: Color4.White),
                Vertex(Vector3.UnitX, color: Color4.White),
                Vertex(Vector3.UnitY, color: Color4.White)), false, null, null, null, TestContext.CancellationToken));

            Assert.IsInstanceOfType<Mesh<VertexPositionColor>>(info.Mesh, "The colored format must be used");
        }

        [TestMethod()]
        public async Task CreateMesh_WithNormals_ShouldUseTheNormalFormat()
        {
            var info = Reported(await MeshInfo.CreateMesh("mesh", Geometry(null, false,
                Vertex(Vector3.Zero, normal: Vector3.UnitZ),
                Vertex(Vector3.UnitX, normal: Vector3.UnitZ),
                Vertex(Vector3.UnitY, normal: Vector3.UnitZ)), false, null, null, null, TestContext.CancellationToken));

            Assert.IsInstanceOfType<Mesh<VertexPositionNormalColor>>(info.Mesh, "The normal format must be used");
        }

        [TestMethod()]
        public async Task CreateMesh_WithNormalsAndTextures_ShouldUseTheUntangentFormat()
        {
            var info = Reported(await MeshInfo.CreateMesh("mesh", Geometry("mat", true,
                Vertex(Vector3.Zero, Vector3.UnitZ, texture: Vector2.Zero),
                Vertex(Vector3.UnitX, Vector3.UnitZ, texture: new Vector2(1f, 0f)),
                Vertex(Vector3.UnitY, Vector3.UnitZ, texture: new Vector2(0f, 1f))), false, null, null, null, TestContext.CancellationToken));

            Assert.IsInstanceOfType<Mesh<VertexPositionNormalTexture>>(info.Mesh, "The textured normal format must be used without tangents");
        }

        [TestMethod()]
        public async Task CreateMesh_WithTangents_ShouldUseTheTangentFormat()
        {
            var info = Reported(await MeshInfo.CreateMesh("mesh", Geometry("mat", true,
                Vertex(Vector3.Zero, Vector3.UnitZ, Vector3.UnitX, Vector2.Zero),
                Vertex(Vector3.UnitX, Vector3.UnitZ, Vector3.UnitX, new Vector2(1f, 0f)),
                Vertex(Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX, new Vector2(0f, 1f))), false, null, null, null, TestContext.CancellationToken));

            Assert.IsInstanceOfType<Mesh<VertexPositionNormalTextureTangent>>(info.Mesh, "The tangent format must be used");
        }

        [TestMethod()]
        public async Task CreateMesh_WithoutPositions_ShouldReportNoMesh()
        {
            var info = Reported(await MeshInfo.CreateMesh("mesh", Geometry("mat", true,
                Vertex(texture: Vector2.Zero), Vertex(texture: Vector2.One), Vertex(texture: Vector2.Zero)), false, null, null, null, TestContext.CancellationToken));

            Assert.IsNull(info.Mesh, "A mesh without positions cannot be built");
            Assert.AreEqual("mat", info.MaterialName, "The material name must still be reported");
        }

        [TestMethod()]
        public async Task CreateMesh_WithNormalMaps_ShouldUseTheTangentFormat()
        {
            var material = new MaterialPhongContent { NormalMapTexture = "normal.png" };

            var info = Reported(await MeshInfo.CreateMesh("mesh", Geometry("mat", true,
                Vertex(Vector3.Zero, texture: Vector2.Zero),
                Vertex(Vector3.UnitX, texture: new Vector2(1f, 0f)),
                Vertex(Vector3.UnitY, texture: new Vector2(0f, 1f))), true, material, null, null, TestContext.CancellationToken));

            Assert.IsInstanceOfType<Mesh<VertexPositionNormalTextureTangent>>(info.Mesh, "The normal mapping must force the normal formats with tangents");
        }

        [TestMethod()]
        public async Task CreateMesh_WithSkinning_ShouldUseTheSkinnedPositionFormat()
        {
            var geometry = new SubMeshContent(Topology.TriangleList, "mat", false, false, Matrix4x4.Translation(Vector3.UnitX));

            geometry.SetVertices([Vertex(Vector3.Zero), Vertex(Vector3.UnitX), Vertex(Vector3.UnitY)]);

            var info = Reported(await MeshInfo.CreateMesh("mesh", geometry, false, null,
                Skinning(Matrix4x4.Identity), null, TestContext.CancellationToken));

            Assert.IsInstanceOfType<Mesh<VertexSkinnedPosition>>(info.Mesh, "The skinned position format must be used");
            Assert.AreEqual(Matrix4x4.Translation(Vector3.UnitX), info.Mesh.Transform, "The submesh transform must be kept");
        }

        [TestMethod()]
        public async Task CreateMesh_WithIdentitySkinning_ShouldKeepEveryVertex()
        {
            var mesh = Reported(await MeshInfo.CreateMesh("mesh", Geometry("mat", false,
                Vertex(Vector3.Zero), Vertex(Vector3.UnitX), Vertex(Vector3.UnitY)), false, null,
                Skinning(Matrix4x4.Identity), null, TestContext.CancellationToken)).Mesh;

            Assert.IsInstanceOfType<Mesh<VertexSkinnedPosition>>(mesh, "The skinned format must be used");
            Assert.HasCount(3, mesh.GetPoints(), "Every skinned vertex must be converted");
        }

        [TestMethod()]
        public async Task CreateMesh_WithSkinnedColors_ShouldUseTheSkinnedColorFormat()
        {
            var info = Reported(await MeshInfo.CreateMesh("mesh", Geometry("mat", false,
                Vertex(Vector3.Zero, color: Color4.White),
                Vertex(Vector3.UnitX, color: Color4.White),
                Vertex(Vector3.UnitY, color: Color4.White)), false, null,
                Skinning(Matrix4x4.Identity), null, TestContext.CancellationToken));

            Assert.IsInstanceOfType<Mesh<VertexSkinnedPositionColor>>(info.Mesh, "The skinned colored format must be used");
        }

        [TestMethod()]
        public async Task CreateMesh_WithSkinnedTextures_ShouldUseTheSkinnedTextureFormat()
        {
            var info = Reported(await MeshInfo.CreateMesh("mesh", Geometry("mat", true,
                Vertex(Vector3.Zero, texture: Vector2.Zero),
                Vertex(Vector3.UnitX, texture: new Vector2(1f, 0f)),
                Vertex(Vector3.UnitY, texture: new Vector2(0f, 1f))), false, null,
                Skinning(Matrix4x4.Identity), null, TestContext.CancellationToken));

            Assert.IsInstanceOfType<Mesh<VertexSkinnedPositionTexture>>(info.Mesh, "The skinned textured format must be used");
        }

        [TestMethod()]
        public async Task CreateMesh_WithSkinnedNormalsAndTextures_ShouldUseTheSkinnedNormalFormats()
        {
            var withoutTangent = Reported(await MeshInfo.CreateMesh("mesh", Geometry("mat", true,
                Vertex(Vector3.Zero, Vector3.UnitZ, texture: Vector2.Zero),
                Vertex(Vector3.UnitX, Vector3.UnitZ, texture: new Vector2(1f, 0f)),
                Vertex(Vector3.UnitY, Vector3.UnitZ, texture: new Vector2(0f, 1f))), false, null,
                Skinning(Matrix4x4.Identity), null, TestContext.CancellationToken)).Mesh;

            Assert.IsInstanceOfType<Mesh<VertexSkinnedPositionNormalTexture>>(withoutTangent, "The skinned textured normal format must be used without tangents");

            var withTangent = Reported(await MeshInfo.CreateMesh("mesh", Geometry("mat", true,
                Vertex(Vector3.Zero, Vector3.UnitZ, Vector3.UnitX, Vector2.Zero),
                Vertex(Vector3.UnitX, Vector3.UnitZ, Vector3.UnitX, new Vector2(1f, 0f)),
                Vertex(Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX, new Vector2(0f, 1f))), false, null,
                Skinning(Matrix4x4.Identity), null, TestContext.CancellationToken)).Mesh;

            Assert.IsInstanceOfType<Mesh<VertexSkinnedPositionNormalTextureTangent>>(withTangent, "The skinned tangent format must be used");
        }

        [TestMethod()]
        public async Task CreateMesh_WithSkinnedNormalsAndNoTextures_ShouldUseTheSkinnedNormalColorFormat()
        {
            var info = Reported(await MeshInfo.CreateMesh("mesh", Geometry("mat", false,
                Vertex(Vector3.Zero, Vector3.UnitZ),
                Vertex(Vector3.UnitX, Vector3.UnitZ),
                Vertex(Vector3.UnitY, Vector3.UnitZ)), false, null,
                Skinning(Matrix4x4.Identity), null, TestContext.CancellationToken));

            Assert.IsInstanceOfType<Mesh<VertexSkinnedPositionNormalColor>>(info.Mesh, "The skinned normal colored format must be used");
        }

        [TestMethod()]
        public async Task CreateMesh_WithConstraint_ShouldKeepOnlyTheContainedGeometry()
        {
            var mesh = Reported(await MeshInfo.CreateMesh("mesh", Geometry("mat", false,
                Vertex(Vector3.Zero), Vertex(Vector3.UnitX), Vertex(Vector3.UnitY),
                Vertex(Vector3.UnitX * 50f), Vertex(Vector3.UnitY * 50f), Vertex(Vector3.UnitZ * 50f)), false, null, null,
                new BoundingBox(Vector3.One * -1f, Vector3.One), TestContext.CancellationToken)).Mesh;

            Assert.HasCount(3, mesh.GetPoints(), "The disjoint triangle must be removed");
            Assert.IsFalse(((Mesh<VertexPosition>)mesh).Indexed, "A non indexed submesh must stay non indexed");
        }
    }
}