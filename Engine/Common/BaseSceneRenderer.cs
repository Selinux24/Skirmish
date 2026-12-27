#if DEBUG
using System.Diagnostics;
#endif
using Engine.BuiltIn.Components.ShadowMapping;
using Engine.BuiltIn.Drawers;
using Engine.BuiltIn.Drawers.PostProcess;
using Engine.Mathematics;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Engine.Common
{
    using Format = Vortice.DXGI.Format;

    /// <summary>
    /// Base scene renderer
    /// </summary>
    public abstract class BaseSceneRenderer : ISceneRenderer
    {
        #region Helper Structs & Classes

        /// <summary>
        /// Render targets
        /// </summary>
        protected enum Targets
        {
            /// <summary>
            /// Objects target
            /// </summary>
            /// <remarks>
            /// All scene objects and their post-processing effects are drawn to this target
            /// </remarks>
            Objects,
            /// <summary>
            /// UI target
            /// </summary>
            /// <remarks>
            /// All user interface components and their post-processing effects are drawn to this target
            /// </remarks>
            UI,
            /// <summary>
            /// Results target
            /// </summary>
            Result,
            /// <summary>
            /// Screen
            /// </summary>
            Screen,
        }
        /// <summary>
        /// Render target parameters
        /// </summary>
        protected struct RenderTargetParameters
        {
            /// <summary>
            /// Render target
            /// </summary>
            public Targets Target { get; set; }
            /// <summary>
            /// Clears the render target using the <see cref="ClearRTColor"/> value
            /// </summary>
            public bool ClearRT { get; set; }
            /// <summary>
            /// Render target clear color
            /// </summary>
            public Color4 ClearRTColor { get; set; }
            /// <summary>
            /// Clears the depth buffer
            /// </summary>
            public bool ClearDepth { get; set; }
            /// <summary>
            /// Clears the stencil buffer
            /// </summary>
            public bool ClearStencil { get; set; }
        }
        /// <summary>
        /// Post-processing target state data
        /// </summary>
        struct PostProcessingStateData()
        {
            /// <summary>
            /// Render pass
            /// </summary>
            public RenderPass RenderPass = RenderPass.None;
            /// <summary>
            /// Post-process state
            /// </summary>
            public BuiltInPostProcessState State = BuiltInPostProcessState.Empty;
            /// <summary>
            /// Effect list
            /// </summary>
            public (int Effect, int TargetIndex)[] Effects = [];
        }
        /// <summary>
        /// Comparer that delegates to a comparison method with a mutable cull index,
        /// avoids allocating a closure on every sort
        /// </summary>
        private sealed class CullIndexComparer(Func<int, IDrawable, IDrawable, int> comparison) : IComparer<IDrawable>
        {
            private readonly Func<int, IDrawable, IDrawable, int> comparison = comparison;
            private int cullIndex;

            public void SetCullIndex(int cullIndex)
            {
                this.cullIndex = cullIndex;
            }
            public int Compare(IDrawable x, IDrawable y) => comparison(cullIndex, x, y);
        }
        /// <summary>
        /// Reusable draw state of a single draw stream: layer groups, opaque/transparent buffers and their sorters.
        /// Each stream (objects, UI, ...) owns one instance, so streams running in parallel never share mutable state
        /// </summary>
        /// <remarks>
        /// Constructor
        /// </remarks>
        /// <param name="renderer">Renderer that provides the component ordering and the cull data</param>
        internal sealed class DrawStream(BaseSceneRenderer renderer)
        {
            private readonly BaseSceneRenderer renderer = renderer;
            private readonly CullIndexComparer opaqueComparer = new(renderer.SortOpaques);
            private readonly CullIndexComparer transparentComparer = new(renderer.SortTransparents);

            /// <summary>
            /// Layer groups cache of this stream
            /// </summary>
            public LayerGroupCache Groups { get; } = new();
            /// <summary>
            /// Reusable buffer for opaque components, avoids per-frame allocations
            /// </summary>
            public List<IDrawable> Opaques { get; } = [];
            /// <summary>
            /// Reusable buffer for transparent components, avoids per-frame allocations
            /// </summary>
            public List<IDrawable> Transparents { get; } = [];
            /// <summary>
            /// Reusable buffer for post-resolve components (opaque drawables flagged as PostResolve), avoids per-frame allocations
            /// </summary>
            public List<IDrawable> PostResolves { get; } = [];

            /// <summary>
            /// Fills the opaque buffer with the non-culled opaque components and sorts them (nearest first)
            /// </summary>
            /// <param name="cullIndex">Cull index</param>
            /// <param name="components">Component list</param>
            public void FillOpaques(int cullIndex, IDrawable[] components)
            {
                var opaques = Opaques;
                opaques.Clear();

                foreach (var c in components)
                {
                    if (c is null)
                    {
                        continue;
                    }

                    if (!c.BlendMode.HasFlag(BlendModes.Opaque))
                    {
                        continue;
                    }

                    if (c.PostResolve)
                    {
                        continue;
                    }

                    if (c is ICullable cull && renderer.cullManager.GetCullValue(cullIndex, cull).Culled)
                    {
                        continue;
                    }

                    opaques.Add(c);
                }

                SortOpaques(cullIndex);
            }
            /// <summary>
            /// Sorts the opaque buffer (nearest first)
            /// </summary>
            /// <param name="cullIndex">Cull index</param>
            private void SortOpaques(int cullIndex)
            {
                if (Opaques.Count > 1)
                {
                    opaqueComparer.SetCullIndex(cullIndex);
                    Opaques.Sort(opaqueComparer);
                }
            }
            /// <summary>
            /// Fills the transparent buffer with the non-culled transparent components and sorts them (far first)
            /// </summary>
            /// <param name="cullIndex">Cull index</param>
            /// <param name="components">Component list</param>
            public void FillTransparents(int cullIndex, IDrawable[] components)
            {
                var transparents = Transparents;
                transparents.Clear();

                foreach (var c in components)
                {
                    if (c is null)
                    {
                        continue;
                    }

                    if (!c.BlendMode.HasFlag(BlendModes.Alpha) && !c.BlendMode.HasFlag(BlendModes.Transparent))
                    {
                        continue;
                    }

                    if (c is ICullable cull && renderer.cullManager.GetCullValue(cullIndex, cull).Culled)
                    {
                        continue;
                    }

                    transparents.Add(c);
                }

                SortTransparents(cullIndex);
            }
            /// <summary>
            /// Sorts the transparent buffer (far first)
            /// </summary>
            /// <param name="cullIndex">Cull index</param>
            private void SortTransparents(int cullIndex)
            {
                if (Transparents.Count > 1)
                {
                    transparentComparer.SetCullIndex(cullIndex);
                    Transparents.Sort(transparentComparer);
                }
            }
            /// <summary>
            /// Fills the post-resolve buffer with the non-culled opaque components flagged as post-resolve.
            /// These are drawn after the scene objects resolve blit so they can sample the resolved opaque scene.
            /// No sorting is needed: depth testing resolves their order
            /// </summary>
            /// <param name="cullIndex">Cull index</param>
            /// <param name="components">Component list</param>
            public void FillPostResolves(int cullIndex, IDrawable[] components)
            {
                var postResolves = PostResolves;
                postResolves.Clear();

                foreach (var c in components)
                {
                    if (c is null)
                    {
                        continue;
                    }

                    if (!c.BlendMode.HasFlag(BlendModes.Opaque) || !c.PostResolve)
                    {
                        continue;
                    }

                    if (c is ICullable cull && renderer.cullManager.GetCullValue(cullIndex, cull).Culled)
                    {
                        continue;
                    }

                    postResolves.Add(c);
                }
            }
        }

        /// <summary>
        /// Selects which draw batches are included in a result components pass
        /// </summary>
        [Flags]
        public enum DrawBatches
        {
            /// <summary>No batches</summary>
            None = 0,
            /// <summary>Opaque batch</summary>
            Opaques = 1,
            /// <summary>Transparent batch</summary>
            Transparents = 2,
            /// <summary>Post-resolve batch: drawn after the scene objects resolve blit</summary>
            PostResolves = 4,
            /// <summary>All batches</summary>
            All = Opaques | Transparents | PostResolves,
        }

        #endregion

        /// <summary>
        /// Directional shadows pass string
        /// </summary>
        private const string strShadowsDirectionalPass = "Directional light pass";
        /// <summary>
        /// Spot shadows pass string
        /// </summary>
        private const string strShadowsSpotPass = "Spot light pass";
        /// <summary>
        /// Point shadows pass string
        /// </summary>
        private const string strShadowsPointPass = "Point light pass";
        /// <summary>
        /// Merge to screen pass string
        /// </summary>
        private const string strMergeScreenPass = "Merge to Screen pass";

        /// <summary>
        /// Directional shadows pass index
        /// </summary>
        protected const int ShadowsDirectionalPass = 0;
        /// <summary>
        /// Spot shadows pass index
        /// </summary>
        protected const int ShadowsSpotPass = 1;
        /// <summary>
        /// Point shadows pass index
        /// </summary>
        protected const int ShadowsPointPass = 2;
        /// <summary>
        /// Merge to screen pass index
        /// </summary>
        protected const int MergeScreenPass = 3;
        /// <summary>
        /// Next free pass index
        /// </summary>
        protected const int NextPass = 4;
        /// <summary>
        /// Cull index for objects
        /// </summary>
        protected const int CullObjects = 0;
        /// <summary>
        /// Cull index for UI components
        /// </summary>
        protected const int CullUI = 1;
        /// <summary>
        /// First cull index for shadows
        /// </summary>
        protected const int CullShadows = 2;

        /// <summary>
        /// Post-processing objects drawer
        /// </summary>
        private readonly BuiltInPostProcessingDrawer processingDrawerObjects = null;
        /// <summary>
        /// Post-processing UI drawer
        /// </summary>
        private readonly BuiltInPostProcessingDrawer processingDrawerUI = null;
        /// <summary>
        /// Post-processing results drawer
        /// </summary>
        private readonly BuiltInPostProcessingDrawer processingDrawerFinal = null;
        /// <summary>
        /// Post-processing ambient occlusion phase drawer. Separate instance so the AO phase does not share constant buffer/pixel shader state with the remaining-effects phase (they run as parallel actions).
        /// </summary>
        private readonly BuiltInPostProcessingDrawer processingDrawerAO = null;
        /// <summary>
        /// Scene objects resolve blit drawer. Separate instance so the resolve phase does not share drawer state with the post-processing drawers (they run as parallel actions).
        /// </summary>
        private readonly BuiltInPostProcessingDrawer processingDrawerResolve = null;
        /// <summary>
        /// Scene objects target
        /// </summary>
        private readonly RenderTarget sceneObjectsTarget = null;
        /// <summary>
        /// Scene objects resolve target: copy of the scene objects target taken before post-resolve drawables run, so they can sample the resolved opaque scene as a texture
        /// </summary>
        private readonly RenderTarget sceneObjectsResolveTarget = null;
        /// <summary>
        /// Planar reflection target: the opaque scene rendered from a mirrored camera, sampled by post-resolve drawables (water)
        /// </summary>
        private readonly RenderTarget planarReflectionTarget = null;
        /// <summary>
        /// Scene UI target
        /// </summary>
        private readonly RenderTarget sceneUITarget = null;
        /// <summary>
        /// Scene results target
        /// </summary>
        private readonly RenderTarget sceneResultsTarget = null;

        /// <summary>
        /// First post-processing render target
        /// </summary>
        private readonly RenderTarget postProcessingTarget0 = null;
        /// <summary>
        /// Second post-processing render target
        /// </summary>
        private readonly RenderTarget postProcessingTarget1 = null;
        /// <summary>
        /// Ambient occlusion render target
        /// </summary>
        private RenderTarget ambientOcclusionTarget = null;
        /// <summary>
        /// Ambient occlusion temporal accumulation ping-pong history targets
        /// </summary>
        private RenderTarget aoHistoryA = null;
        private RenderTarget aoHistoryB = null;
        /// <summary>
        /// True when aoHistoryA is the write (current) history target
        /// </summary>
        private bool aoHistoryInA = true;
        /// <summary>
        /// True when there is a valid AO history to blend
        /// </summary>
        private bool aoHistoryValid = false;
        /// <summary>
        /// True when sceneObjectsResolveTarget holds a valid copy of the current frame's scene objects target
        /// </summary>
        protected bool sceneObjectsResolveValid = false;
        /// <summary>
        /// True when planarReflectionTarget holds the current frame's planar reflection
        /// </summary>
        private bool planarReflectionValid = false;
        /// <summary>
        /// True while draining planar reflection requests; the mirrored view reverses winding,
        /// so rasterizer culling is inverted (front faces) during those draws
        /// </summary>
        private bool planarReflectionDrawing = false;
        /// <summary>
        /// Pending planar reflection requests (components + mirrored camera), enqueued from the update phase and drained on the main thread
        /// </summary>
        private readonly ConcurrentQueue<(IDrawable[] components, Camera camera)> planarReflectionRequests = new();
        /// <summary>
        /// Previous frame view projection (row-major), used to reproject the AO history
        /// </summary>
        private Matrix4x4 aoPreviousViewProjection = Matrix4x4.Identity;
        /// <summary>
        /// Ambient occlusion drawer
        /// </summary>
        private BuiltInAmbientOcclusion ambientOcclusionDrawer = null;
        /// <summary>
        /// Post-processing effects list
        /// </summary>
        private readonly List<PostProcessingStateData> postProcessingEffects = [];

        /// <summary>
        /// Deferred context list
        /// </summary>
        private readonly List<IEngineDeviceContext> deferredContextList = [];
        /// <summary>
        /// Pass list
        /// </summary>
        private readonly List<PassContext> passLists = [];
        /// <summary>
        /// Command list
        /// </summary>
        private readonly ConcurrentBag<(IEngineCommandList Command, int Order)> commandList = [];
        /// <summary>
        /// Action queue
        /// </summary>
        private readonly ConcurrentBag<Action> actions = [];

        /// <summary>
        /// Update materials palette flag
        /// </summary>
        private bool updateMaterialsPalette;
        /// <summary>
        /// Material palette resource
        /// </summary>
        private EngineShaderResourceView materialPalette;
        /// <summary>
        /// Material palette width
        /// </summary>
        private uint materialPaletteWidth;

        /// <summary>
        /// Update animation palette flag
        /// </summary>
        private bool updateAnimationsPalette;
        /// <summary>
        /// Animation palette resource
        /// </summary>
        private EngineShaderResourceView animationPalette;
        /// <summary>
        /// Animation palette width
        /// </summary>
        private uint animationPaletteWidth;

#if DEBUG
        /// <summary>
        /// Shadow mapping stats dictionary
        /// </summary>
        private readonly Dictionary<string, double> shadowMappingDict = [];
#endif

        /// <summary>
        /// Shadow map size
        /// </summary>
        protected const int DirectionalShadowMapSize = 1024 * 4;
        /// <summary>
        /// Maximum number of directional shadow maps
        /// </summary>
        protected const int MaxDirectionalShadowMaps = 1;
        /// <summary>
        /// Maximum number of cascade shadow maps per directional light
        /// </summary>
        protected const int MaxDirectionalCascadeShadowMaps = 3;

        /// <summary>
        /// Cubic shadow map size
        /// </summary>
        protected const int CubicShadowMapSize = 1024;
        /// <summary>
        /// Maximum number of cubic shadow maps
        /// </summary>
        protected const int MaxCubicShadows = 16;

        /// <summary>
        /// Spot light shadow map size
        /// </summary>
        protected const int SpotShadowMapSize = 1024;
        /// <summary>
        /// Max spot shadows
        /// </summary>
        protected const int MaxSpotShadows = 16;

        /// <summary>
        /// Shadow mapper for directional lights
        /// </summary>
        protected IShadowMap ShadowMapperDirectional { get; }
        /// <summary>
        /// Cube shadow mapper for point lights
        /// </summary>
        protected IShadowMap ShadowMapperPoint { get; }
        /// <summary>
        /// Shadow mapper for spot lights
        /// </summary>
        protected IShadowMap ShadowMapperSpot { get; }

        /// <summary>
        /// Scene
        /// </summary>
        protected Scene Scene;
        /// <summary>
        /// Renderer width
        /// </summary>
        protected uint Width;
        /// <summary>
        /// Renderer height
        /// </summary>
        protected uint Height;
        /// <summary>
        /// Cull manager
        /// </summary>
        protected SceneCullManager cullManager = null;
        /// <summary>
        /// Directional shadow map
        /// </summary>
        protected EngineShaderResourceView ShadowMapDirectional
        {
            get
            {
                return ShadowMapperDirectional.DepthMapTexture;
            }
        }
        /// <summary>
        /// Point lights shadow map
        /// </summary>
        protected EngineShaderResourceView ShadowMapPoint
        {
            get
            {
                return ShadowMapperPoint.DepthMapTexture;
            }
        }
        /// <summary>
        /// Spot lights shadow map
        /// </summary>
        protected EngineShaderResourceView ShadowMapSpot
        {
            get
            {
                return ShadowMapperSpot.DepthMapTexture;
            }
        }
        /// <summary>
        /// Gets or sets whether the renderer was updated
        /// </summary>
        protected bool Updated { get; set; }

        /// <inheritdoc/>
        public bool PostProcessingEnabled
        {
            get
            {
                if (PostProcessingObjectsEffects?.Ready is true)
                {
                    return true;
                }

                if (PostProcessingUIEffects?.Ready is true)
                {
                    return true;
                }

                if (PostProcessingFinalEffects?.Ready is true)
                {
                    return true;
                }

                return false;
            }
        }
        /// <inheritdoc/>
        public BuiltInPostProcessState PostProcessingObjectsEffects { get; set; } = BuiltInPostProcessState.Empty;
        /// <inheritdoc/>
        public BuiltInPostProcessState PostProcessingUIEffects { get; set; } = BuiltInPostProcessState.Empty;
        /// <inheritdoc/>
        public BuiltInPostProcessState PostProcessingFinalEffects { get; set; } = BuiltInPostProcessState.Empty;

        /// <summary>
        /// Gets first normal texture size for the specified pixel count
        /// </summary>
        /// <param name="pixelCount">Pixel count</param>
        /// <returns>Returns the texture size</returns>
        protected static uint GetTextureSize(int pixelCount)
        {
            uint texWidth = (uint)MathF.Sqrt(pixelCount) + 1;
            uint texHeight = 1;
            while (texHeight < texWidth)
            {
                texHeight <<= 1;
            }

            return texHeight;
        }
        /// <summary>
        /// Executes the specified action list in parallel
        /// </summary>
        /// <param name="actionList">Action list</param>
        protected static bool ExecuteParallel(params Action[] actionList)
        {
            return ExecuteParallel(actionList.AsEnumerable());
        }
        /// <summary>
        /// Executes the specified action list in parallel
        /// </summary>
        /// <param name="actionList">Action list</param>
        protected static bool ExecuteParallel(IEnumerable<Action> actionList)
        {
            ParallelOptions options = new()
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
            };

            var res = Parallel.ForEach(actionList, options, action => action.Invoke());

            return res.IsCompleted;
        }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="scene">Scene</param>
        protected BaseSceneRenderer(Scene scene)
        {
            Scene = scene;

            // Directional shadow mapper
            ShadowMapperDirectional = new ShadowMapCascade(
                scene,
                "Directional Shadow Mapper",
                DirectionalShadowMapSize,
                MaxDirectionalCascadeShadowMaps, MaxDirectionalShadowMaps,
                scene.GameEnvironment.CascadeShadowMapsDistances)
            {
                HighResolutionMap = true
            };

            // Point shadow mapper
            ShadowMapperPoint = new ShadowMapPoint(
                scene,
                "Point Shadow Mapper",
                CubicShadowMapSize, CubicShadowMapSize,
                MaxCubicShadows)
            {
                HighResolutionMap = true
            };

            // Spot shadow mapper
            ShadowMapperSpot = new ShadowMapSpot(
                scene,
                "Spot Shadow Mapper",
                SpotShadowMapSize, SpotShadowMapSize,
                MaxSpotShadows)
            {
                HighResolutionMap = true
            };

            cullManager = new SceneCullManager();

            const Format targetFormat = Format.R32G32B32A32_Float;

            sceneObjectsTarget = new RenderTarget(scene.Game, "SceneObjectsTarget", targetFormat, false, 1);
            sceneObjectsResolveTarget = new RenderTarget(scene.Game, "SceneObjectsResolveTarget", targetFormat, false, 1);
            planarReflectionTarget = new RenderTarget(scene.Game, "PlanarReflectionTarget", targetFormat, false, 1);
            sceneUITarget = new RenderTarget(scene.Game, "SceneUITarget", targetFormat, false, 1);
            sceneResultsTarget = new RenderTarget(scene.Game, "SceneResultsTarget", targetFormat, false, 1);

            postProcessingTarget0 = new RenderTarget(scene.Game, "PostProcessingTargetA", targetFormat, false, 1);
            postProcessingTarget1 = new RenderTarget(scene.Game, "PostProcessingTargetB", targetFormat, false, 1);
            processingDrawerObjects = new BuiltInPostProcessingDrawer(scene.Game);
            processingDrawerUI = new BuiltInPostProcessingDrawer(scene.Game);
            processingDrawerFinal = new BuiltInPostProcessingDrawer(scene.Game);
            processingDrawerAO = new BuiltInPostProcessingDrawer(scene.Game);
            processingDrawerResolve = new BuiltInPostProcessingDrawer(scene.Game);

            updateMaterialsPalette = true;
            updateAnimationsPalette = true;
        }
        /// <summary>
        /// Destructor
        /// </summary>
        ~BaseSceneRenderer()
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
                ShadowMapperDirectional.Dispose();
                ShadowMapperPoint.Dispose();
                ShadowMapperSpot.Dispose();

                sceneObjectsTarget.Dispose();
                sceneObjectsResolveTarget.Dispose();
                planarReflectionTarget.Dispose();
                sceneUITarget.Dispose();
                sceneResultsTarget.Dispose();
                postProcessingTarget0.Dispose();
                postProcessingTarget1.Dispose();
                ambientOcclusionTarget?.Dispose();
                aoHistoryA?.Dispose();
                aoHistoryB?.Dispose();

                deferredContextList.ForEach(dc => dc.Dispose());
                deferredContextList.Clear();
            }
        }

        /// <inheritdoc/>
        public virtual void Resize()
        {
            sceneObjectsTarget.Resize();
            sceneObjectsResolveTarget.Resize();
            planarReflectionTarget.Resize();
            sceneUITarget.Resize();
            sceneResultsTarget.Resize();
            postProcessingTarget0.Resize();
            postProcessingTarget1.Resize();
            ambientOcclusionTarget?.Resize();
            aoHistoryA?.Resize();
            aoHistoryB?.Resize();
            aoHistoryValid = false;
            sceneObjectsResolveValid = false;
            planarReflectionValid = false;

            processingDrawerObjects.Resize();
            processingDrawerUI.Resize();
            processingDrawerFinal.Resize();
            processingDrawerAO.Resize();
            processingDrawerResolve.Resize();
            ambientOcclusionDrawer?.Resize();
        }

        /// <inheritdoc/>
        public virtual EngineShaderResourceView GetResource(SceneRendererResults result)
        {
            if (result == SceneRendererResults.ShadowMapDirectional) return ShadowMapDirectional;
            if (result == SceneRendererResults.ShadowMapPoint) return ShadowMapPoint;
            if (result == SceneRendererResults.ShadowMapSpot) return ShadowMapSpot;
            if (result == SceneRendererResults.SceneObjectsResolve && sceneObjectsResolveValid) return sceneObjectsResolveTarget.Texture;
            if (result == SceneRendererResults.PlanarReflection && planarReflectionValid) return planarReflectionTarget.Texture;
            return null;
        }

        /// <inheritdoc/>
        public void RenderToTarget(IDrawable[] components, SceneRendererResults target, Camera camera)
        {
            if (target != SceneRendererResults.PlanarReflection || components == null || components.Length == 0 || camera == null)
            {
                return;
            }

            //Queue the request: it runs on the main thread during EndScene, before the parallel draw phase,
            //so the reflection texture is valid when post-resolve drawables (water) sample it
            planarReflectionRequests.Enqueue((components, camera));
        }
        /// <summary>
        /// Tries to get the g-buffer textures required by the ambient occlusion effect
        /// </summary>
        /// <param name="positionTexture">World position texture</param>
        /// <param name="normalTexture">World normal texture</param>
        /// <param name="emissiveTexture">World emissive texture (g-buffer mat2), kept unaffected by AO</param>
        /// <returns>True if the textures are available</returns>
        protected virtual bool TryGetAmbientOcclusionSources(out EngineShaderResourceView positionTexture, out EngineShaderResourceView normalTexture, out EngineShaderResourceView emissiveTexture)
        {
            positionTexture = null;
            normalTexture = null;
            emissiveTexture = null;
            return false;
        }

        /// <inheritdoc/>
        public virtual void Update(IGameTime gameTime)
        {
            //Reset the scene objects resolve validity: this frame's resolve blit refreshes it
            sceneObjectsResolveValid = false;

            //Reset the planar reflection validity: this frame's mirrored pass refreshes it
            planarReflectionValid = false;

            //Get the update context
            var updateContext = GetUpdateContext(gameTime);

            //Cull lights
            Scene.Lights.Cull((IntersectionVolumeFrustum)Scene.Camera.Frustum, Scene.Camera.Position, Scene.GameEnvironment.LODDistanceLow);

            //Update active components
            var updatables = Scene.Components.Get<IUpdatable>(c => c.Active);
            if (updatables.Length != 0)
            {
                updatables
                    .AsParallel()
                    .WithDegreeOfParallelism(GameEnvironment.DegreeOfParalelism)
                    .ForAll(c => c.EarlyUpdate(updateContext));

                updatables
                    .AsParallel()
                    .WithDegreeOfParallelism(GameEnvironment.DegreeOfParalelism)
                    .ForAll(c => c.Update(updateContext));

                updatables
                    .AsParallel()
                    .WithDegreeOfParallelism(GameEnvironment.DegreeOfParalelism)
                    .ForAll(c => c.LateUpdate(updateContext));
            }

            Updated = true;
        }
        /// <summary>
        /// Updates the update context
        /// </summary>
        /// <param name="gameTime">Game time</param>
        protected virtual UpdateContext GetUpdateContext(IGameTime gameTime)
        {
            return new UpdateContext
            {
                GameTime = gameTime,
            };
        }

        /// <inheritdoc/>
        public abstract void Draw(IGameTime gameTime);
        /// <summary>
        /// Gets the immediate draw context
        /// </summary>
        /// <param name="drawMode">Draw mode</param>
        protected DrawContext GetImmediateDrawContext(DrawerModes drawMode)
        {
            return new()
            {
                Name = $"{drawMode} immediate context.",

                DrawerMode = drawMode,

                //Scene data
                GameTime = Scene.Game.GameTime,
                Form = Scene.Game.Form,
                Camera = Scene.Camera,
                Lights = Scene.Lights,
                LevelOfDetail = Scene.GameEnvironment.GetLODDistances(),

                //Shadow mappers
                ShadowMapDirectional = ShadowMapperDirectional,
                ShadowMapPoint = ShadowMapperPoint,
                ShadowMapSpot = ShadowMapperSpot,

                //Pass context
                PassContext = new()
                {
                    Name = "Immediate",
                    PassIndex = -1,
                    DeviceContext = Scene.Game.Graphics.ImmediateContext,
                },
            };
        }
        /// <summary>
        /// Gets a deferred draw context
        /// </summary>
        /// <param name="passIndex">Pass index</param>
        /// <param name="drawMode">Draw mode</param>
        protected DrawContext GetDeferredDrawContext(int passIndex, string name, DrawerModes drawMode)
        {
            var passContext = passLists[passIndex];
            passContext.DeviceContext.ClearState();

            return new DrawContext
            {
                Name = $"{name} pass[{passIndex}] {drawMode} context.",

                DrawerMode = drawMode,

                //Scene data
                GameTime = Scene.Game.GameTime,
                Form = Scene.Game.Form,
                Camera = Scene.Camera,
                Lights = Scene.Lights,
                LevelOfDetail = Scene.GameEnvironment.GetLODDistances(),

                //Shadow mappers
                ShadowMapDirectional = ShadowMapperDirectional,
                ShadowMapPoint = ShadowMapperPoint,
                ShadowMapSpot = ShadowMapperSpot,

                //Pass context
                PassContext = passContext,
            };
        }
        /// <summary>
        /// Gets per light draw context
        /// </summary>
        /// <param name="passIndex">Pass index</param>
        /// <param name="name">Name</param>
        /// <param name="shadowMapper">Shadow mapper</param>
        protected virtual DrawContextShadows GetPerLightDrawContext(int passIndex, string name, IShadowMap shadowMapper)
        {
            var passContext = passLists[passIndex];
            passContext.DeviceContext.ClearState();

            return new DrawContextShadows()
            {
                Name = $"{name} pass[{passIndex}] {shadowMapper.Name} context.",

                //Scene data
                Camera = Scene.Camera,

                //Shadow mapper
                ShadowMap = shadowMapper,

                //Pass context
                PassContext = passContext,
            };
        }

        /// <summary>
        /// Groups the components by processing layer, ordered by layer ascending
        /// </summary>
        /// <param name="components">Component list</param>
        /// <returns>Returns one component array per layer, in draw order</returns>
        /// <remarks>
        /// The scene renderers draw every layer as a group, opaques first and then
        /// transparents, so the layer grouping must keep all the components of a
        /// layer together regardless of their blend mode.
        /// </remarks>
        internal static List<IDrawable[]> GroupComponentsByLayer(IEnumerable<IDrawable> components)
        {
            var layers = new Dictionary<int, List<IDrawable>>();
            foreach (var component in components)
            {
                if (component == null)
                {
                    continue;
                }

                if (!layers.TryGetValue(component.Layer, out var layerComponents))
                {
                    layerComponents = [];
                    layers[component.Layer] = layerComponents;
                }

                layerComponents.Add(component);
            }

            var layerKeys = new List<int>(layers.Keys);
            layerKeys.Sort();

            var groups = new List<IDrawable[]>(layerKeys.Count);
            foreach (var layer in layerKeys)
            {
                groups.Add([.. layers[layer]]);
            }

            return groups;
        }
        /// <summary>
        /// Sorting opaque list comparer
        /// </summary>
        /// <param name="cullIndex">Cull index</param>
        /// <param name="c1">First component</param>
        /// <param name="c2">Second component</param>
        /// <returns>Returns sorting order (nearest first)</returns>
        protected virtual int SortOpaques(int cullIndex, IDrawable c1, IDrawable c2)
        {
            int res = c1.Layer.CompareTo(c2.Layer);

            if (res == 0)
            {
                res = c1.DepthEnabled.CompareTo(c2.DepthEnabled);
            }

            if (res == 0)
            {
                float d1 = float.MaxValue;
                if (c1 is ICullable cull1)
                {
                    d1 = cullManager.GetCullValue(cullIndex, cull1).Distance;
                }

                float d2 = float.MaxValue;
                if (c2 is ICullable cull2)
                {
                    d2 = cullManager.GetCullValue(cullIndex, cull2).Distance;
                }

                // Nearest first
                res = d1.CompareTo(d2);
            }

            if (res == 0)
            {
                res = c1.BlendMode.CompareTo(c2.BlendMode);
            }

            return res;
        }
        /// <summary>
        /// Sorting transparent list comparer
        /// </summary>
        /// <param name="cullIndex">Cull index</param>
        /// <param name="c1">First component</param>
        /// <param name="c2">Second component</param>
        /// <returns>Returns sorting order (far first)</returns>
        protected virtual int SortTransparents(int cullIndex, IDrawable c1, IDrawable c2)
        {
            int res = c1.Layer.CompareTo(c2.Layer);

            if (res == 0)
            {
                res = c1.DepthEnabled.CompareTo(c2.DepthEnabled);
            }

            if (res == 0)
            {
                float d1 = float.MaxValue;
                if (c1 is ICullable cull1)
                {
                    d1 = cullManager.GetCullValue(cullIndex, cull1).Distance;
                }

                float d2 = float.MaxValue;
                if (c2 is ICullable cull2)
                {
                    d2 = cullManager.GetCullValue(cullIndex, cull2).Distance;
                }

                // Far objects first
                res = -d1.CompareTo(d2);
            }

            if (res == 0)
            {
                res = c1.BlendMode.CompareTo(c2.BlendMode);
            }

            return res;
        }

        /// <inheritdoc/>
        public virtual void PrepareScene()
        {
            passLists.Clear();

            AddPassContext(ShadowsDirectionalPass, strShadowsDirectionalPass);
            AddPassContext(ShadowsSpotPass, strShadowsSpotPass);
            AddPassContext(ShadowsPointPass, strShadowsPointPass);
            AddPassContext(MergeScreenPass, strMergeScreenPass);
        }
        /// <summary>
        /// Adds a new pass to the pass list collection
        /// </summary>
        /// <param name="passIndex">Pass index</param>
        /// <param name="name">Pass name</param>
        protected void AddPassContext(int passIndex, string name)
        {
            if (passLists.Exists(c => c.PassIndex == passIndex))
            {
                return;
            }

            var dc = GetDeferredContext($"Deferred Context({name}.{passIndex})", passIndex);
            passLists.Add(new()
            {
                PassIndex = passIndex,
                Name = name,
                DeviceContext = dc,
            });
        }
        /// <summary>
        /// Creates a deferred context
        /// </summary>
        /// <param name="name">Pass name</param>
        /// <param name="passIndex">Pass index</param>
        private IEngineDeviceContext GetDeferredContext(string name, int passIndex)
        {
            var graphics = Scene.Game.Graphics;

            while (passIndex >= deferredContextList.Count)
            {
                deferredContextList.Add(graphics.CreateDeferredContext(name, passIndex));
            }

            return deferredContextList[passIndex];
        }
        /// <summary>
        /// Queues a command in the command list by order
        /// </summary>
        /// <param name="command">Command</param>
        /// <param name="order">Order</param>
        protected void QueueCommand(IEngineCommandList command, int order)
        {
            if (command == null)
            {
                return;
            }

            commandList.Add((command, order));
        }
        /// <summary>
        /// Queues a action to the action queue
        /// </summary>
        /// <param name="action">Action</param>
        protected void QueueAction(Action action)
        {
            actions.Add(action);
        }

        /// <inheritdoc/>
        public virtual void UpdateGlobals()
        {
            updateMaterialsPalette = true;
            updateAnimationsPalette = true;
        }

        /// <summary>
        /// Performs the culling test
        /// </summary>
        /// <param name="scene">Scene</param>
        /// <param name="cameraVolume">Camera volume</param>
        /// <param name="components">Components collection to test</param>
        /// <param name="cullIndex">Cull index</param>
        /// <returns>Returns true if the test find components to draw</returns>
        protected virtual bool CullingTest(Scene scene, IntersectionVolumeFrustum cameraVolume, IEnumerable<IDrawable> components, int cullIndex)
        {
            if (!scene.PerformFrustumCulling)
            {
                return false;
            }

            var cullables = components?.OfType<ICullable>() ?? [];
            if (!cullables.Any())
            {
                return false;
            }

            return cullManager.Cull(cullIndex, cameraVolume, cullables);
        }

        /// <summary>
        /// Draws an object
        /// </summary>
        /// <param name="context">Drawing context</param>
        /// <param name="drawable">Drawable component</param>
        protected virtual bool Draw(DrawContext context, IDrawable drawable)
        {
            var blend = drawable.BlendMode;
            if (drawable.Usage.HasFlag(SceneObjectUsages.UI))
            {
                blend |= BlendModes.PostProcess;
            }

            var dc = context.DeviceContext;

            SetRasterizerDefault(dc);
            SetBlendState(dc, context.DrawerMode, blend);
            SetDepthStencil(dc, drawable.DepthEnabled);

            return drawable.Draw(context);
        }
        /// <summary>
        /// Sets the rasterizer state
        /// </summary>
        /// <param name="dc">Device context</param>
        protected virtual void SetRasterizerDefault(IEngineDeviceContext dc)
        {
            //The planar reflection view matrix reverses the determinant sign (View * plane reflection),
            //so winding is reversed; culling none keeps every face and lets depth resolve the nearest,
            //avoiding a winding-convention guess for the mirrored pass
            if (planarReflectionDrawing)
            {
                dc.SetRasterizerState(Scene.Game.Graphics.GetRasterizerCullNone());
            }
            else
            {
                dc.SetRasterizerState(Scene.Game.Graphics.GetRasterizerDefault());
            }
        }
        /// <summary>
        /// Sets the blend state
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="drawerMode">Draw mode</param>
        /// <param name="blendMode">Blend mode</param>
        protected virtual void SetBlendState(IEngineDeviceContext dc, DrawerModes drawerMode, BlendModes blendMode)
        {
            dc.SetBlendState(Scene.Game.Graphics.GetBlendState(drawerMode, blendMode));
        }
        /// <summary>
        /// Sets the depth-stencil buffer state
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="enableWrite">Enables the z-buffer writing</param>
        protected virtual void SetDepthStencil(IEngineDeviceContext dc, bool enableWrite)
        {
            if (enableWrite)
            {
                dc.SetDepthStencilState(Scene.Game.Graphics.GetDepthStencilWRZEnabled());
            }
            else
            {
                dc.SetDepthStencilState(Scene.Game.Graphics.GetDepthStencilWRZDisabled());
            }
        }

        /// <summary>
        /// Draw shadow maps
        /// </summary>
        protected void DoShadowMapping()
        {
#if DEBUG
            shadowMappingDict.Clear();
#endif

            const int cullIndexDir = CullShadows;
            int cullIndexPoint = cullIndexDir + Scene.Lights.DirectionalLightCount;
            int cullIndexSpot = cullIndexPoint + Scene.Lights.PointLightCount;

            //Get directional lights which cast shadows
            var dirLights = Scene.Lights.GetDirectionalShadowCastingLights(Scene.GameEnvironment);
            //Get the object list affected by directional shadows
            var dirObjs = Scene.Components.Get<IDrawable>(c => c.Visible && c.CastShadow.HasFlag(ShadowCastingAlgorihtms.Directional));
            //Draw shadow map
            DoShadowMapping(ShadowsDirectionalPass, strShadowsDirectionalPass, ShadowMapperDirectional, dirLights, dirObjs, cullIndexDir);

            var eyePosition = Scene.Camera.Position;

            //Get point lights which cast shadows
            var pointLights = Scene.Lights.GetPointShadowCastingLights(Scene.GameEnvironment, eyePosition);
            //Get the object list affected by point shadows
            var pointObjs = Scene.Components.Get<IDrawable>(c => c.Visible && c.CastShadow.HasFlag(ShadowCastingAlgorihtms.Point));
            //Draw shadow map
            DoShadowMapping(ShadowsPointPass, strShadowsPointPass, ShadowMapperPoint, pointLights, pointObjs, cullIndexPoint);

            //Get spot lights which cast shadows
            var spotLights = Scene.Lights.GetSpotShadowCastingLights(Scene.GameEnvironment, eyePosition);
            //Get the object list affected by spot shadows
            var spotObjs = Scene.Components.Get<IDrawable>(c => c.Visible && c.CastShadow.HasFlag(ShadowCastingAlgorihtms.Spot));
            //Draw shadow map
            DoShadowMapping(ShadowsSpotPass, strShadowsSpotPass, ShadowMapperSpot, spotLights, spotObjs, cullIndexSpot);

#if DEBUG
            if (Scene.Game.CollectGameStatus)
            {
                Scene.Game.GameStatus.Add(shadowMappingDict);
            }
#endif
        }
        /// <summary>
        /// Draw shadow maps
        /// </summary>
        /// <param name="passIndex">Pass index</param>
        /// <param name="passName">Pass name</param>
        /// <param name="shadowMapper">Shadow mapper</param>
        /// <param name="shadowCastingLights">Lights</param>
        /// <param name="shadowObjs">Affected objects</param>
        /// <param name="cullIndex">Cull index</param>
        private void DoShadowMapping(int passIndex, string passName, IShadowMap shadowMapper, IEnumerable<ISceneLight> shadowCastingLights, IEnumerable<IDrawable> shadowObjs, int cullIndex)
        {
#if DEBUG
            var gStopwatch = Stopwatch.StartNew();
#endif

            if (!shadowCastingLights.Any())
            {
                return;
            }

            if (!shadowObjs.Any())
            {
                return;
            }

            //Crate the draw context for lights
            var drawContext = GetPerLightDrawContext(passIndex, passName, shadowMapper);
            var dc = drawContext.DeviceContext;

            if (!Scene.Game.SetVertexBuffers(dc))
            {
                return;
            }

            var toCullShadowObjs = shadowObjs.OfType<ICullable>();
            //Get if all affected objects are suitable for cull testing
            bool allCullingObjects = shadowObjs.Count() == toCullShadowObjs.Count();

            var lArray = shadowCastingLights.ToArray();
            for (int l = 0; l < lArray.Length; l++)
            {
                var light = lArray[l];

                if (light.ShadowMapIndex < 0)
                {
                    continue;
                }

                int lCullIndex = cullIndex + l;

                //Cull testing
                var lightVolume = light.GetLightVolume();
                if (!DoShadowCullingTest(toCullShadowObjs, lCullIndex, allCullingObjects, lightVolume))
                {
                    continue;
                }

                DrawLight(drawContext, shadowObjs, lCullIndex, light);
            }

#if DEBUG
            gStopwatch.Stop();
            shadowMappingDict.Add($"{nameof(DoShadowMapping)}.{passName}({passIndex}) TOTAL", gStopwatch.Elapsed.TotalMilliseconds);
#endif

            QueueCommand(dc.FinishCommandList($"{nameof(DoShadowMapping)}.{passName}"), passIndex);
        }
        /// <summary>
        /// Performs shadow culling testing
        /// </summary>
        /// <param name="components">Component list</param>
        /// <param name="cullIndex">Cull index</param>
        /// <param name="allCullingObjects">All components were culling components</param>
        /// <param name="lightVolume">Light volume</param>
        private bool DoShadowCullingTest(IEnumerable<ICullable> components, int cullIndex, bool allCullingObjects, ICullingVolume lightVolume)
        {
            if (!components.Any())
            {
                return true;
            }

#if DEBUG
            var stopwatch = Stopwatch.StartNew();
#endif

            var doShadows = cullManager.Cull(cullIndex, lightVolume, components);

#if DEBUG
            stopwatch.Stop();
            shadowMappingDict.Add($"{nameof(DoShadowCullingTest)} - Cull {cullIndex}", stopwatch.Elapsed.TotalMilliseconds);
#endif

            if (allCullingObjects && !doShadows)
            {
                //All objects suitable for culling but no one pass the culling test
                return false;
            }

            return true;
        }
        /// <summary>
        /// Draws a light in a shadow map
        /// </summary>
        /// <param name="drawContext">Drawing context</param>
        /// <param name="components">Object list affected by the light</param>
        /// <param name="cullIndex">Cull index</param>
        /// <param name="light">Light</param>
        private void DrawLight(DrawContextShadows drawContext, IEnumerable<IDrawable> components, int cullIndex, ISceneLight light)
        {
#if DEBUG
            var stopwatch = Stopwatch.StartNew();
#endif
            drawContext.ShadowMap.LightSource = light;
            drawContext.ShadowMap.CullIndex = cullIndex;
            drawContext.ShadowMap.Bind(drawContext.DeviceContext);

            //Draw
            DrawShadowComponents(drawContext, components, cullIndex);
#if DEBUG
            stopwatch.Stop();
            shadowMappingDict.Add($"{nameof(DrawLight)} {light.GetType()} - Draw {cullIndex}", stopwatch.Elapsed.TotalMilliseconds);
#endif
        }
        /// <summary>
        /// Draw components for shadow mapping
        /// </summary>
        /// <param name="context">Context</param>
        /// <param name="components">Components to draw</param>
        /// <param name="cullIndex">Culling index</param>
        private void DrawShadowComponents(DrawContextShadows context, IEnumerable<IDrawable> components, int cullIndex)
        {
            var objects = components
                .Where(c => IsVisible(c, cullIndex))
                .ToList();

            if (objects.Count == 0)
            {
                return;
            }

            objects.Sort((c1, c2) => Sort(c1, c2, cullIndex));

            objects.ForEach((c) => DrawShadows(context, c));
        }
        /// <summary>
        /// Gets if the specified object is not culled by the cull index
        /// </summary>
        /// <param name="c">Scene object</param>
        /// <param name="cullIndex">Cull index</param>
        /// <returns>Returns true if the object is not culled</returns>
        private bool IsVisible(IDrawable c, int cullIndex)
        {
            if (c is ICullable cull)
            {
                return !cullManager.GetCullValue(cullIndex, cull).Culled;
            }

            return true;
        }
        /// <summary>
        /// Sorts an object list by distance to culling point of view
        /// </summary>
        /// <param name="c1">Scene object one</param>
        /// <param name="c2">Scene object two</param>
        /// <param name="cullIndex">Cull index</param>
        /// <returns></returns>
        private int Sort(IDrawable c1, IDrawable c2, int cullIndex)
        {
            int res = c1.DepthEnabled.CompareTo(c2.DepthEnabled);
            if (res == 0)
            {
                float d1 = float.MaxValue;
                if (c1 is ICullable cull1)
                {
                    d1 = cullManager.GetCullValue(cullIndex, cull1).Distance;
                }

                float d2 = float.MaxValue;
                if (c2 is ICullable cull2)
                {
                    d2 = cullManager.GetCullValue(cullIndex, cull2).Distance;
                }

                res = -d1.CompareTo(d2);
            }

            if (res == 0)
            {
                res = c1.Layer.CompareTo(c2.Layer);
            }

            return res;
        }
        /// <summary>
        /// Draws the specified object shadows
        /// </summary>
        /// <param name="context">Context</param>
        /// <param name="drawable">Drawable object</param>
        private void DrawShadows(DrawContextShadows context, IDrawable drawable)
        {
            var graphics = Scene.Game.Graphics;
            var dc = context.DeviceContext;

            dc.SetRasterizerState(graphics.GetRasterizerShadowMapping());
            dc.SetDepthStencilState(graphics.GetDepthStencilShadowMapping());

            if (drawable.BlendMode.HasFlag(BlendModes.Alpha) || drawable.BlendMode.HasFlag(BlendModes.Transparent))
            {
                dc.SetBlendState(graphics.GetBlendAlpha());
            }
            else
            {
                dc.SetBlendState(graphics.GetBlendDefault());
            }

            drawable.DrawShadows(context);
        }

        /// <summary>
        /// Binds graphics for results pass
        /// </summary>
        /// <param name="dc">Drawing context</param>
        /// <param name="renderTarget">Render target parameters</param>
        protected virtual void SetTarget(IEngineDeviceContext dc, RenderTargetParameters renderTarget)
        {
            switch (renderTarget.Target)
            {
                case Targets.Screen:
                    BindDefaultTarget(dc, renderTarget.ClearRT, renderTarget.ClearRTColor);
                    break;
                case Targets.Objects:
                    BindObjectsTarget(dc, renderTarget.ClearRT, renderTarget.ClearRTColor, renderTarget.ClearDepth, renderTarget.ClearStencil);
                    break;
                case Targets.UI:
                    BindUITarget(dc, renderTarget.ClearRT, renderTarget.ClearRTColor);
                    break;
                case Targets.Result:
                    BindResultsTarget(dc, renderTarget.ClearRT, renderTarget.ClearRTColor);
                    break;
                default:
                    BindDefaultTarget(dc, renderTarget.ClearRT, renderTarget.ClearRTColor);
                    break;
            }
        }
        /// <summary>
        /// Binds the default render target
        /// </summary>
        /// <param name="dc">Drawing context</param>
        /// <param name="clearRT">Indicates whether the render target must be cleared</param>
        /// <param name="clearRTColor">Target clear color</param>
        private void BindDefaultTarget(IEngineDeviceContext dc, bool clearRT, Color4 clearRTColor)
        {
            var graphics = Scene.Game.Graphics;

            //Restore back buffer as render target and clear it
            dc.SetRenderTargets(graphics.DefaultRenderTarget, clearRT, clearRTColor);
            dc.SetViewport(graphics.Viewport);
        }
        /// <summary>
        /// Binds the objects render target
        /// </summary>
        /// <param name="dc">Drawing context</param>
        /// <param name="clearRT">Indicates whether the render target must be cleared</param>
        /// <param name="clearRTColor">Target clear color</param>
        /// <param name="clearDepth">Indicates whether the depth buffer must be cleared</param>
        /// <param name="clearStencil">Indicates whether the stencil buffer must be cleared</param>
        private void BindObjectsTarget(IEngineDeviceContext dc, bool clearRT, Color4 clearRTColor, bool clearDepth, bool clearStencil)
        {
            var graphics = Scene.Game.Graphics;

            dc.SetRenderTargets(sceneObjectsTarget.Targets, clearRT, clearRTColor, graphics.DefaultDepthStencil, clearDepth, clearStencil, false);
            dc.SetViewport(graphics.Viewport); //Set default viewport
        }
        /// <summary>
        /// Binds the UI render target
        /// </summary>
        /// <param name="dc">Drawing context</param>
        /// <param name="clearRT">Indicates whether the render target must be cleared</param>
        /// <param name="clearRTColor">Target clear color</param>
        private void BindUITarget(IEngineDeviceContext dc, bool clearRT, Color4 clearRTColor)
        {
            dc.SetRenderTargets(sceneUITarget.Targets, clearRT, clearRTColor);
            dc.SetViewport(Scene.Game.Graphics.Viewport); //Set default viewport
        }
        /// <summary>
        /// Binds the results render target
        /// </summary>
        /// <param name="dc">Drawing context</param>
        /// <param name="clearRT">Indicates whether the render target must be cleared</param>
        /// <param name="clearRTColor">Target clear color</param>
        private void BindResultsTarget(IEngineDeviceContext dc, bool clearRT, Color4 clearRTColor)
        {
            dc.SetRenderTargets(sceneResultsTarget.Targets, clearRT, clearRTColor);
            dc.SetViewport(Scene.Game.Graphics.Viewport); //Set default viewport
        }
        /// <summary>
        /// Binds graphics for post-processing pass
        /// </summary>
        /// <param name="dc">Drawing context</param>
        /// <param name="target">Render target</param>
        /// <param name="clearRT">Indicates whether the render target must be cleared</param>
        /// <param name="clearRTColor">Target clear color</param>
        private void BindPostProcessingTarget(IEngineDeviceContext dc, RenderTarget target, bool clearRT, Color4 clearRTColor)
        {
            dc.SetRenderTargets(target.Targets, clearRT, clearRTColor);
            dc.SetViewport(Scene.Game.Form.GetViewport()); //Set local viewport
        }
        /// <summary>
        /// Gets the target textures
        /// </summary>
        /// <param name="target">Target type</param>
        /// <returns>Returns the target texture list</returns>
        private EngineShaderResourceView[] GetTargetTextures(Targets target)
        {
            return target switch
            {
                Targets.Screen => [],
                Targets.Objects => sceneObjectsTarget.Textures,
                Targets.UI => sceneUITarget.Textures,
                Targets.Result => sceneResultsTarget.Textures,
                _ => [],
            };
        }

        /// <inheritdoc/>
        public void ClearPostProcessingEffects()
        {
            PostProcessingObjectsEffects = BuiltInPostProcessState.Empty;
            PostProcessingUIEffects = BuiltInPostProcessState.Empty;
            PostProcessingFinalEffects = BuiltInPostProcessState.Empty;
        }

        /// <summary>
        /// Does the post-processing draw
        /// </summary>
        /// <param name="renderTarget">Render target</param>
        /// <param name="renderPass">Render pass</param>
        /// <param name="passIndex">Pass index</param>
        protected void DoPostProcessing(RenderTargetParameters renderTarget, RenderPass renderPass, int passIndex, bool ambientOcclusionPhase = false)
        {
            var passEffects = postProcessingEffects.FindAll(ppe => ppe.RenderPass == renderPass);
            if (passEffects.Count == 0)
            {
                return;
            }

            var pass = passLists[passIndex];
            var dc = pass.DeviceContext;
            dc.ClearState();

            if (!Scene.Game.SetVertexBuffers(dc))
            {
                return;
            }

            DrawPostProcessing(dc, renderTarget, passEffects[0], ambientOcclusionPhase);

            QueueCommand(dc.FinishCommandList($"{nameof(DoPostProcessing)} {renderPass}"), passIndex);
        }
        /// <summary>
        /// Blits the scene objects target into the scene objects resolve target so post-resolve drawables
        /// (e.g. water refraction) can sample the opaque scene as a texture
        /// </summary>
        /// <param name="passIndex">Pass index</param>
        protected void DoSceneResolve(int passIndex)
        {
            var pass = passLists[passIndex];
            var dc = pass.DeviceContext;
            dc.ClearState();

            if (!Scene.Game.SetVertexBuffers(dc))
            {
                return;
            }

            var graphics = Scene.Game.Graphics;
            dc.SetDepthStencilState(graphics.GetDepthStencilNone());
            dc.SetRasterizerState(graphics.GetRasterizerDefault());
            dc.SetBlendState(graphics.GetBlendDefault());

            BindPostProcessingTarget(dc, sceneObjectsResolveTarget, true, Color4.White);
            processingDrawerResolve.Draw(dc, sceneObjectsTarget.Texture, 0, null);

            QueueCommand(dc.FinishCommandList(nameof(DoSceneResolve)), passIndex);
        }
        /// <summary>
        /// Does the post-processing draw
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="renderTarget">Render target</param>
        /// <param name="renderPass">Render pass</param>
        private void DrawPostProcessing(IEngineDeviceContext dc, RenderTargetParameters renderTarget, PostProcessingStateData state, bool ambientOcclusionPhase = false)
        {
            //Ambient occlusion is not part of the effect chain: it is driven by its own activation flag and runs
            //in a dedicated phase, so an AO-only state has an empty effect list
            if (state.Effects.Length == 0 && !(ambientOcclusionPhase && state.State.AmbientOcclusionEnabled))
            {
                return;
            }

            var processingDrawer = state.RenderPass switch
            {
                RenderPass.Objects => ambientOcclusionPhase ? processingDrawerAO : processingDrawerObjects,
                RenderPass.UI => processingDrawerUI,
                RenderPass.Final => processingDrawerFinal,
                _ => null,
            };

            if (processingDrawer == null)
            {
                return;
            }

            // Ambient occlusion runs in an earlier phase (before transparent/forward objects are drawn) so that
            // particles and other transparents are not darkened by AO. The objects pass is processed twice:
            // once with ambientOcclusionPhase=true (only AO) and once with false (the remaining effects).
            if (ambientOcclusionPhase && !state.State.AmbientOcclusionEnabled)
            {
                return;
            }

            //Gets the last used target as source texture for the post-processing shader
            var textures = GetTargetTextures(renderTarget.Target);
            var source = textures.Length > 0 ? textures[0] : default;

            var graphics = Scene.Game.Graphics;
            dc.SetRasterizerState(graphics.GetRasterizerCullNone());
            dc.SetDepthStencilState(graphics.GetDepthStencilNone());
            dc.SetBlendState(graphics.GetBlendDefault());

            bool applied = false;

            if (ambientOcclusionPhase)
            {
                //Ambient occlusion requires the deferred rendering g-buffer
                if (TryGetAmbientOcclusionSources(out var positionTexture, out var normalTexture, out var emissiveTexture))
                {
                    //Get the next post-processing buffer
                    var target = GetPostProcessingTargets(0);

                    ambientOcclusionTarget ??= new RenderTarget(Scene.Game, "AmbientOcclusionTarget", Format.R32G32B32A32_Float, false, 1);
                    aoHistoryA ??= new RenderTarget(Scene.Game, "AOHistoryA", Format.R32G32B32A32_Float, false, 1);
                    aoHistoryB ??= new RenderTarget(Scene.Game, "AOHistoryB", Format.R32G32B32A32_Float, false, 1);
                    ambientOcclusionDrawer ??= BuiltInShaders.GetDrawer<BuiltInAmbientOcclusion>(false);

                    //Compute the ambient occlusion map
                    BindPostProcessingTarget(dc, ambientOcclusionTarget, true, Color4.White);
                    ambientOcclusionDrawer.UpdateAO(dc, positionTexture, normalTexture, state.State);
                    ambientOcclusionDrawer.DrawAO(dc);

                    //Optionally measure the result and adapt the AO parameters to the scene scale
                    if (state.State.AmbientOcclusionAutoTune)
                    {
                        ambientOcclusionDrawer.TuneAmbientOcclusion(dc, positionTexture, ambientOcclusionTarget.Texture, state.State);
                    }

                    //Temporal accumulation: blend the raw AO with the reprojected history to reduce the swimming noise
                    var writeHistoryTarget = aoHistoryInA ? aoHistoryA : aoHistoryB;
                    var readHistoryTarget = aoHistoryInA ? aoHistoryB : aoHistoryA;
                    var currentViewProjection = Matrix4x4.Transpose(Scene.Camera.ViewProjection);

                    BindPostProcessingTarget(dc, writeHistoryTarget, true, Color4.Transparent);
                    ambientOcclusionDrawer.UpdateTemporalAccumulation(dc, ambientOcclusionTarget.Texture, readHistoryTarget.Texture, positionTexture, aoPreviousViewProjection, aoHistoryValid);
                    ambientOcclusionDrawer.DrawTemporalAccumulation(dc);

                    aoHistoryInA = !aoHistoryInA;
                    aoHistoryValid = true;
                    aoPreviousViewProjection = currentViewProjection;

                    //Apply the accumulated ambient occlusion to the source texture, restoring the emissive contribution
                    BindPostProcessingTarget(dc, target, false, Color4.Transparent);
                    ambientOcclusionDrawer.UpdateApply(dc, source, writeHistoryTarget.Texture, emissiveTexture, positionTexture, normalTexture, state.State);
                    ambientOcclusionDrawer.DrawApply(dc);

                    //Set the new source texture
                    source = target.Texture;
                    applied = true;
                }
            }
            else
            {
                foreach (var (effect, targetIndex) in state.Effects)
                {
                    //Get the next post-processing buffer
                    var target = GetPostProcessingTargets(targetIndex);

                    //Bind the buffer as render target
                    BindPostProcessingTarget(dc, target, false, Color4.Transparent);

                    //Draw effect into target, using the source texture
                    processingDrawer.Draw(dc, source, effect, state.State);

                    //Set the new source texture
                    source = target.Texture;
                    applied = true;
                }
            }

            if (!applied)
            {
                return;
            }

            //Set the result render target
            SetTarget(dc, renderTarget);

            //Draw the result
            processingDrawer.Draw(dc, source, 0, state.State);
        }
        /// <summary>
        /// Toggles post-processing render targets
        /// </summary>
        /// <param name="index">Target index</param>
        private RenderTarget GetPostProcessingTargets(int index)
        {
            if (index % 2 == 0)
            {
                return postProcessingTarget0;
            }
            else
            {
                return postProcessingTarget1;
            }
        }

        /// <summary>
        /// Initializes the scene state
        /// </summary>
        protected void InitializeScene()
        {
            commandList.Clear();
            actions.Clear();

            AssignLightShadowMaps();
            AssignPostProcessTargets();

            var context = GetImmediateDrawContext(DrawerModes.None);

            if (RefreshGlobalState())
            {
                BuiltInShaders.UpdateGlobals(context, materialPalette, materialPaletteWidth, animationPalette, animationPaletteWidth);
            }

            BuiltInShaders.UpdatePerFrame(context);
        }
        /// <summary>
        /// Refresh the global resources state
        /// </summary>
        /// <returns>Returns true if the global state changes</returns>
        private bool RefreshGlobalState()
        {
            bool updated = false;

            if (updateMaterialsPalette)
            {
                BuildMaterialPalette(out materialPalette, out materialPaletteWidth);

                updateMaterialsPalette = false;

                updated = true;
            }

            if (updateAnimationsPalette)
            {
                BuildAnimationPalette(out animationPalette, out animationPaletteWidth);

                updateAnimationsPalette = false;

                updated = true;
            }

            return updated;
        }
        /// <summary>
        /// Builds the global material palette
        /// </summary>
        /// <param name="materialPalette">Material palette</param>
        /// <param name="materialPaletteWidth">Material palette width</param>
        private void BuildMaterialPalette(out EngineShaderResourceView materialPalette, out uint materialPaletteWidth)
        {
            Game.Logger.WriteInformation(this, $"{nameof(BuildMaterialPalette)} =>Building Material palette.");

            List<IMeshMaterial> mats =
            [
                MeshMaterial.FromMaterial(MaterialBlinnPhong.Default),
            ];

            var matComponents = Scene.Components.Get<IUseMaterials>().SelectMany(c => c.GetMaterials());
            if (matComponents.Any())
            {
                mats.AddRange(matComponents);
            }

            List<Vector4> values = [];

            for (int i = 0; i < mats.Count; i++)
            {
                var mat = mats[i];
                var matV = mat.Material.Convert().Pack();

                mat.UpdateResource((uint)i, (uint)values.Count, (uint)matV.Length);

                values.AddRange(matV);
            }

            uint texWidth = GetTextureSize(values.Count);

            materialPalette = Scene.Game.ResourceManager.CreateGlobalResource("MaterialPalette", [.. values], texWidth);
            materialPaletteWidth = texWidth;
        }
        /// <summary>
        /// Builds the global animation palette
        /// </summary>
        /// <param name="animationPalette">Animation palette</param>
        /// <param name="animationPaletteWidth">Animation palette width</param>
        private void BuildAnimationPalette(out EngineShaderResourceView animationPalette, out uint animationPaletteWidth)
        {
            Game.Logger.WriteInformation(this, $"{nameof(BuildAnimationPalette)} =>Building Animation palette.");

            var skData = Scene.Components.Get<IUseSkinningData>(c => c.SkinningData != null)
                .Select(c => c.SkinningData)
                .ToArray();

            if (skData.Length == 0)
            {
                animationPalette = null;
                animationPaletteWidth = uint.MaxValue;
                return;
            }

            List<ISkinningData> addedSks = [];

            List<Vector4> values = [];

            for (int i = 0; i < skData.Length; i++)
            {
                var sk = skData[i];

                if (!addedSks.Contains(sk))
                {
                    var skV = sk.Pack();

                    sk.UpdateResource((uint)addedSks.Count, (uint)values.Count, (uint)skV.Length);

                    values.AddRange(skV);

                    addedSks.Add(sk);
                }
                else
                {
                    var cMat = addedSks.Find(m => m.Equals(sk));

                    sk.UpdateResource(cMat.ResourceIndex, cMat.ResourceOffset, cMat.ResourceSize);
                }
            }

            uint texWidth = GetTextureSize(values.Count);

            animationPalette = Scene.Game.ResourceManager.CreateGlobalResource("AnimationPalette", [.. values], texWidth);
            animationPaletteWidth = texWidth;
        }
        /// <summary>
        /// Assign light information for shadow mapping
        /// </summary>
        private void AssignLightShadowMaps()
        {
            ExecuteParallel(AssignLightShadowMapsDirectional, AssignLightShadowMapsPoint, AssignLightShadowMapsSpot);
        }
        /// <summary>
        /// Assign light information for directional shadow mapping
        /// </summary>
        private void AssignLightShadowMapsDirectional()
        {
            var dirLights = Scene.Lights.GetDirectionalShadowCastingLights(Scene.GameEnvironment).ToArray();
            if (dirLights.Length == 0)
            {
                return;
            }

            var camera = Scene.Camera;

            int assigned = 0;
            foreach (var light in dirLights)
            {
                light.ClearShadowParameters();

                light.UpdateEnvironment(DirectionalShadowMapSize, Scene.GameEnvironment.CascadeShadowMapsDistances);

                if (assigned >= MaxDirectionalShadowMaps)
                {
                    continue;
                }

                //Assign light parameters
                light.SetShadowParameters(camera, assigned++);
            }
        }
        /// <summary>
        /// Assign light information for point shadow mapping
        /// </summary>
        private void AssignLightShadowMapsPoint()
        {
            var pointLights = Scene.Lights.GetPointShadowCastingLights(Scene.GameEnvironment, Scene.Camera.Position);
            if (pointLights.Length == 0)
            {
                return;
            }

            var camera = Scene.Camera;

            int assigned = 0;
            foreach (var light in pointLights)
            {
                //Assign light parameters
                light.ClearShadowParameters();
                light.SetShadowParameters(camera, assigned++);

                if (assigned >= MaxCubicShadows)
                {
                    break;
                }
            }
        }
        /// <summary>
        /// Assign light information for spot shadow mapping
        /// </summary>
        private void AssignLightShadowMapsSpot()
        {
            var spotLights = Scene.Lights.GetSpotShadowCastingLights(Scene.GameEnvironment, Scene.Camera.Position);
            if (spotLights.Length == 0)
            {
                return;
            }

            var camera = Scene.Camera;

            int assigned = 0;
            foreach (var light in spotLights)
            {
                //Assign light parameters
                light.ClearShadowParameters();
                light.SetShadowParameters(camera, assigned++);

                if (assigned >= MaxSpotShadows)
                {
                    break;
                }
            }
        }
        /// <summary>
        /// Pre-assing post-processing targets
        /// </summary>
        private void AssignPostProcessTargets()
        {
            postProcessingEffects.Clear();

            int targetIndex = 0;

            if (PostProcessingObjectsEffects.Ready)
            {
                var effects = PostProcessingObjectsEffects.GetEffects().Select(e => ((int)e, targetIndex++ % 2)).ToArray();

                postProcessingEffects.Add(new PostProcessingStateData
                {
                    State = PostProcessingObjectsEffects,
                    RenderPass = RenderPass.Objects,
                    Effects = effects,
                });
            }

            if (PostProcessingUIEffects.Ready)
            {
                var effects = PostProcessingUIEffects.GetEffects().Select(e => ((int)e, targetIndex++ % 2)).ToArray();

                postProcessingEffects.Add(new PostProcessingStateData
                {
                    State = PostProcessingUIEffects,
                    RenderPass = RenderPass.UI,
                    Effects = effects,
                });
            }

            if (PostProcessingFinalEffects.Ready)
            {
                var effects = PostProcessingFinalEffects.GetEffects().Select(e => ((int)e, targetIndex++ % 2)).ToArray();

                postProcessingEffects.Add(new PostProcessingStateData
                {
                    State = PostProcessingFinalEffects,
                    RenderPass = RenderPass.Final,
                    Effects = effects,
                });
            }
        }

        /// <summary>
        /// Merges the scene targets to screen
        /// </summary>
        /// <param name="hasObjects">Sets whether the current pass, includes objects phase or not</param>
        /// <param name="hasUI">Sets whether the current pass, includes UI phase or not</param>
        protected void MergeSceneToScreen(bool hasObjects, bool hasUI)
        {
            var pass = passLists[MergeScreenPass];
            var dc = pass.DeviceContext;
            dc.ClearState();

            if (!Scene.Game.SetVertexBuffers(dc))
            {
                return;
            }

            //Select source render target to copy to screen
            Targets source;
            if (hasObjects && hasUI)
            {
                //Combine object and ui targets into to result target
                CombineTargets(dc, Targets.Objects, Targets.UI, Targets.Result);
                source = Targets.Result;
            }
            else if (hasObjects)
            {
                source = Targets.Objects;
            }
            else if (hasUI)
            {
                source = Targets.UI;
            }
            else
            {
                //Nothing to do
                return;
            }

            var passEffects = postProcessingEffects.FindAll(ppe => ppe.RenderPass == RenderPass.Final);
            if (passEffects.Count != 0)
            {
                //Final post-processing in the result target
                var rtpp = new RenderTargetParameters
                {
                    Target = source,
                };
                DrawPostProcessing(dc, rtpp, passEffects[0]);
            }

            //Draw from source target to screen
            DrawToScreen(dc, source);

            QueueCommand(dc.FinishCommandList(nameof(MergeSceneToScreen)), int.MaxValue);
        }
        /// <summary>
        /// Combine the specified targets into the result target
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="target1">Target 1</param>
        /// <param name="target2">Target 2</param>
        /// <param name="resultTarget">Result target</param>
        private void CombineTargets(IEngineDeviceContext dc, Targets target1, Targets target2, Targets resultTarget)
        {
            var graphics = Scene.Game.Graphics;

            SetTarget(dc, new RenderTargetParameters { Target = resultTarget });

            dc.SetDepthStencilState(graphics.GetDepthStencilNone());
            dc.SetRasterizerState(graphics.GetRasterizerDefault());
            dc.SetBlendState(graphics.GetBlendDefault());

            var textures1 = GetTargetTextures(target1);
            var textures2 = GetTargetTextures(target2);

            var texture1 = textures1.Length > 0 ? textures1[0] : default;
            var texture2 = textures2.Length > 0 ? textures2[0] : default;

            processingDrawerFinal.Combine(dc, texture1, texture2);
        }
        /// <summary>
        /// Draws the specified target to screen
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="sourceTarget">Target</param>
        private void DrawToScreen(IEngineDeviceContext dc, Targets sourceTarget)
        {
            var graphics = Scene.Game.Graphics;

            var rtScreen = new RenderTargetParameters
            {
                Target = Targets.Screen
            };
            SetTarget(dc, rtScreen);

            dc.SetDepthStencilState(graphics.GetDepthStencilNone());
            dc.SetRasterizerState(graphics.GetRasterizerDefault());
            dc.SetBlendState(graphics.GetBlendDefault());

            var textures = GetTargetTextures(sourceTarget);
            var texture = textures.Length > 0 ? textures[0] : default;

            processingDrawerFinal.Draw(dc, texture, 0, null);
        }

        /// <summary>
        /// Ends the scene
        /// </summary>
        protected void EndScene()
        {
            var graphics = Scene.Game.Graphics;
            var ic = graphics.ImmediateContext;
            ic.SetViewport(graphics.Viewport);
            ic.SetRenderTargets(
                graphics.DefaultRenderTarget, true, Scene.GameEnvironment.Background,
                graphics.DefaultDepthStencil, true, true,
                false);

            //Render the queued planar reflections on the main thread before the parallel draw phase,
            //so the reflection texture is valid when post-resolve drawables (water) sample it
            DrainPlanarReflections();

            if (ExecuteParallel(actions))
            {
                //Execute command list
                var commands = commandList.OrderBy(c => c.Order).Select(c => c.Command).ToArray();
                ic.ExecuteCommandLists(commands);
            }
        }

        /// <summary>
        /// Renders the queued planar reflection requests into the planar reflection target using the immediate context
        /// </summary>
        private void DrainPlanarReflections()
        {
            if (planarReflectionRequests.IsEmpty)
            {
                return;
            }

            var graphics = Scene.Game.Graphics;
            var ic = graphics.ImmediateContext;

            //The water bound the reflection texture as a pixel shader input during the objects pass.
            //Clear the context state so the reflection target is not still bound on input when it is
            //set as the render target: the feedback loop hangs the GPU (DXGI_ERROR_DEVICE_HUNG / TDR)
            ic.ClearState();

            while (planarReflectionRequests.TryDequeue(out var request))
            {
                ic.SetViewport(graphics.Viewport);
                //Alpha 0 clear acts as the reflection presence mask: only the mirrored geometry
                //writes alpha 1, empty texels fall back to the procedural sky in the water shader
                ic.SetRenderTargets(
                    planarReflectionTarget.Targets, true, Color4.Transparent,
                    graphics.DefaultDepthStencil, true, true,
                    false);

                //Per-frame uses the mirrored camera while the reflection pass draws.
                //OpaqueOnly is required so ValidateDraw accepts the opaque components,
                //mirroring the forward renderer's opaque batch mode
                var context = GetImmediateDrawContext(DrawerModes.Forward | DrawerModes.OpaqueOnly);
                context.Camera = request.camera;
                BuiltInShaders.UpdatePerFrame(context);

                if (!Scene.Game.SetVertexBuffers(ic))
                {
                    continue;
                }

                planarReflectionDrawing = true;
                foreach (var component in request.components)
                {
                    Draw(context, component);
                }
                planarReflectionDrawing = false;
            }

            //Restore the per-frame matrices to the main camera for the remaining passes
            BuiltInShaders.UpdatePerFrame(GetImmediateDrawContext(DrawerModes.None));

            planarReflectionValid = true;
        }
    }
}
