using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.Content
{
    /// <summary>
    /// Mesh information
    /// </summary>
    public struct MeshInfo
    {
        /// <summary>
        /// Created mesh
        /// </summary>
        public IMesh Mesh { get; set; }
        /// <summary>
        /// Material name
        /// </summary>
        public string MaterialName { get; set; }

        /// <summary>
        /// Creates a mesh information structure from a submesh content
        /// </summary>
        /// <param name="meshName">Mesh name</param>
        /// <param name="geometry">Submesh content</param>
        /// <param name="skinningInfo">Skinning information</param>
        /// <param name="constraint">Geometry constraint</param>
        public static async Task<MeshInfo?> CreateMesh(string meshName, SubMeshContent geometry, bool loadNormalMaps, IMaterialContent meshMaterial, SkinningInfo? skinningInfo, BoundingBox? constraint, CancellationToken cancellationToken)
        {
            if (geometry.Vertices?.Length == 0)
            {
                return null;
            }

            //Process the vertex data
            bool useNormals = loadNormalMaps && meshMaterial?.NormalMapTexture != null;
            var (vertices, indices) = await geometry.ProcessVertexData(useNormals, constraint);
            if (vertices.Length == 0)
            {
                return null;
            }

            Weight[] weights = [];
            string[] bones = [];
            bool useSkinning = skinningInfo.HasValue;
            if (useSkinning)
            {
                var bindShapeMatrix = skinningInfo.Value.BindShapeMatrix;
                if (!bindShapeMatrix.IsIdentity)
                {
                    vertices = VertexData.Transform(vertices, bindShapeMatrix);
                }

                weights = skinningInfo.Value.Weights ?? [];
                bones = skinningInfo.Value.BoneNames ?? [];
            }

            var cMesh = new MeshCreateParams(
                meshName,
                geometry.Topology,
                geometry.Transform,
                vertices,
                weights,
                bones,
                indices);

            var nMesh = await TryCreateMesh(cMesh, geometry.Textured, useNormals, useSkinning, cancellationToken);

            //Material name
            string materialName = string.IsNullOrEmpty(geometry.Material) ? ContentData.NoMaterial : geometry.Material;

            return new MeshInfo()
            {
                Mesh = nMesh,
                MaterialName = materialName,
            };
        }

        /// <summary>
        /// Mesh creation parameters helper class
        /// </summary>
        /// <param name="Name">Mesh name</param>
        /// <param name="Topology">Geometry topology</param>
        /// <param name="Transform">Geometry transform</param>
        /// <param name="Vertices">Vertex data</param>
        /// <param name="Weights">Weight data</param>
        /// <param name="BoneNames">Bone names</param>
        /// <param name="Indices">Indices</param>
        record MeshCreateParams(string Name, Topology Topology, Matrix4x4 Transform, VertexData[] Vertices, Weight[] Weights, string[] BoneNames, uint[] Indices);

        /// <summary>
        /// Try to create a new mesh
        /// </summary>
        /// <param name="createParams">Creation parameters</param>
        /// <param name="preferTextured">Sets whether textured formats were prefered over vertex colored formats</param>
        /// <param name="useNormalMapping">Use normal mapping</param>
        /// <param name="useSkinning">Use skinning info</param>
        private static async Task<IMesh> TryCreateMesh(MeshCreateParams createParams, bool preferTextured, bool useNormalMapping, bool useSkinning, CancellationToken cancellationToken)
        {
            var v = createParams.Vertices[0];
            if (!v.Position.HasValue)
            {
                return null;
            }

            if (useNormalMapping || v.Normal.HasValue)
            {
                return await GetPositionNormalVariant(createParams, preferTextured, useSkinning, cancellationToken);
            }

            return await GetPositionOnlyVariant(createParams, preferTextured, useSkinning, cancellationToken);
        }

        /// <summary>
        /// Try to create a new mesh (Position without Normal)
        /// </summary>
        /// <param name="createParams">Creation parameters</param>
        /// <param name="preferTextured">Sets whether textured formats were prefered over vertex colored formats</param>
        /// <param name="useSkinning">Use skinning info</param>
        private static async Task<IMesh> GetPositionOnlyVariant(MeshCreateParams createParams, bool preferTextured, bool useSkinning, CancellationToken cancellationToken)
        {
            var v = createParams.Vertices[0];
            if (preferTextured && v.Texture.HasValue)
            {
                return await GetPositionTextureVariant(createParams, useSkinning, cancellationToken);
            }

            if (v.Color.HasValue)
            {
                return await GetPositionColorVariant(createParams, useSkinning, cancellationToken);
            }

            if (useSkinning)
            {
                var vertices = await VertexSkinnedPosition.Convert(createParams.Vertices, createParams.Weights, createParams.BoneNames, cancellationToken);
                return CreateMesh(createParams, vertices);
            }
            else
            {
                var vertices = await VertexPosition.Convert(createParams.Vertices, cancellationToken);
                return CreateMesh(createParams, vertices);
            }
        }
        private static async Task<IMesh> GetPositionColorVariant(MeshCreateParams createParams, bool useSkinning, CancellationToken cancellationToken)
        {
            if (useSkinning)
            {
                var vertices = await VertexSkinnedPositionColor.Convert(createParams.Vertices, createParams.Weights, createParams.BoneNames, cancellationToken);
                return CreateMesh(createParams, vertices);
            }
            else
            {
                var vertices = await VertexPositionColor.Convert(createParams.Vertices, cancellationToken);
                return CreateMesh(createParams, vertices);
            }
        }
        private static async Task<IMesh> GetPositionTextureVariant(MeshCreateParams createParams, bool useSkinning, CancellationToken cancellationToken)
        {
            if (useSkinning)
            {
                var vertices = await VertexSkinnedPositionTexture.Convert(createParams.Vertices, createParams.Weights, createParams.BoneNames, cancellationToken);
                return CreateMesh(createParams, vertices);
            }
            else
            {
                var vertices = await VertexPositionTexture.Convert(createParams.Vertices, cancellationToken);
                return CreateMesh(createParams, vertices);
            }
        }

        /// <summary>
        /// Try to create a new mesh (Position with Normal)
        /// </summary>
        /// <param name="createParams">Creation parameters</param>
        /// <param name="preferTextured">Sets whether textured formats were prefered over vertex colored formats</param>
        /// <param name="useSkinning">Use skinning info</param>
        private static async Task<IMesh> GetPositionNormalVariant(MeshCreateParams createParams, bool preferTextured, bool useSkinning, CancellationToken cancellationToken)
        {
            var v = createParams.Vertices[0];

            if (preferTextured && v.Texture.HasValue)
            {
                return await GetPositionNormalTangentVariant(createParams, useSkinning, cancellationToken);
            }

            return await GetPositionNormalColorVariant(createParams, useSkinning, cancellationToken);
        }
        private static async Task<IMesh> GetPositionNormalColorVariant(MeshCreateParams createParams, bool useSkinning, CancellationToken cancellationToken)
        {
            if (useSkinning)
            {
                var vertices = await VertexSkinnedPositionNormalColor.Convert(createParams.Vertices, createParams.Weights, createParams.BoneNames, cancellationToken);
                return CreateMesh(createParams, vertices);
            }
            else
            {
                var vertices = await VertexPositionNormalColor.Convert(createParams.Vertices, cancellationToken);
                return CreateMesh(createParams, vertices);
            }
        }
        private static async Task<IMesh> GetPositionNormalTangentVariant(MeshCreateParams createParams, bool useSkinning, CancellationToken cancellationToken)
        {
            var v = createParams.Vertices[0];

            if (useSkinning)
            {
                if (v.Tangent.HasValue)
                {
                    var vertices = await VertexSkinnedPositionNormalTextureTangent.Convert(createParams.Vertices, createParams.Weights, createParams.BoneNames, cancellationToken);
                    return CreateMesh(createParams, vertices);
                }
                else
                {
                    var vertices = await VertexSkinnedPositionNormalTexture.Convert(createParams.Vertices, createParams.Weights, createParams.BoneNames, cancellationToken);
                    return CreateMesh(createParams, vertices);
                }
            }

            if (v.Tangent.HasValue)
            {
                var vertices = await VertexPositionNormalTextureTangent.Convert(createParams.Vertices, cancellationToken);
                return CreateMesh(createParams, vertices);
            }
            else
            {
                var vertices = await VertexPositionNormalTexture.Convert(createParams.Vertices, cancellationToken);
                return CreateMesh(createParams, vertices);
            }
        }

        /// <summary>
        /// Creates a typed mesh
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="createParams">Creation parameters</param>
        /// <param name="vertices">Formatted vertices</param>
        private static Mesh<T> CreateMesh<T>(MeshCreateParams createParams, T[] vertices)
            where T : unmanaged, IVertexData
        {
            return new Mesh<T>(
                createParams.Name,
                createParams.Topology,
                createParams.Transform,
                vertices,
                createParams.Indices);
        }
    }
}
