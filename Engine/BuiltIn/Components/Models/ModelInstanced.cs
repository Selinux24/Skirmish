using Engine.BuiltIn.Drawers;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Engine.BuiltIn.Components.Models
{
    /// <summary>
    /// Instaced model
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="scene">Scene</param>
    /// <param name="id">Id</param>
    /// <param name="name">Name</param>
    public class ModelInstanced(Scene scene, string id, string name) : BaseModel<ModelInstancedDescription>(scene, id, name), IComposed, IHasGameState
    {
        /// <summary>
        /// Model instance list
        /// </summary>
        private ModelInstance[] instancesAll = null;
        /// <summary>
        /// Independent transforms flag
        /// </summary>
        private bool hasIndependentTransforms = false;
        /// <summary>
        /// Culling instance dictionary by cull index
        /// </summary>
        private readonly ConcurrentDictionary<int, ModelInstance[]> cullInstances = new();
        /// <summary>
        /// Cached parallel options for the instance update loop.
        /// Only the degree of parallelism is cached: cancellation tokens are scene scoped, so they must not be shared here
        /// </summary>
        private static readonly ParallelOptions UpdateParallelOptions = new() { MaxDegreeOfParallelism = GameEnvironment.DegreeOfParalelism };
        /// <summary>
        /// Last mesh name whose independent transforms were uploaded, to skip redundant per-material re-uploads within a draw pass
        /// </summary>
        private string independentTransformsMesh = null;

        /// <summary>
        /// Instancing buffer
        /// </summary>
        protected BufferDescriptor InstancingBuffer { get; private set; } = null;

        /// <summary>
        /// Gets manipulator per instance list
        /// </summary>
        /// <returns>Gets manipulator per instance list</returns>
        public ModelInstance this[int index]
        {
            get
            {
                return instancesAll[index];
            }
        }
        /// <summary>
        /// Gets visible instance count
        /// </summary>
        public int VisibleCount
        {
            get
            {
                if (!Visible || instancesAll == null)
                {
                    return 0;
                }

                int count = 0;
                foreach (var instance in instancesAll)
                {
                    if (instance != null && instance.Visible)
                    {
                        count++;
                    }
                }
                return count;
            }
        }
        /// <summary>
        /// Gets or sets the maximum number of instances to draw
        /// </summary>
        public uint MaximumCount { get; set; }
        /// <inheritdoc/>
        /// <remarks>Always uses the highest level of detail drawing data.</remarks>
        public override ISkinningData SkinningData
        {
            get
            {
                return GetDrawingData(LevelOfDetail.High)?.SkinningData;
            }
        }

        /// <summary>
        /// Prepare the instancing buffer data into the provided array
        /// </summary>
        /// <param name="instances">Instace list</param>
        /// <param name="pointOfView">Point of view</param>
        /// <param name="data">Destination array, at least as long as the number of instances</param>
        /// <returns>Returns the number of instances written</returns>
        private static int PrepareInstancingBuffer(ModelInstance[] instances, Vector3 pointOfView, VertexInstancingData[] data)
        {
            if (instances == null) return 0;

            SortInstances(instances, pointOfView);

            int index = 0;
            foreach (var instance in instances)
            {
                if (instance == null) continue;

                data[index++] = new VertexInstancingData
                {
                    Local = instance.Manipulator.GlobalTransform,
                    TintColor = instance.TintColor,
                    TextureIndex = instance.TextureIndex,
                    MaterialIndex = instance.MaterialIndex,
                    AnimationOffset = instance.AnimationController.AnimationOffset,
                    AnimationOffsetB = instance.AnimationController.TransitionOffset,
                    AnimationInterpolation = instance.AnimationController.TransitionInterpolationAmount,
                };
            }

            return index;
        }
        /// <summary>
        /// Updates the instances order
        /// </summary>
        /// <param name="instances">Instace list</param>
        /// <param name="pointOfView">Point of view</param>
        private static void SortInstances(ModelInstance[] instances, Vector3 pointOfView)
        {
            if (instances.Length <= 1) return;

            //Sort by LOD, distance and id
            Array.Sort(instances, (i1, i2) =>
            {
                var i = i1.LevelOfDetail.CompareTo(i2.LevelOfDetail);

                if (i == 0)
                {
                    var da = Vector3.DistanceSquared(i1.Manipulator.Position, pointOfView);
                    var db = Vector3.DistanceSquared(i2.Manipulator.Position, pointOfView);
                    i = da.CompareTo(db);
                }

                if (i == 0)
                {
                    i = i1.Id.CompareTo(i2.Id);
                }

                return i;
            });
        }

        /// <summary>
        /// Destructor
        /// </summary>
        ~ModelInstanced()
        {
            // Finalizer calls Dispose(false)  
            Dispose(false);
        }
        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                BufferManager.RemoveInstancingData(InstancingBuffer);
                InstancingBuffer = null;
            }

            base.Dispose(disposing);
        }

        /// <inheritdoc/>
        public override async Task ReadAssets(ModelInstancedDescription description)
        {
            await base.ReadAssets(description);

            if (Description.Instances <= 0)
            {
                throw new ArgumentException($"Instances parameter must be more than 0: {Description.Instances}");
            }

            await InitializeGeometry(description);

            InstanceCount = Description.Instances;

            instancesAll = Helper.CreateArray(InstanceCount, () => new ModelInstance(this, Description));

            MaximumCount = 0;

            hasIndependentTransforms = Description.TransformDependences.Length != 0;
        }
        /// <inheritdoc/>
        public override async Task InitializeAssets()
        {
            InstancingBuffer = BufferManager.AddInstancingData<VertexInstancingData>($"{Name}.Instances", true, Description.Instances);

            foreach (var drawable in GetDrawingDataCollection())
            {
                await drawable.Initialize(Name, InstancingBuffer, Scene.CancellationToken);
            }
        }

        /// <inheritdoc/>
        public override void Update(UpdateContext context)
        {
            if (instancesAll == null || instancesAll.Length == 0 || Scene.CancellationToken.IsCancellationRequested)
            {
                return;
            }

            // Update each active instance in parallel without intermediate arrays
            Parallel.For(0, instancesAll.Length, UpdateParallelOptions, i =>
            {
                var instance = instancesAll[i];
                if (instance != null && instance.Active)
                {
                    instance.Update(context);
                }
            });
        }
        /// <summary>
        /// Updates independent transforms
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="meshName">Mesh name</param>
        /// <param name="instanceList">Instance list</param>
        /// <param name="instancingData">Instancing data</param>
        /// <param name="instancingCount">Number of live instancing entries</param>
        /// <returns>False when the instancing buffer could not be updated</returns>
        private bool UpdateIndependentTransforms(IEngineDeviceContext dc, string meshName, ModelInstance[] instanceList, VertexInstancingData[] instancingData, int instancingCount)
        {
            if (!hasIndependentTransforms)
            {
                return true;
            }

            //The same mesh can be drawn for several materials: its transforms were already uploaded, skip the redundant write
            if (meshName == independentTransformsMesh)
            {
                return true;
            }

            int instanceIndex = 0;

            for (int i = 0; i < instanceList.Length; i++)
            {
                var current = instanceList[i];
                if (current == null)
                {
                    continue;
                }

                var currentTransform = instancingData[instanceIndex].Local;
                var localTransform = current.GetPartTransformByName(meshName);
                if (currentTransform != localTransform)
                {
                    instancingData[instanceIndex].Local = localTransform;
                }

                instanceIndex++;
            }

            bool written = Game.WriteInstancingData(dc, InstancingBuffer, instancingData.AsSpan(0, instancingCount));

            if (!written)
            {
                MarkWriteError("Instancing buffer write failed: independent instance transforms could not be uploaded to the GPU buffer");
            }
            else
            {
                ClearWriteError();
                independentTransformsMesh = meshName;
            }

            return written;
        }
        /// <summary>
        /// Gets the limit of instances to draw
        /// </summary>
        /// <returns>Returns the number of maximum instances to draw</returns>
        private uint GetMaxCount()
        {
            return MaximumCount > 0 ? Math.Min(MaximumCount, InstanceCount) : InstanceCount;
        }

        /// <inheritdoc/>
        public override bool DrawShadows(DrawContextShadows context)
        {
            if (!Visible)
            {
                return false;
            }

            if (!InstancingBuffer.Ready)
            {
                MarkWriteError($"Instancing buffer is not ready for shadow drawing (buffer description index: {InstancingBuffer.BufferDescriptionIndex})");

                return false;
            }

            if (!cullInstances.TryGetValue(context.ShadowMap.CullIndex, out var cullInstanceList))
            {
                return false;
            }

            var cullInstanceData = ArrayPool<VertexInstancingData>.Shared.Rent(cullInstanceList.Length);
            int instancingCount = PrepareInstancingBuffer(cullInstanceList, context.ShadowMap.LightSource.Position, cullInstanceData);
            Game.Logger.WriteTrace(this, $"{nameof(ModelInstanced)}.{Name} - {nameof(DrawShadows)} {context.ShadowMap} WriteInstancingData: BufferDescriptionIndex {InstancingBuffer.BufferDescriptionIndex} BufferOffset {InstancingBuffer.BufferOffset}");
            try
            {
                if (!Game.WriteInstancingData(context.DeviceContext, InstancingBuffer, cullInstanceData.AsSpan(0, instancingCount)))
                {
                    //Instancing buffer could not be updated: drawing now would place instances with stale transforms
                    MarkWriteError("Instancing buffer write failed during shadow drawing: instances would be drawn with stale transforms");

                    return false;
                }
                return DrawShadowsInstances(context, cullInstanceList, cullInstanceData, instancingCount);
            }
            finally
            {
                ArrayPool<VertexInstancingData>.Shared.Return(cullInstanceData);
            }
        }
        /// <summary>
        /// Shadow drawing
        /// </summary>
        /// <param name="context">Context</param>
        /// <param name="cullInstanceList">Cull instance list</param>
        /// <param name="cullInstancingData">Cull instances data</param>
        private bool DrawShadowsInstances(DrawContextShadows context, ModelInstance[] cullInstanceList, VertexInstancingData[] cullInstancingData, int instancingCount)
        {
            uint count = 0;
            uint instanceCount = 0;
            independentTransformsMesh = null;

            uint maxCount = GetMaxCount();

            //Render by level of detail
            for (uint l = 1; l < (int)LevelOfDetail.Minimum + 1; l *= 2)
            {
                if (maxCount <= 0)
                {
                    break;
                }

                LevelOfDetail lod = (LevelOfDetail)l;

                //Find the instances of this LOD without allocating
                int lodCount = 0;
                int firstIndex = -1;
                for (int i = 0; i < cullInstanceList.Length; i++)
                {
                    var instance = cullInstanceList[i];
                    if (instance == null || instance.LevelOfDetail != lod) continue;

                    if (firstIndex < 0) firstIndex = i;
                    lodCount++;
                }
                if (lodCount == 0) continue;

                var drawingData = GetDrawingData(lod);
                if (drawingData == null) continue;

                uint startInstanceLocation = (uint)firstIndex + InstancingBuffer.BufferOffset;
                uint instancesToDraw = Math.Min(maxCount, (uint)lodCount);
                if (instancesToDraw <= 0) continue;

                maxCount -= instancesToDraw;
                instanceCount += instancesToDraw;

                uint dCount = DrawShadowMesh(context, drawingData, cullInstanceList, cullInstancingData, instancesToDraw, startInstanceLocation, instancingCount);
                dCount *= instancesToDraw;

                count += dCount;
            }

            return count > 0;
        }
        /// <summary>
        /// Draws a mesh with a shadow map drawer
        /// </summary>
        /// <param name="context">Context</param>
        /// <param name="drawingData">Drawing data</param>
        /// <param name="cullInstanceList">Cull instance list</param>
        /// <param name="cullInstancingData">Cull instances data</param>
        /// <param name="instancesToDraw">Instance buffer length</param>
        /// <param name="startInstanceLocation">Instance buffer index</param>
        /// <returns>Returns the number of drawn triangles</returns>
        private uint DrawShadowMesh(DrawContextShadows context, DrawingData drawingData, ModelInstance[] cullInstanceList, VertexInstancingData[] cullInstancingData, uint instancesToDraw, uint startInstanceLocation, int instancingCount)
        {
            uint count = 0;

            var dc = context.DeviceContext;

            foreach (var matData in drawingData.IterateMaterials())
            {
                string materialName = matData.MaterialName;
                var meshMaterial = matData.MeshMaterial;
                string meshName = matData.MeshName;
                var mesh = matData.Mesh;

                Game.Logger.WriteTrace(this, $"{nameof(ModelInstanced)}.{Name} - {nameof(DrawShadowMesh)}: {meshName}. Index {startInstanceLocation} Length {instancesToDraw}.");

                var drawer = context.ShadowMap?.GetDrawer(mesh, true, meshMaterial.Material.IsTransparent);
                if (drawer == null)
                {
                    continue;
                }

                if (!UpdateIndependentTransforms(dc, meshName, cullInstanceList, cullInstancingData, instancingCount))
                {
                    //Instancing buffer could not be updated: skip this material instead of drawing stale transforms
                    continue;
                }

                drawer.UpdateCastingLight(context);

                var materialState = new BuiltInDrawerMaterialState
                {
                    Material = meshMaterial,
                    UseAnisotropic = false,
                    TextureIndex = 0,
                    TintColor = Color4.White,
                };
                drawer.UpdateMaterial(dc, materialState);

                Game.Logger.WriteTrace(this, $"{nameof(ModelInstanced)}.{Name} - {nameof(DrawShadowMesh)}: {meshName}.{materialName} Index {startInstanceLocation} Length {instancesToDraw}.");
                if (drawer.Draw(dc, [mesh], instancesToDraw, startInstanceLocation))
                {
                    count += mesh.Count;
                }
            }

            return count;
        }

        /// <inheritdoc/>
        public override bool Draw(DrawContext context)
        {
            if (!Visible)
            {
                return false;
            }

            if (!InstancingBuffer.Ready)
            {
                MarkWriteError($"Instancing buffer is not ready for drawing (buffer description index: {InstancingBuffer.BufferDescriptionIndex})");

                return false;
            }

            if (!cullInstances.TryGetValue(0, out var cullInstanceList))
            {
                return false;
            }

            var cullInstanceData = ArrayPool<VertexInstancingData>.Shared.Rent(cullInstanceList.Length);
            int instancingCount = PrepareInstancingBuffer(cullInstanceList, context.Camera.Position, cullInstanceData);
            Game.Logger.WriteTrace(this, $"{nameof(ModelInstanced)}.{Name} - {nameof(Draw)} WriteInstancingData: BufferDescriptionIndex {InstancingBuffer.BufferDescriptionIndex} BufferOffset {InstancingBuffer.BufferOffset} {context.DrawerMode}");
            try
            {
                if (!Game.WriteInstancingData(context.DeviceContext, InstancingBuffer, cullInstanceData.AsSpan(0, instancingCount)))
                {
                    //Instancing buffer could not be updated: drawing now would place instances with stale transforms
                    MarkWriteError("Instancing buffer write failed during drawing: instances would be drawn with stale transforms");

                    return false;
                }
                return DrawInstances(context, cullInstanceList, cullInstanceData, instancingCount);
            }
            finally
            {
                ArrayPool<VertexInstancingData>.Shared.Return(cullInstanceData);
            }
        }
        /// <summary>
        /// Draw
        /// </summary>
        /// <param name="context">Context</param>
        /// <param name="cullInstanceList">Cull instance list</param>
        /// <param name="cullInstancingData">Cull instances data</param>
        private bool DrawInstances(DrawContext context, ModelInstance[] cullInstanceList, VertexInstancingData[] cullInstancingData, int instancingCount)
        {
            uint count = 0;
            uint instanceCount = 0;
            independentTransformsMesh = null;

            uint maxCount = GetMaxCount();

            //Render by level of detail
            for (int l = 1; l < (int)LevelOfDetail.Minimum + 1; l *= 2)
            {
                if (maxCount <= 0) break;

                LevelOfDetail lod = (LevelOfDetail)l;

                //Find the instances of this LOD without allocating
                int lodCount = 0;
                int firstIndex = -1;
                for (int i = 0; i < cullInstanceList.Length; i++)
                {
                    var instance = cullInstanceList[i];
                    if (instance == null || instance.LevelOfDetail != lod) continue;

                    if (firstIndex < 0) firstIndex = i;
                    lodCount++;
                }
                if (lodCount == 0) continue;

                var drawingData = GetDrawingData(lod);
                if (drawingData == null) continue;

                uint startInstanceLocation = (uint)firstIndex + InstancingBuffer.BufferOffset;
                uint instancesToDraw = Math.Min(maxCount, (uint)lodCount);
                if (instancesToDraw <= 0)
                {
                    continue;
                }

                maxCount -= instancesToDraw;
                instanceCount += instancesToDraw;

                uint dCount = DrawMesh(context, drawingData, cullInstanceList, cullInstancingData, instancesToDraw, startInstanceLocation, instancingCount);
                dCount *= instancesToDraw;

                count += dCount;
            }

            return count > 0;
        }
        /// <summary>
        /// Draws a mesh with a geometry drawer
        /// </summary>
        /// <param name="context">Context</param>
        /// <param name="drawingData">Drawing data</param>
        /// <param name="cullInstanceList">Cull instance list</param>
        /// <param name="cullInstancingData">Cull instances data</param>
        /// <param name="instancesToDraw">Instance buffer length</param>
        /// <param name="startInstanceLocation">Instance buffer index</param>
        /// <returns>Returns the number of drawn triangles</returns>
        private uint DrawMesh(DrawContext context, DrawingData drawingData, ModelInstance[] cullInstanceList, VertexInstancingData[] cullInstancingData, uint instancesToDraw, uint startInstanceLocation, int instancingCount)
        {
            uint count = 0;

            var dc = context.DeviceContext;

            foreach (var matData in drawingData.IterateMaterials())
            {
                string materialName = matData.MaterialName;
                var meshMaterial = matData.MeshMaterial;
                string meshName = matData.MeshName;
                var mesh = matData.Mesh;

                Game.Logger.WriteTrace(this, $"{nameof(ModelInstanced)}.{Name} - {nameof(DrawMesh)}: {meshName}. Index {startInstanceLocation} Length {instancesToDraw}. {context.DrawerMode}");

                bool draw = context.ValidateDraw(BlendMode, meshMaterial.Material.IsTransparent);
                if (!draw)
                {
                    Game.Logger.WriteTrace(this, $"{nameof(ModelInstanced)}.{Name} - {nameof(DrawMesh)}: {meshName}.{materialName} discard => BlendMode {BlendMode}");
                    continue;
                }

                var drawer = BuiltInDrawer.GetDrawer(context.DrawerMode, mesh, true);
                if (drawer == null)
                {
                    continue;
                }

                if (!UpdateIndependentTransforms(dc, meshName, cullInstanceList, cullInstancingData, instancingCount))
                {
                    //Instancing buffer could not be updated: skip this material instead of drawing stale transforms
                    continue;
                }

                var materialState = new BuiltInDrawerMaterialState
                {
                    Material = meshMaterial,
                    UseAnisotropic = UseAnisotropicFiltering,
                    TextureIndex = 0,
                    TintColor = Color4.White,
                };
                drawer.UpdateMaterial(dc, materialState);

                Game.Logger.WriteTrace(this, $"{nameof(ModelInstanced)}.{Name} - {nameof(DrawMesh)}: {meshName}.{materialName} Index {startInstanceLocation} Length {instancesToDraw}");
                if (drawer.Draw(dc, [mesh], instancesToDraw, startInstanceLocation))
                {
                    count += mesh.Count;
                }
            }

            return count;
        }

        /// <summary>
        /// Set instance positions
        /// </summary>
        /// <param name="positions">New positions</param>
        public void SetPositions(Vector3[] positions)
        {
            ArgumentNullException.ThrowIfNull(positions);

            if (positions.Length == 0 || !(instancesAll?.Length > 0))
            {
                return;
            }

            for (int i = 0; i < instancesAll.Length; i++)
            {
                var instance = instancesAll[i];

                if (i < positions.Length)
                {
                    instance.Manipulator.SetPosition(positions[i]);
                    instance.Active = true;
                    instance.Visible = true;
                }
                else
                {
                    instance.Active = false;
                    instance.Visible = false;
                }
            }
        }
        /// <summary>
        /// Sets instance transforms
        /// </summary>
        /// <param name="transforms">Transform matrix list</param>
        public void SetTransforms(Matrix4x4[] transforms)
        {
            ArgumentNullException.ThrowIfNull(transforms);

            if (transforms.Length == 0 || !(instancesAll?.Length > 0))
            {
                return;
            }

            for (int i = 0; i < instancesAll.Length; i++)
            {
                var instance = instancesAll[i];

                if (i < transforms.Length)
                {
                    instance.Manipulator.SetTransform(transforms[i]);
                    instance.Active = true;
                    instance.Visible = true;
                }
                else
                {
                    instance.Active = false;
                    instance.Visible = false;
                }
            }
        }
        /// <summary>
        /// Gets the instance list
        /// </summary>
        /// <returns>Returns an array with the instance list</returns>
        public ModelInstance[] GetInstances()
        {
            return [.. instancesAll];
        }
        /// <inheritdoc/>
        public T[] GetComponents<T>()
        {
            ArgumentNullException.ThrowIfNull(instancesAll);

            int count = 0;
            foreach (var instance in instancesAll)
            {
                if (instance != null && instance.Visible && instance is T)
                {
                    count++;
                }
            }
            if (count == 0) return [];

            var components = new T[count];
            int index = 0;
            foreach (var instance in instancesAll)
            {
                if (instance != null && instance.Visible && instance is T component)
                {
                    components[index++] = component;
                }
            }
            return components;
        }

        /// <summary>
        /// Gets the instances bounding sphere list
        /// </summary>
        /// <param name="refresh">Sets if the cache must be refreshed or not</param>
        public BoundingSphere[] GetBoundingSpheres(bool refresh = false)
        {
            var instances = GetInstances();
            if (instances.Length == 0) return [];

            BoundingSphere[] res = new BoundingSphere[instances.Length];
            for (int i = 0; i < instances.Length; i++)
            {
                res[i] = instances[i].GetBoundingSphere(refresh);
            }
            return res;
        }
        /// <summary>
        /// Gets the instances bounding box list
        /// </summary>
        /// <param name="refresh">Sets if the cache must be refreshed or not</param>
        public BoundingBox[] GetBoundingBoxes(bool refresh = false)
        {
            var instances = GetInstances();
            if (instances.Length == 0) return [];

            BoundingBox[] res = new BoundingBox[instances.Length];
            for (int i = 0; i < instances.Length; i++)
            {
                res[i] = instances[i].GetBoundingBox(refresh);
            }
            return res;
        }
        /// <summary>
        /// Gets the instances oriented bounding box list
        /// </summary>
        /// <param name="refresh">Sets if the cache must be refreshed or not</param>
        public OrientedBoundingBox[] GetOrientedBoundingBoxes(bool refresh = false)
        {
            var instances = GetInstances();
            if (instances.Length == 0) return [];

            OrientedBoundingBox[] res = new OrientedBoundingBox[instances.Length];
            for (int i = 0; i < instances.Length; i++)
            {
                res[i] = instances[i].GetOrientedBoundingBox(refresh);
            }
            return res;
        }

        /// <inheritdoc/>
        public override bool Cull(int cullIndex, ICullingVolume volume, out float distance)
        {
            distance = float.MaxValue;

            //Drop any stale culled instances so a later draw cannot reuse instances that are no longer visible
            if (instancesAll == null || instancesAll.Length == 0)
            {
                cullInstances.TryRemove(cullIndex, out _);
                return true;
            }

            //Local per call: culling actions run in parallel (EndScene executes the queued actions concurrently)
            List<(ModelInstance Instance, float Distance)> cullItems = new(instancesAll.Length);
            foreach (var instance in instancesAll)
            {
                if (instance == null || !instance.Visible || instance.LevelOfDetail == LevelOfDetail.None) continue;

                if (!instance.Cull(cullIndex, volume, out float instanceDistance))
                {
                    cullItems.Add((instance, instanceDistance));
                }
            }

            if (cullItems.Count == 0)
            {
                cullInstances.TryRemove(cullIndex, out _);
                return true;
            }

            cullItems.Sort(static (left, right) => left.Distance.CompareTo(right.Distance));
            var data = new ModelInstance[cullItems.Count];
            for (int i = 0; i < cullItems.Count; i++)
            {
                data[i] = cullItems[i].Instance;
            }

            cullInstances.AddOrUpdate(cullIndex, data, (k, v) => data);
            distance = cullItems[0].Distance;
            return false;
        }

        /// <inheritdoc/>
        public IGameState GetState()
        {
            var instances = instancesAll ?? [];
            var instanceStates = new IGameState[instances.Length];
            for (int i = 0; i < instanceStates.Length; i++)
            {
                instanceStates[i] = instances[i]?.GetState();
            }

            return new ModelInstancedState
            {
                Name = Name,
                Active = Active,
                Visible = Visible,
                Usage = Usage,
                ProcessingLayer = ProcessingLayer,
                OwnerId = Owner?.Name,

                MaximumCount = MaximumCount,
                Instances = instanceStates,
            };
        }
        /// <inheritdoc/>
        public void SetState(IGameState state)
        {
            if (state is not ModelInstancedState modelInstancedState)
            {
                return;
            }

            Name = modelInstancedState.Name;
            Active = modelInstancedState.Active;
            Visible = modelInstancedState.Visible;
            Usage = modelInstancedState.Usage;
            ProcessingLayer = modelInstancedState.ProcessingLayer;
            Owner = Scene.Components.ById(modelInstancedState.OwnerId);
            MaximumCount = modelInstancedState.MaximumCount;

            int idx = 0;
            foreach (var instanceState in modelInstancedState.Instances)
            {
                instancesAll[idx++].SetState(instanceState);
            }
        }
    }
}
