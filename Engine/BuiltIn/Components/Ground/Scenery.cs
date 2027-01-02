using Engine.BuiltIn.Drawers;
using Engine.Collections.Generic;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.BuiltIn.Components.Ground
{
    /// <summary>
    /// Terrain model
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="scene">Scene</param>
    /// <param name="id">Id</param>
    /// <param name="name">Name</param>
    public sealed class Scenery(Scene scene, string id, string name) : Ground<SceneryDescription>(scene, id, name), IUseMaterials, IGroundSampler
    {
        #region Helper Classes

        /// <summary>
        /// Terrain patch
        /// </summary>
        /// <remarks>
        /// Holds the necessary information to render a portion of terrain using an arbitrary level of detail
        /// </remarks>
        /// <remarks>
        /// Cosntructor
        /// </remarks>
        /// <param name="drawingData">Drawing data</param>
        class SceneryPatch(DrawingData drawingData) : IDisposable
        {
            /// <summary>
            /// Creates a new patch
            /// </summary>
            /// <param name="game">Game</param>
            /// <param name="name">Owner name</param>
            /// <param name="content">Content</param>
            /// <param name="node">Quadtree node</param>
            /// <param name="cancellationToken">Cancellation token</param>
            /// <returns>Returns the new generated patch</returns>
            public static async Task<SceneryPatchTask> CreatePatch(Game game, string name, ContentData content, PickingQuadTreeNode<Triangle> node, CancellationToken cancellationToken)
            {
                Stopwatch watch = new();
                watch.Start();

                DrawingDataDescription desc = new()
                {
                    Instanced = false,
                    Instances = 0,
                    LoadAnimation = true,
                    LoadNormalMaps = true,
                    TextureCount = 0,
                    DynamicBuffers = false,
                    Constraint = node.BoundingBox,
                };

                var dData = await DrawingData.Read(game, content, desc, cancellationToken);

                await dData.Initialize(name, null, cancellationToken);

                watch.Stop();

                return new SceneryPatchTask
                {
                    Id = node.Id,
                    Duration = watch.Elapsed,
                    Patch = new SceneryPatch(dData),
                };
            }

            /// <summary>
            /// Drawing data
            /// </summary>
            public DrawingData DrawingData = drawingData;
            /// <summary>
            /// Next node id
            /// </summary>
            public int CreationNodeId = -1;
            /// <summary>
            /// Node creation time
            /// </summary>
            public TimeSpan CreationDuration = TimeSpan.Zero;

            /// <summary>
            /// Destructor
            /// </summary>
            ~SceneryPatch()
            {
                // Finalizer calls Dispose(false)  
                Dispose(false);
            }
            /// <summary>
            /// Dispose resources
            /// </summary>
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
                if (disposing)
                {
                    DrawingData?.Dispose();
                    DrawingData = null;
                }
            }

            /// <summary>
            /// Draws the scenery patch shadows
            /// </summary>
            /// <param name="context">Draw context</param>
            public bool DrawSceneryShadows(DrawContextShadows context)
            {
                if (context.ShadowMap == null)
                {
                    return false;
                }

                uint count = 0;

                foreach (var matData in DrawingData.IterateMaterials())
                {
                    var meshMaterial = matData.MeshMaterial;
                    var mesh = matData.Mesh;

                    var sceneryDrawer = context.ShadowMap.GetDrawer(mesh, false, meshMaterial.Material.IsTransparent);
                    if (sceneryDrawer == null)
                    {
                        continue;
                    }

                    if (DrawWithDrawer(context.DeviceContext, sceneryDrawer, mesh, meshMaterial))
                    {
                        count += mesh.Count;
                    }
                }

                return count > 0;
            }
            /// <summary>
            /// Draws the scenery patch
            /// </summary>
            /// <param name="context">Context</param>
            /// <param name="blendMode">Blend mode</param>
            public bool DrawScenery(DrawContext context, BlendModes blendMode)
            {
                uint count = 0;

                foreach (var matData in DrawingData.IterateMaterials())
                {
                    var meshMaterial = matData.MeshMaterial;
                    var mesh = matData.Mesh;

                    bool draw = context.ValidateDraw(blendMode, meshMaterial.Material.IsTransparent);
                    if (!draw)
                    {
                        continue;
                    }

                    var sceneryDrawer = BuiltInDrawer.GetDrawer(context.DrawerMode, mesh, false);
                    if (sceneryDrawer == null)
                    {
                        continue;
                    }

                    if (DrawWithDrawer(context.DeviceContext, sceneryDrawer, mesh, meshMaterial))
                    {
                        count += mesh.Count;
                    }
                }

                return count > 0;
            }
            /// <summary>
            /// Draws the patch using shaders
            /// </summary>
            /// <param name="dc">Device context</param>
            /// <param name="sceneryDrawer">Drawer</param>
            /// <param name="mesh">Mesh</param>
            /// <param name="material">Material</param>
            private static bool DrawWithDrawer(IEngineDeviceContext dc, IDrawer sceneryDrawer, IMesh mesh, IMeshMaterial material)
            {
                sceneryDrawer.UpdateMesh(dc, BuiltInDrawerMeshState.Default());

                var materialState = new BuiltInDrawerMaterialState
                {
                    TintColor = Color4.White,
                    Material = material,
                    TextureIndex = 0,
                    UseAnisotropic = true,
                };
                sceneryDrawer.UpdateMaterial(dc, materialState);

                return sceneryDrawer.Draw(dc, [mesh]);
            }

            /// <summary>
            /// Gets the material names list
            /// </summary>
            public string[] GetMaterialNames()
            {
                return DrawingData.GetMaterialNames();
            }
            /// <summary>
            /// Gets all the used materials
            /// </summary>
            /// <returns>Returns the used materials array</returns>
            public IMeshMaterial[] GetMaterials()
            {
                return DrawingData.GetMaterials();
            }
            /// <summary>
            /// Gets a material by mesh material name
            /// </summary>
            /// <param name="meshMaterialName">Name of the material</param>
            /// <returns>Returns a material by mesh material name</returns>
            public IMeshMaterial GetMaterial(string meshMaterialName)
            {
                return DrawingData.GetFirstMaterial(meshMaterialName);
            }
            /// <summary>
            /// Replaces the material
            /// </summary>
            /// <param name="meshMaterialName">Name of the material to replace</param>
            /// <param name="material">Material</param>
            /// <returns>Returns true if any material were replaced</returns>
            public bool ReplaceMaterial(string meshMaterialName, IMeshMaterial material)
            {
                return DrawingData.ReplaceMaterial(meshMaterialName, material);
            }

            /// <inheritdoc/>
            public override string ToString()
            {
                return $"{CreationNodeId} - {CreationDuration}";
            }
        }
        /// <summary>
        /// Path load task helper
        /// </summary>
        struct SceneryPatchTask
        {
            /// <summary>
            /// Node id
            /// </summary>
            public int Id { get; set; }
            /// <summary>
            /// Task duration
            /// </summary>
            public TimeSpan Duration { get; set; }
            /// <summary>
            /// Created patch
            /// </summary>
            public SceneryPatch Patch { get; set; }
        }

        #endregion

        /// <summary>
        /// Model content
        /// </summary>
        private ContentData content;
        /// <summary>
        /// Height map, when the scenery is driven by an untransformed height map
        /// </summary>
        private HeightMap heightMap = null;
        /// <summary>
        /// Analytical height-map surface sampler
        /// </summary>
        private HeightmapSurfaceSampler surfaceSampler = null;
        /// <summary>
        /// Scenery patch list
        /// </summary>
        private readonly ConcurrentDictionary<int, SceneryPatch> patchDictionary = new();
        /// <summary>
        /// Visible Nodes
        /// </summary>
        private PickingQuadTreeNode<Triangle>[] visibleNodes = [];

        /// <summary>
        /// Gets the visible node count
        /// </summary>
        public int VisiblePatchesCount
        {
            get
            {
                return visibleNodes?.Length ?? 0;
            }
        }
        /// <summary>
        /// Gets the current model lights collection
        /// </summary>
        public SceneLight[] Lights { get; private set; }

        /// <summary>
        /// Destructor
        /// </summary>
        ~Scenery()
        {
            // Finalizer calls Dispose(false)  
            Dispose(false);
        }
        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            foreach (var item in patchDictionary.Values)
            {
                item?.Dispose();
            }

            patchDictionary.Clear();

            heightMap?.Dispose();
            heightMap = null;
        }

        /// <inheritdoc/>
        public override async Task ReadAssets(SceneryDescription description)
        {
            await base.ReadAssets(description);

            // Generate model content
            var contentData = await Description.ReadContentData(Scene.CancellationToken);
            if (contentData.Length == 0)
            {
                throw new ArgumentException("Must specify at least one content in the list.", nameof(description));
            }

            content = contentData[0];

            //Height-map scenery keeps an analytical sampler for direct surface queries (e.g. foliage planting);
            //the quadtree remains for general picking. Transformed height maps cannot be sampled analytically
            if (Description.Heightmap != null && Description.Heightmap.Transform.IsIdentity)
            {
                heightMap = HeightMap.FromDescription(Description.Heightmap);
                surfaceSampler = new HeightmapSurfaceSampler(
                    heightMap,
                    Description.Heightmap.CellSize,
                    Description.Heightmap.MaximumHeight,
                    Description.Heightmap.HeightCurve);
            }

            // Generate quadtree
            GroundPickingQuadtree = Description.ReadQuadTree(content.GetTriangles());

            // Retrieve lights from content
            Lights = [.. content.CreateLights()];

            await IntializePatches();
        }
        /// <summary>
        /// Initializes internal patch collection
        /// </summary>
        private async Task IntializePatches()
        {
            Stopwatch watch = new();
            watch.Start();

            // Generate initial patches
            var nodes = GroundPickingQuadtree.GetLeafNodes();
            if (nodes.Length == 0)
            {
                return;
            }

            var tasks = nodes.Select(async node => await SceneryPatch.CreatePatch(Game, Name, content, node, Scene.CancellationToken));
            var taskResults = await Task.WhenAll(tasks);
            if (taskResults.Length == 0)
            {
                return;
            }

            var faultPatches = taskResults.Where(r => !Helper.Retry(() => patchDictionary.TryAdd(r.Id, r.Patch), 10));
            foreach (var patch in faultPatches)
            {
                Game.Logger.WriteWarning(nameof(Scenery), $"The node {patch.Id} has no created patch.");
            }

            watch.Stop();

            var taskDuration = TimeSpan.FromMilliseconds(taskResults.Sum(p => p.Duration.TotalMilliseconds));
            var maxTaskDuration = TimeSpan.FromMilliseconds(taskResults.Max(p => p.Duration.TotalMilliseconds));
            Game.Logger.WriteDebug(nameof(Scenery), $"Created {nodes.Length} nodes in {watch.Elapsed}. Task sum = {taskDuration}. Task max = {maxTaskDuration}");
        }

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
            if (surfaceSampler != null)
            {
                return surfaceSampler.TryGetSurfaceHeight(x, z, out y);
            }

            y = 0f;

            return false;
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
            if (surfaceSampler != null)
            {
                return surfaceSampler.TryGetSurfaceNormal(x, z, out normal);
            }

            normal = Vector3.UnitY;

            return false;
        }

        /// <inheritdoc/>
        public override bool Cull(int cullIndex, ICullingVolume volume, out float distance)
        {
            distance = float.MaxValue;

            if (base.Cull(cullIndex, volume, out distance))
            {
                return true;
            }

            var nodes = GroundPickingQuadtree.FindNodesInVolume(volume);
            if (nodes.Length == 0)
            {
                return true;
            }

            if (nodes.Length > 1)
            {
                var pointOfView = volume.Position;

                //Sort nodes by center distance to the culling volume position - nearest nodes first
                Array.Sort(nodes, (n1, n2) =>
                {
                    float d1 = (n1.Center - pointOfView).LengthSquared();
                    float d2 = (n2.Center - pointOfView).LengthSquared();

                    return d1.CompareTo(d2);
                });
            }

            distance = Vector3.DistanceSquared(volume.Position, nodes[0].Center);

            return false;
        }

        /// <inheritdoc/>
        public override void Update(UpdateContext context)
        {
            base.Update(context);

            visibleNodes = [.. GroundPickingQuadtree.FindNodesInVolume((IntersectionVolumeFrustum)Scene.Camera.Frustum)];
            if (visibleNodes.Length == 0)
            {
                return;
            }

            // Detect nodes without assigned patch
            List<Func<Task<SceneryPatchTask>>> taskList = [];

            foreach (var node in visibleNodes)
            {
                if (patchDictionary.ContainsKey(node.Id))
                {
                    continue;
                }

                Game.Logger.WriteTrace(this, $"Loading node {node.Id} patch.");

                // Reserve position
                patchDictionary.TryAdd(node.Id, null);

                // Add creation task
                taskList.Add(() => SceneryPatch.CreatePatch(Game, Name, content, node, Scene.CancellationToken));
            }

            // Launch creation tasks
            LoadPatches([.. taskList]);
        }

        /// <inheritdoc/>
        public override bool DrawShadows(DrawContextShadows context)
        {
            if (visibleNodes.Length == 0)
            {
                return false;
            }

            bool drawn = false;

            var nodeIds = visibleNodes.Select(n => n.Id).ToArray();
            foreach (var nodeId in nodeIds)
            {
                if (!patchDictionary.ContainsKey(nodeId))
                {
                    Game.Logger.WriteWarning(this, $"Scenery DrawShadows {context.ShadowMap} {nodeId} without assigned patch. No draw method called");
                }

                Game.Logger.WriteTrace(this, $"Scenery DrawShadows {context.ShadowMap} {nodeId} patch.");

                drawn = (patchDictionary[nodeId]?.DrawSceneryShadows(context) ?? false) || drawn;
            }

            return drawn;
        }
        /// <inheritdoc/>
        public override bool Draw(DrawContext context)
        {
            if (visibleNodes.Length == 0)
            {
                return false;
            }

            bool drawn = false;

            var nodeIds = visibleNodes.Select(n => n.Id).ToArray();
            foreach (var nodeId in nodeIds)
            {
                if (!patchDictionary.ContainsKey(nodeId))
                {
                    Game.Logger.WriteWarning(this, $"Scenery Draw {nodeId} without assigned patch. No draw method called");

                    continue;
                }

                Game.Logger.WriteTrace(this, $"Scenery Draw {nodeId} patch.");

                drawn = (patchDictionary[nodeId]?.DrawScenery(context, BlendMode) ?? false) || drawn;
            }

            return drawn;
        }

        /// <summary>
        /// Launch an async resource load with the task list
        /// </summary>
        /// <param name="taskList">Task list to launch</param>
        private void LoadPatches(Func<Task<SceneryPatchTask>>[] taskList)
        {
            if (taskList.Length == 0) return;

            const string loadTaskName = nameof(LoadPatches);

            // Fire and forget
            Game.Logger.WriteTrace(this, $"{loadTaskName} Init: {taskList.Length} tasks.");

            var loadGroup = LoadResourceGroup<SceneryPatchTask>.FromTasks(taskList, LoadPatchesCompleted, null, $"{loadTaskName}");

            Scene.LoadResources(loadGroup);

            Game.Logger.WriteTrace(this, $"{loadTaskName} End.");
        }
        /// <summary>
        /// Load patches callback
        /// </summary>
        /// <param name="result">Process result</param>
        private void LoadPatchesCompleted(LoadResourcesResult<SceneryPatchTask> result)
        {
            foreach (var res in result.Results)
            {
                // Assign patch to dictionary
                if (res.Completed)
                {
                    patchDictionary[res.Result.Id] = res.Result.Patch;
                }
                else
                {
                    while (!patchDictionary.TryRemove(res.Result.Id, out _))
                    {
                        //None
                    }

                    Game.Logger.WriteError(this, $"Error creating patch {res.Result.Id}: {res.Exception.Message}", res.Exception);
                }
            }
        }

        /// <inheritdoc/>
        public string[] GetMaterialNames()
        {
            return [.. patchDictionary.Values.SelectMany(v => v?.GetMaterialNames() ?? [])];
        }
        /// <inheritdoc/>
        public IMeshMaterial[] GetMaterials()
        {
            return [.. patchDictionary.Values.SelectMany(v => v?.GetMaterials() ?? [])];
        }
        /// <inheritdoc/>
        public IMeshMaterial GetMaterial(string meshMaterialName)
        {
            foreach (var v in patchDictionary.Values)
            {
                var m = v?.GetMaterial(meshMaterialName);
                if (m != null)
                {
                    return m;
                }
            }

            return null;
        }
        /// <inheritdoc/>
        public bool ReplaceMaterial(string meshMaterialName, IMeshMaterial material)
        {
            bool updated = false;

            foreach (var v in patchDictionary.Values)
            {
                if (v?.ReplaceMaterial(meshMaterialName, material) == true)
                {
                    updated = true;
                }
            }

            return updated;
        }
    }
}
