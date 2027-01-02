using Engine.Content;
using Engine.Mathematics;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.Common
{
    /// <summary>
    /// Mesh data
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="game">Game</param>
    /// <param name="description">Description</param>
    public class DrawingData(Game game, DrawingDataDescription description) : IDisposable
    {
        /// <summary>
        /// Model initialization
        /// </summary>
        /// <param name="game">Game</param>
        /// <param name="modelContent">Model content</param>
        /// <param name="description">Data description</param>
        /// <param name="cancellationToken">Cancellation token, used to abandon the load of an owner that was disposed</param>
        /// <returns>Returns the generated drawing data objects</returns>
        public static async Task<DrawingData> Read(Game game, ContentData modelContent, DrawingDataDescription description, CancellationToken cancellationToken)
        {
            var res = new DrawingData(game, description);

            //Animation
            if (description.LoadAnimation)
            {
                res.ReadSkinningData(modelContent, cancellationToken);
            }

            //Images
            res.ReadTextures(modelContent, cancellationToken);

            //Materials
            res.ReadMaterials(modelContent, cancellationToken);

            //Skins & Meshes
            await res.ReadGeometry(modelContent, cancellationToken);

            //Lights
            res.ReadLights(modelContent, cancellationToken);

            return res;
        }

        /// <summary>
        /// Meshes
        /// </summary>
        private readonly ConcurrentDictionary<string, MeshByMaterialCollection> meshes = [];
        /// <summary>
        /// Materials dictionary
        /// </summary>
        private readonly MeshMaterialDataCollection materials = new();
        /// <summary>
        /// Texture collection
        /// </summary>
        private readonly MeshImageDataCollection textures = new();
        /// <summary>
        /// Hull mesh triangle list
        /// </summary>
        private readonly List<Triangle> hullMesh = [];
        /// <summary>
        /// Cached hull mesh array.
        /// </summary>
        /// <remarks>
        /// The hull is read once and only consumed (never mutated) by its callers, so the copy is built lazily and reused instead of allocating a new large triangle array on every call.
        /// </remarks>
        private Triangle[] hullMeshCache = null;
        /// <summary>
        /// Light list
        /// </summary>
        private readonly List<ISceneLight> lights = [];

        /// <summary>
        /// Game instance
        /// </summary>
        protected readonly Game Game = game;
        /// <summary>
        /// Description
        /// </summary>
        protected readonly DrawingDataDescription Description = description;

        /// <summary>
        /// Datos de animación
        /// </summary>
        public ISkinningData SkinningData { get; set; } = null;

        /// <summary>
        /// Destructor
        /// </summary>
        ~DrawingData()
        {
            // Finalizer calls Dispose(false)  
            Dispose(false);
        }
        /// <inheritdoc/>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        /// <summary>
        /// Dispose resources
        /// </summary>
        /// <param name="disposing">Free managed resources</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            //Dispose mesh resources and clear the mesh collection
            var bufferManager = Game.BufferManager;
            meshes.Values.ToList().ForEach(mCollection => mCollection?.DisposeResources(bufferManager));
            meshes.Clear();

            //Clear the material list
            materials.Clear();

            //Clear the texture list. Don't dispose textures!
            textures.Clear();

            SkinningData = null;
        }

        /// <summary>
        /// Gets the hull mesh
        /// </summary>
        /// <returns>The hull mesh</returns>
        public Triangle[] GetHullMesh()
        {
            if (hullMeshCache is null && hullMesh.Count > 0)
            {
                hullMeshCache = [.. hullMesh];
            }

            return hullMeshCache ?? [];
        }

        /// <summary>
        /// Initialize skinning data
        /// </summary>
        /// <param name="modelContent">Model content</param>
        private void ReadSkinningData(ContentData modelContent, CancellationToken cancellationToken)
        {
            if (SkinningData != null)
            {
                return;
            }

            if (cancellationToken.IsCancellationRequested) return;

            SkinningData = modelContent.CreateSkinningData();
        }
        /// <summary>
        /// Initialize textures
        /// </summary>
        /// <param name="modelContent">Model content</param>
        private void ReadTextures(ContentData modelContent, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) return;

            var modelTextures = modelContent.GetTextureContent();
            if (!modelTextures.Any())
            {
                return;
            }

            foreach (var texture in modelTextures)
            {
                if (cancellationToken.IsCancellationRequested) return;

                textures.SetValue(texture.Name, MeshImageData.FromContent(texture.Content));
            }
        }
        /// <summary>
        /// Initialize materials
        /// </summary>
        /// <param name="modelContent">Model content</param>
        private void ReadMaterials(ContentData modelContent, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) return;

            var modelMaterials = modelContent.GetMaterialContent();
            if (modelMaterials.Length == 0)
            {
                return;
            }

            foreach (var material in modelMaterials)
            {
                if (cancellationToken.IsCancellationRequested) return;

                materials.SetValue(material.Name, MeshMaterialData.FromContent(material.Content));
            }
        }
        /// <summary>
        /// Initilize geometry
        /// </summary>
        /// <param name="modelContent">Model content</param>
        private async Task ReadGeometry(ContentData modelContent, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) return;

            //Get drawing geometry
            var geometry = await modelContent.CreateGeometry(Description.LoadAnimation, Description.LoadNormalMaps, Description.Constraint, cancellationToken);
            foreach (var mesh in geometry)
            {
                if (cancellationToken.IsCancellationRequested) return;

                meshes.AddOrUpdate(mesh.Key, mesh.Value, (k, v) => v);
            }

            if (cancellationToken.IsCancellationRequested) return;

            //Get hull geometry
            var hulls = modelContent.GetHullMeshes();
            hullMesh.AddRange(hulls);
        }
        /// <summary>
        /// Initialize lights
        /// </summary>
        /// <param name="modelContent">Model content</param>
        private void ReadLights(ContentData modelContent, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) return;

            lights.AddRange(modelContent.CreateLights());
        }

        /// <summary>
        /// Initialize mesh buffers in the graphics device
        /// </summary>
        /// <param name="name">Owner name</param>
        /// <param name="instancingBuffer">Instancing buffer descriptor</param>
        /// <param name="cancellationToken">Cancellation token, used to abandon the initialization of an owner that was disposed</param>
        public async Task Initialize(string name, BufferDescriptor instancingBuffer = null, CancellationToken cancellationToken = default)
        {
            if (meshes.IsEmpty)
            {
                return;
            }

            Game.Logger.WriteTrace(nameof(DrawingData), $"{name} Processing Material Meshes Dictionary => {meshes.Keys.AsEnumerable().Join("|")}");

            var beforeCount = Game.BufferManager.PendingRequestCount;
            Game.Logger.WriteTrace(nameof(DrawingData), $"{name} Pending Requests before Initialization => {beforeCount}");

            //Initilizes mesh textures
            var resourceManager = Game.ResourceManager;
            foreach (var texture in textures.GetValues())
            {
                texture.RequestResource(resourceManager);
            }

            //Initialize mesh materials
            foreach (var material in materials.GetValues())
            {
                material.AssignTextures(textures);
            }

            //Generates a task list from the materials-mesh dictionary
            var bufferManager = Game.BufferManager;
            var taskList = meshes.Values
                .Where(mList => mList?.Any() == true)
                .Select(mList => Task.Run(() => mList.Initialize(name, bufferManager, Description.DynamicBuffers, instancingBuffer), cancellationToken));

            try
            {
                await Task.WhenAll(taskList);
            }
            catch (Exception ex)
            {
                Game.Logger.WriteError(nameof(DrawingData), $"{name} Error processing parallel tasks => {ex.Message}", ex);

                throw;
            }

            var afterCount = Game.BufferManager.PendingRequestCount;
            Game.Logger.WriteTrace(nameof(DrawingData), $"{name} Pending Requests after Initialization => {afterCount}");
        }

        /// <summary>
        /// Iterates the materials list
        /// </summary>
        public IEnumerable<(string MaterialName, IMeshMaterial MeshMaterial, string MeshName, IMesh Mesh)> IterateMaterials()
        {
            foreach ((var meshName, var meshValue) in meshes)
            {
                if (meshValue == null)
                {
                    continue;
                }

                foreach ((string materialName, var mesh) in meshValue)
                {
                    if (!mesh.Ready)
                    {
                        Game.Logger.WriteTrace(this, $"{nameof(DrawingData)} - {nameof(IterateMaterials)}: {meshName}.{materialName} discard => Ready {mesh.Ready}");
                        continue;
                    }

                    var meshMaterial = materials.GetValue(materialName).Material;

                    yield return new(materialName, meshMaterial, meshName, mesh);
                }
            }
        }
        /// <summary>
        /// Iterates the mesh list
        /// </summary>
        private IEnumerable<(string MaterialName, IMesh Mesh)> IterateMeshes()
        {
            foreach (var meshMaterial in meshes.Values)
            {
                if (meshMaterial == null)
                {
                    continue;
                }

                foreach (var mesh in meshMaterial)
                {
                    yield return mesh;
                }
            }
        }

        /// <summary>
        /// Gets the drawing data's point list
        /// </summary>
        /// <param name="refresh">Sets if the cache must be refresehd or not</param>
        /// <returns>Returns the drawing data's point list</returns>
        public Vector3[] GetPoints(bool refresh = false)
        {
            return GetPoints(Matrix4x4.Identity, refresh);
        }
        /// <summary>
        /// Gets the drawing data's point list
        /// </summary>
        /// <param name="transform">Transform to apply</param>
        /// <param name="refresh">Sets if the cache must be refresehd or not</param>
        /// <returns>Returns the drawing data's point list</returns>
        public Vector3[] GetPoints(Matrix4x4 transform, bool refresh = false)
        {
            var points = IterateMeshes()
                .SelectMany(m => m.Mesh.GetPoints(refresh))
                .Distinct()
                .ToArray();

            if (!transform.IsIdentity)
            {
                Vector3.TransformCoordinate(points, in transform, points);
            }

            return points;
        }
        /// <summary>
        /// Gets the drawing data's point list
        /// </summary>
        /// <param name="boneTransforms">Bone transforms list</param>
        /// <param name="refresh">Sets if the cache must be refresehd or not</param>
        /// <returns>Returns the drawing data's point list</returns>
        public Vector3[] GetPoints(Matrix4x4[] boneTransforms, bool refresh = false)
        {
            return GetPoints(Matrix4x4.Identity, boneTransforms, refresh);
        }
        /// <summary>
        /// Gets the drawing data's point list
        /// </summary>
        /// <param name="transform">Global transform</param>
        /// <param name="boneTransforms">Bone transforms list</param>
        /// <param name="refresh">Sets if the cache must be refresehd or not</param>
        /// <returns>Returns the drawing data's point list</returns>
        public Vector3[] GetPoints(Matrix4x4 transform, Matrix4x4[] boneTransforms, bool refresh = false)
        {
            var points = IterateMeshes()
                .SelectMany(m => m.Mesh.GetPoints(boneTransforms, refresh))
                .Distinct()
                .ToArray();

            if (!transform.IsIdentity)
            {
                Vector3.TransformCoordinate(points, in transform, points);
            }

            return points;
        }

        /// <summary>
        /// Gets the drawing data's triangle list
        /// </summary>
        /// <param name="refresh">Sets if the cache must be refresehd or not</param>
        /// <returns>Returns the drawing data's triangle list</returns>
        public Triangle[] GetTriangles(bool refresh = false)
        {
            return GetTriangles(Matrix4x4.Identity, refresh);
        }
        /// <summary>
        /// Gets the drawing data's triangle list
        /// </summary>
        /// <param name="transform">Transform to apply</param>
        /// <param name="refresh">Sets if the cache must be refresehd or not</param>
        /// <returns>Returns the drawing data's triangle list</returns>
        public Triangle[] GetTriangles(Matrix4x4 transform, bool refresh = false)
        {
            var triangles = IterateMeshes()
                .SelectMany(m => m.Mesh.GetTriangles(refresh))
                .Distinct()
                .ToArray();

            if (!transform.IsIdentity)
            {
                triangles = Triangle.Transform(triangles, in transform);
            }

            return [.. triangles];
        }
        /// <summary>
        /// Gets the drawing data's triangle list
        /// </summary>
        /// <param name="boneTransforms">Bone transforms list</param>
        /// <param name="refresh">Sets if the cache must be refresehd or not</param>
        /// <returns>Returns the drawing data's triangle list</returns>
        public Triangle[] GetTriangles(Matrix4x4[] boneTransforms, bool refresh = false)
        {
            return GetTriangles(Matrix4x4.Identity, boneTransforms, refresh);
        }
        /// <summary>
        /// Gets the drawing data's triangle list
        /// </summary>
        /// <param name="transform">Transform to apply</param>
        /// <param name="boneTransforms">Bone transforms list</param>
        /// <param name="refresh">Sets if the cache must be refresehd or not</param>
        /// <returns>Returns the drawing data's triangle list</returns>
        public Triangle[] GetTriangles(Matrix4x4 transform, Matrix4x4[] boneTransforms, bool refresh = false)
        {
            var triangles = IterateMeshes()
                .SelectMany(m => m.Mesh.GetTriangles(boneTransforms, refresh))
                .Distinct()
                .ToArray();

            if (!transform.IsIdentity)
            {
                triangles = Triangle.Transform(triangles, in transform);
            }

            return [.. triangles];
        }

        /// <summary>
        /// Gets a list of meshes by mesh name
        /// </summary>
        /// <param name="name">Name</param>
        public IMesh[] GetMeshesByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return [];

            if (!meshes.TryGetValue(name, out var meshMaterials)) return [];

            var matValues = meshMaterials.GetValues().ToArray();
            IMesh[] res = new IMesh[matValues.Length];
            for (int i = 0; i < matValues.Length; i++)
            {
                res[i] = matValues[i];
            }
            return res;
        }
        /// <summary>
        /// Gets the first mesh by mesh name
        /// </summary>
        /// <param name="name">Name</param>
        public IMesh GetMeshByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            if (!meshes.TryGetValue(name, out var meshMaterial))
            {
                return null;
            }

            if (meshMaterial.Count == 0)
            {
                return null;
            }

            return meshMaterial.First().Value;
        }

        /// <summary>
        /// Gets the materials name list
        /// </summary>
        public string[] GetMaterialNames()
        {
            return materials.GetMaterialNames();
        }
        /// <summary>
        /// Gets the material list
        /// </summary>
        public IMeshMaterial[] GetMaterials()
        {
            return materials.GetMaterials();
        }
        /// <summary>
        /// Gets the material list by name
        /// </summary>
        /// <param name="meshMaterialName">Mesh material name</param>
        public IMeshMaterial[] GetMaterials(string meshMaterialName)
        {
            return materials.GetMaterials(meshMaterialName);
        }
        /// <summary>
        /// Gets the first material by name
        /// </summary>
        /// <param name="meshMaterialName">Mesh material name</param>
        /// <returns>Returns the material by name</returns>
        public IMeshMaterial GetFirstMaterial(string meshMaterialName)
        {
            return materials.GetFirstMaterial(meshMaterialName);
        }
        /// <summary>
        /// Replaces the specified material
        /// </summary>
        /// <param name="meshMaterialName">Mesh material name</param>
        /// <param name="material">Material</param>
        /// <returns>Returns true if the material is replaced</returns>
        public bool ReplaceMaterial(string meshMaterialName, IMeshMaterial material)
        {
            return materials.ReplaceFirstMaterial(meshMaterialName, material);
        }

        /// <summary>
        /// Gets a copy of the lights collection
        /// </summary>
        public ISceneLight[] GetLights()
        {
            return [.. lights.Select(l => l.Clone())];
        }
    }
}
