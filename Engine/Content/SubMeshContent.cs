using Engine.Common;
using Engine.Mathematics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Engine.Content
{
    /// <summary>
    /// Sub mesh content
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="topology">Submesh topology</param>
    /// <param name="material">Material name</param>
    /// <param name="isTextured">Is textured mesh</param>
    /// <param name="isHull">Is hull mesh</param>
    /// <param name="transform">Transform</param>
    public class SubMeshContent(Topology topology, string material, bool isTextured, bool isHull, Matrix4x4 transform)
    {
        /// <summary>
        /// Cached triangle list.
        /// </summary>
        /// <remarks>
        /// Rebuilt only when vertices, indices or the transform change, so repeated geometry reads do not reallocate it.
        /// </remarks>
        private Triangle[] triangleCache = null;

        /// <summary>
        /// Vertex Topology
        /// </summary>
        public Topology Topology { get; set; } = topology;
        /// <summary>
        /// Gets or sets whether the submesh has attached a textured material
        /// </summary>
        public bool Textured { get; private set; } = isTextured;
        /// <summary>
        /// Vertices
        /// </summary>
        public VertexData[] Vertices { get; private set; } = [];
        /// <summary>
        /// Indices
        /// </summary>
        public uint[] Indices { get; private set; } = [];
        /// <summary>
        /// Material
        /// </summary>
        public string Material { get; set; } = material;
        /// <summary>
        /// Gets or sets whether the current submesh content is a hull mesh
        /// </summary>
        public bool IsHull { get; set; } = isHull;
        /// <summary>
        /// Transform
        /// </summary>
        public Matrix4x4 Transform { get; private set; } = transform;

        /// <summary>
        /// Submesh grouping optimization
        /// </summary>
        /// <param name="meshArray">Mesh array</param>
        /// <param name="optimizedMesh">Optimized mesh result</param>
        /// <returns>Returns true if the mesh array was optimized</returns>
        public static bool OptimizeMeshes(SubMeshContent[] meshArray, out SubMeshContent optimizedMesh)
        {
            ArgumentNullException.ThrowIfNull(meshArray);

            if (meshArray.Length == 0)
            {
                optimizedMesh = null;

                return false;
            }

            if (meshArray.Length == 1)
            {
                optimizedMesh = meshArray[0];

                return true;
            }

            if (meshArray.Select(m => (m.Vertices[0].Evaluate(), m.Topology)).Distinct().Count() > 1)
            {
                optimizedMesh = null;

                return false;
            }

            var firstMesh = meshArray[0];

            var meshTopology = firstMesh.Topology;
            string meshMaterial = firstMesh.Material;
            bool meshTextured = firstMesh.Textured;

            var verts = new List<VertexData>();
            var idx = new List<uint>();

            uint indexOffset = 0;

            foreach (var mesh in meshArray)
            {
                if (!mesh.Transform.IsIdentity)
                {
                    mesh.BakeTransform(mesh.Transform);
                }

                if (mesh.Vertices.Length > 0)
                {
                    verts.AddRange(mesh.Vertices);
                }

                if (mesh.Indices.Length > 0)
                {
                    idx.AddRange(mesh.Indices.Select(i => i + indexOffset));
                }

                indexOffset = (uint)verts.Count;
            }

            optimizedMesh = new(meshTopology, meshMaterial, meshTextured, false, Matrix4x4.Identity);

            optimizedMesh.SetVertices([.. verts]);
            optimizedMesh.SetIndices([.. idx]);

            return true;
        }

        /// <summary>
        /// Sets the submesh vertex list
        /// </summary>
        /// <param name="vertices">Vertex list</param>
        public void SetVertices(VertexData[] vertices)
        {
            Vertices = vertices?.ToArray() ?? [];
            triangleCache = null;
        }
        /// <summary>
        /// Sets the submesh index list
        /// </summary>
        /// <param name="indices">Index list</param>
        public void SetIndices(uint[] indices)
        {
            Indices = indices?.ToArray() ?? [];
            triangleCache = null;
        }
        /// <summary>
        /// Sets whether the submesh is textured or not
        /// </summary>
        /// <param name="isTextured"></param>
        public void SetTextured(bool isTextured)
        {
            Textured = isTextured;
        }

        /// <summary>
        /// Computes UV tangent space
        /// </summary>
        public void ComputeTangents()
        {
            if (Vertices.Length == 0)
            {
                return;
            }

            var v = Vertices[0];
            bool updateNormals = !v.Normal.HasValue;
            bool updateTangents = !v.Tangent.HasValue;
            bool updateBiNormals = !v.BiNormal.HasValue;
            if (!updateNormals && !updateTangents && !updateBiNormals)
            {
                return;
            }

            if (Indices.Length > 0)
            {
                for (int i = 0; i < Indices.Length; i += 3)
                {
                    int i0 = (int)Indices[i + 0];
                    int i1 = (int)Indices[i + 1];
                    int i2 = (int)Indices[i + 2];

                    ComputeTriangleTangents(i0, i1, i2, updateNormals, updateTangents, updateBiNormals);
                }
            }
            else
            {
                for (int i = 0; i < Vertices.Length; i += 3)
                {
                    int i0 = i + 0;
                    int i1 = i + 1;
                    int i2 = i + 2;

                    ComputeTriangleTangents(i0, i1, i2, updateNormals, updateTangents, updateBiNormals);
                }
            }
        }
        /// <summary>
        /// Computes the triangle UV tangent space
        /// </summary>
        /// <param name="i0">Index 0</param>
        /// <param name="i1">Index 1</param>
        /// <param name="i2">Index 2</param>
        /// <param name="updateNormals">Updates normal data</param>
        /// <param name="updateTangents">Updates tangent data</param>
        /// <param name="updateBiNormals">Updates binormal data</param>
        private void ComputeTriangleTangents(int i0, int i1, int i2, bool updateNormals, bool updateTangents, bool updateBiNormals)
        {
            var v0 = Vertices[i0];
            var v1 = Vertices[i1];
            var v2 = Vertices[i2];

            var n = GeometryUtil.ComputeNormals(
                v0.Position.Value, v1.Position.Value, v2.Position.Value,
                v0.Texture.Value, v1.Texture.Value, v2.Texture.Value);

            if (updateNormals)
            {
                v0.Normal = n.Normal;
                v1.Normal = n.Normal;
                v2.Normal = n.Normal;
            }

            if (updateTangents)
            {
                v0.Tangent = n.Tangent;
                v1.Tangent = n.Tangent;
                v2.Tangent = n.Tangent;
            }

            if (updateBiNormals)
            {
                v0.BiNormal = n.Binormal;
                v1.BiNormal = n.Binormal;
                v2.BiNormal = n.Binormal;
            }

            Vertices[i0] = v0;
            Vertices[i1] = v1;
            Vertices[i2] = v2;
        }

        /// <summary>
        /// Gets vertex data list
        /// </summary>
        /// <returns>Returns the vertex data list</returns>
        public VertexData[] GetVertices()
        {
            if (Transform.IsIdentity)
            {
                return [.. Vertices.AsReadOnly()];
            }

            return VertexData.Transform(Vertices, Transform);
        }
        /// <summary>
        /// Gets triangle list
        /// </summary>
        /// <returns>Returns the triangle list</returns>
        public Triangle[] GetTriangles()
        {
            if (Topology != Topology.TriangleList)
            {
                throw new InvalidOperationException($"Bad source topology for triangle list: {Topology}");
            }

            if (triangleCache != null)
            {
                return triangleCache;
            }

            var vertices = GetVertices().ToArray();

            List<Triangle> triangles = [];

            if (Indices.Length > 0)
            {
                for (int i = 0; i < Indices.Length; i += 3)
                {
                    triangles.Add(new(
                        vertices[(int)Indices[i + 0]].Position.Value,
                        vertices[(int)Indices[i + 1]].Position.Value,
                        vertices[(int)Indices[i + 2]].Position.Value));
                }
            }
            else
            {
                for (int i = 0; i < vertices.Length; i += 3)
                {
                    triangles.Add(new(
                        vertices[i + 0].Position.Value,
                        vertices[i + 1].Position.Value,
                        vertices[i + 2].Position.Value));
                }
            }

            triangleCache = [.. triangles];

            return triangleCache;
        }
        /// <summary>
        /// Transforms the vertex data and resets de internal transform to identity
        /// </summary>
        /// <param name="transform">Transform to apply</param>
        public void BakeTransform(in Matrix4x4 transform)
        {
            if (transform.IsIdentity)
            {
                return;
            }

            Transform = Matrix4x4.Identity;
            for (int i = 0; i < Vertices.Length; i++)
            {
                Vertices[i] = Vertices[i].Transform(transform);
            }
            triangleCache = null;
        }
        /// <summary>
        /// Sets the specified transform matrix
        /// </summary>
        /// <param name="transform">Transform matrix</param>
        public void SetTransform(in Matrix4x4 transform)
        {
            Transform = transform;
            triangleCache = null;
        }

        /// <summary>
        /// Process the vertex data
        /// </summary>
        /// <param name="computeTangents">Compute tangent space</param>
        /// <param name="constraint">Constraint</param>
        public async Task<(VertexData[] vertices, uint[] indices)> ProcessVertexData(bool computeTangents, BoundingBox? constraint)
        {
            if (computeTangents)
            {
                ComputeTangents();
            }

            if (!constraint.HasValue)
            {
                return (Vertices, Indices);
            }

            if (Indices?.Length > 0)
            {
                return await GeometryUtil.ConstraintIndicesAsync(constraint.Value, Vertices, Indices);
            }
            else
            {
                var vertices = await GeometryUtil.ConstraintVerticesAsync(constraint.Value, Vertices);
                var indices = Array.Empty<uint>();

                return (vertices, indices);
            }
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return $"Vertices: {Vertices?.Length ?? 0}; Indices: {Indices?.Length ?? 0}; Material: {Material}";
        }
    }
}
