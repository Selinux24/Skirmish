#if DEBUG
using System.Diagnostics;
#endif
using Engine.Common;
using Engine.Mathematics;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Engine
{
    using Format = Vortice.DXGI.Format;

    /// <summary>
    /// Forward renderer class
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    public class SceneRendererForward : BaseSceneRenderer
    {
        /// <summary>
        /// Objects geometry prepass index (ambient occlusion sources)
        /// </summary>
        private const int ObjectsGeometryPass = NextPass;
        /// <summary>
        /// Objects pass index
        /// </summary>
        private const int ObjectsPass = NextPass + 1;
        /// <summary>
        /// Ambient occlusion pass index (runs after the opaque objects, before the transparent ones)
        /// </summary>
        private const int ObjectsAmbientOcclusionPass = NextPass + 2;
        /// <summary>
        /// Objects transparent pass index
        /// </summary>
        private const int ObjectsTransparentPass = NextPass + 3;
        /// <summary>
        /// Objects post-processing pass index
        /// </summary>
        private const int ObjectsPostProcessingPass = NextPass + 4;
        /// <summary>
        /// UI pass index
        /// </summary>
        private const int UIPass = NextPass + 5;
        /// <summary>
        /// UI post processing pass index
        /// </summary>
        private const int UIPostProcessingPass = NextPass + 6;
        /// <summary>
        /// Buffer count of the g-buffer written by the deferred drawers (color, normal, position, mat1, emissive, mat3)
        /// </summary>
        private const int GeometryBufferCount = 6;

        #region Helpers

        /// <summary>
        /// Blend phase of a forward draw
        /// </summary>
        private enum BlendPhase
        {
            /// <summary>
            /// Draws the opaque components and then the transparent ones
            /// </summary>
            Both,
            /// <summary>
            /// Draws only the opaque components
            /// </summary>
            Opaques,
            /// <summary>
            /// Draws only the transparent components
            /// </summary>
            Transparents,
        }
#if DEBUG
        /// <summary>
        /// Frame stats
        /// </summary>
        class FrameStatsForward
        {
            /// <summary>
            /// Total frame ticks
            /// </summary>
            public long Total { get; private set; } = 0;
            /// <summary>
            /// Shadow map start ticks
            /// </summary>
            public long ShadowMapStart { get; set; } = 0;
            /// <summary>
            /// Shadow map cull ticks
            /// </summary>
            public long ShadowMapCull { get; set; } = 0;
            /// <summary>
            /// Shadow map draw ticks
            /// </summary>
            public long ShadowMapDraw { get; set; } = 0;
            /// <summary>
            /// Forward start ticks
            /// </summary>
            public long ForwardStart { get; set; } = 0;
            /// <summary>
            /// Forward cull ticks
            /// </summary>
            public long ForwardCull { get; set; } = 0;
            /// <summary>
            /// Forward draw ticks
            /// </summary>
            public long ForwardDraw { get; set; } = 0;
            /// <summary>
            /// Forward draw 2D ticks
            /// </summary>
            public long ForwardDraw2D { get; set; } = 0;

            /// <summary>
            /// Clear frame
            /// </summary>
            public void Clear()
            {
                Total = 0;
                ShadowMapStart = 0;
                ShadowMapCull = 0;
                ShadowMapDraw = 0;
                ForwardStart = 0;
                ForwardCull = 0;
                ForwardDraw = 0;
                ForwardDraw2D = 0;
            }
            /// <summary>
            /// Update stats into counter
            /// </summary>
            /// <param name="elapsedTicks">Elapsed ticks</param>
            public void UpdateCounters(long elapsedTicks)
            {
                Total = elapsedTicks;

                long totalShadowMap = ShadowMapStart + ShadowMapCull + ShadowMapDraw;
                if (totalShadowMap > 0)
                {
                    float prcStart = ShadowMapStart / (float)totalShadowMap;
                    float prcCull = ShadowMapCull / (float)totalShadowMap;
                    float prcDraw = ShadowMapDraw / (float)totalShadowMap;

                    FrameCounters.SetStatistics("Scene.Draw.totalShadowMap", string.Format(
                        "SM = {0:000000}; Start {1:00}%; Cull {2:00}%; Draw {3:00}%",
                        totalShadowMap,
                        prcStart * 100f,
                        prcCull * 100f,
                        prcDraw * 100f));
                }

                long totalForward = ForwardStart + ForwardCull + ForwardDraw + ForwardDraw2D;
                if (totalForward > 0)
                {
                    float prcStart = ForwardStart / (float)totalForward;
                    float prcCull = ForwardCull / (float)totalForward;
                    float prcDraw = ForwardDraw / (float)totalForward;
                    float prcDraw2D = ForwardDraw2D / (float)totalForward;

                    FrameCounters.SetStatistics("Scene.Draw.totalForward", string.Format(
                        "FR = {0:000000}; Start {1:00}%; Cull {2:00}%; Draw {3:00}%; Draw2D {4:00}%",
                        totalForward,
                        prcStart * 100f,
                        prcCull * 100f,
                        prcDraw * 100f,
                        prcDraw2D * 100f));
                }

                long other = Total - (totalShadowMap + totalForward);

                float prcSM = totalShadowMap / (float)Total;
                float prcFR = totalForward / (float)Total;
                float prcOther = other / (float)Total;

                FrameCounters.SetStatistics("Scene.Draw", string.Format(
                    "TOTAL = {0:000000}; Shadows {1:00}%; Forwars {2:00}%; Other {3:00}%;",
                    Total,
                    prcSM * 100f,
                    prcFR * 100f,
                    prcOther * 100f));
            }
        }
#endif
        #endregion

        /// <summary>
        /// Draw stream state of the objects stream
        /// </summary>
        private readonly DrawStream objectsStream;
        /// <summary>
        /// Draw stream state of the geometry prepass stream
        /// </summary>
        private readonly DrawStream geometryStream;
        /// <summary>
        /// Draw stream state of the transparent objects stream
        /// </summary>
        private readonly DrawStream transparentStream;
        /// <summary>
        /// Draw stream state of the UI stream
        /// </summary>
        private readonly DrawStream uiStream;
        /// <summary>
        /// Geometry buffer that feeds the ambient occlusion sources (position, normal and emissive)
        /// </summary>
        private RenderTarget geometryTarget = null;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="scene">Scene</param>
        public SceneRendererForward(Scene scene) : base(scene)
        {
            objectsStream = new(this);
            geometryStream = new(this);
            transparentStream = new(this);
            uiStream = new(this);
        }
        /// <summary>
        /// Dispose resources
        /// </summary>
        /// <param name="disposing">Free managed resources</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                geometryTarget?.Dispose();
                geometryTarget = null;
            }

            base.Dispose(disposing);
        }
        /// <inheritdoc/>
        public override void Resize()
        {
            geometryTarget?.Resize();

            base.Resize();
        }

#if DEBUG
        /// <summary>
        /// Frame statistics
        /// </summary>
        private readonly FrameStatsForward frameStats = new();
        /// <summary>
        /// Statistics dictionary
        /// </summary>
        private readonly ConcurrentDictionary<string, double> dict = new();

        /// <summary>
        /// Writes a trace in the trace dictionary
        /// </summary>
        /// <param name="key">Key</param>
        /// <param name="milliseconds">Milliseconds</param>
        private void WriteTrace(string key, double milliseconds)
        {
            dict.AddOrUpdate(key, milliseconds, (k, o) => o);
        }
#endif

        /// <summary>
        /// Validates the renderer against the current device configuration
        /// </summary>
        /// <param name="graphics">Graphics</param>
        /// <returns>Returns true if the renderer is valid</returns>
        public static bool Validate(Graphics graphics)
        {
            return graphics != null;
        }

        /// <summary>
        /// Gets whether the ambient occlusion effect can run in this renderer: the forward path does not build
        /// a g-buffer, so the effect requires a geometry prepass, which is not supported on multi-sampled devices
        /// </summary>
        private bool AmbientOcclusionEnabled
        {
            get
            {
                var graphics = Scene.Game.Graphics;

                return graphics != null && !graphics.MultiSampled && PostProcessingObjectsEffects?.AmbientOcclusionEnabled == true;
            }
        }

        /// <inheritdoc/>
        /// <remarks>
        /// The ambient occlusion sources are the position, normal and emissive buffers written by the geometry prepass
        /// </remarks>
        protected override bool TryGetAmbientOcclusionSources(out EngineShaderResourceView positionTexture, out EngineShaderResourceView normalTexture, out EngineShaderResourceView emissiveTexture)
        {
            var textures = geometryTarget?.Textures;

            positionTexture = textures != null && textures.Length > 2 ? textures[2] : null;
            normalTexture = textures != null && textures.Length > 1 ? textures[1] : null;
            emissiveTexture = textures != null && textures.Length > 4 ? textures[4] : null;

            return positionTexture != null && normalTexture != null;
        }

        /// <inheritdoc/>
        public override void PrepareScene()
        {
            base.PrepareScene();

            //Create commandList
            AddPassContext(ObjectsGeometryPass, "Objects Geometry");
            AddPassContext(ObjectsPass, "Objects");
            AddPassContext(ObjectsAmbientOcclusionPass, "Objects Ambient Occlusion");
            AddPassContext(ObjectsTransparentPass, "Objects Transparent");
            AddPassContext(ObjectsPostProcessingPass, "Objects Post processing");

            AddPassContext(UIPass, "UI");
            AddPassContext(UIPostProcessingPass, "UI Post processing");
        }

        /// <inheritdoc/>
        public override void Draw(IGameTime gameTime)
        {
            if (!Updated)
            {
                return;
            }

            Updated = false;

            //Select visible components
            var visibleComponents = Scene.Components.Get<IDrawable>(c => c.Visible);
            if (visibleComponents.Length == 0)
            {
                return;
            }

#if DEBUG
            frameStats.Clear();
            var swTotal = Stopwatch.StartNew();
#endif
            //Initializes the scene graphics state
            InitializeScene();

            //Shadow mapping
            QueueAction(DoShadowMapping);

            //Draw objects
            bool hasObjects = DrawObjects(Array.FindAll(visibleComponents, c => !c.Usage.HasFlag(SceneObjectUsages.UI)));

            //Draw UI
            bool hasUI = DrawUI(Array.FindAll(visibleComponents, c => c.Usage.HasFlag(SceneObjectUsages.UI)));

            //Merge to screen
            QueueAction(() => MergeSceneToScreen(hasObjects, hasUI));

            EndScene();

#if DEBUG
            swTotal.Stop();

            frameStats.UpdateCounters(swTotal.ElapsedTicks);
#endif
        }
        /// <summary>
        /// Draws the specified object collection
        /// </summary>
        /// <param name="objectComponents">Object collection</param>
        private bool DrawObjects(IDrawable[] objectComponents)
        {
            if (objectComponents.Length == 0)
            {
                return false;
            }

            if (AmbientOcclusionEnabled)
            {
                //The geometry target must exist before the actions are queued: the ambient occlusion action runs
                //in parallel with the next one and reads the prepass sources
                geometryTarget ??= new RenderTarget(Scene.Game, "AOGeometryBuffer", Format.R32G32B32A32_Float, false, GeometryBufferCount);

                QueueAction(() =>
                {
                    //Geometry Prepass: it draws the same components as the opaque and transparent passes below, and
                    //components keep per draw state (culled instances and instancing buffer) that parallel actions
                    //cannot share, as a component can be both opaque and transparent (BlendModes.OpaqueTransparent).
                    //All the scene geometry passes are queued in a single action, culling only once for all of them
                    if (!DoGeometryPrepass(objectComponents, CullObjects, ObjectsGeometryPass, geometryStream))
                    {
                        return;
                    }

                    //Render the opaque objects
                    var rtOpaque = new RenderTargetParameters
                    {
                        Target = Targets.Objects,
                        ClearRT = true,
                        ClearRTColor = Scene.GameEnvironment.Background,
                        ClearDepth = true,
                        ClearStencil = true,
                    };
                    DoRender(rtOpaque, objectComponents, CullObjects, ObjectsPass, objectsStream, BlendPhase.Opaques, cull: false);

                    //Render the transparent objects over the opaque scene, keeping the opaque depth buffer
                    var rtTransparent = new RenderTargetParameters
                    {
                        Target = Targets.Objects
                    };
                    DoRender(rtTransparent, objectComponents, CullObjects, ObjectsTransparentPass, transparentStream, BlendPhase.Transparents, cull: false);
                });

                QueueAction(() =>
                {
                    //Apply the ambient occlusion over the opaque scene: it only binds the prepass sources and draws a
                    //full screen quad, so it is safe to run in parallel with the next action
                    var rtpp = new RenderTargetParameters
                    {
                        Target = Targets.Objects
                    };
                    DoPostProcessing(rtpp, RenderPass.Objects, ObjectsAmbientOcclusionPass, ambientOcclusionPhase: true);
                });
            }
            else
            {
                QueueAction(() =>
                {
                    //Render objects
                    var rt = new RenderTargetParameters
                    {
                        Target = Targets.Objects,
                        ClearRT = true,
                        ClearRTColor = Scene.GameEnvironment.Background,
                        ClearDepth = true,
                        ClearStencil = true,
                    };
                    DoRender(rt, objectComponents, CullObjects, ObjectsPass, objectsStream);
                });
            }

            QueueAction(() =>
            {
                //Post-processing
                var rtpp = new RenderTargetParameters
                {
                    Target = Targets.Objects
                };
                DoPostProcessing(rtpp, RenderPass.Objects, ObjectsPostProcessingPass);
            });

            return true;
        }
        /// <summary>
        /// Draws the specified UI components collection
        /// </summary>
        /// <param name="uiComponents">UI components collection</param>
        private bool DrawUI(IDrawable[] uiComponents)
        {
            if (uiComponents.Length == 0)
            {
                return false;
            }

            QueueAction(() =>
            {
                //Render UI
                var rt = new RenderTargetParameters
                {
                    Target = Targets.UI,
                    ClearRT = true,
                    ClearRTColor = Color4.Transparent,
                };
                DoRender(rt, uiComponents, CullUI, UIPass, uiStream);
            });

            QueueAction(() =>
            {
                //UI post-processing
                var rtpp = new RenderTargetParameters
                {
                    Target = Targets.UI
                };
                DoPostProcessing(rtpp, RenderPass.UI, UIPostProcessingPass);
            });

            return true;
        }
        /// <summary>
        /// Renders the opaque components into the ambient occlusion geometry buffer, using the deferred drawers
        /// that write the position, normal and emissive sources required by the effect
        /// </summary>
        /// <param name="components">Components</param>
        /// <param name="cullIndex">Cull index</param>
        /// <param name="passIndex">Pass index</param>
        /// <param name="stream">Draw stream state of this stream</param>
        /// <param name="cull">False to reuse the cull results of a previous pass over the same components</param>
        /// <returns>True if there are visible components to draw</returns>
        private bool DoGeometryPrepass(IDrawable[] components, int cullIndex, int passIndex, DrawStream stream, bool cull = true)
        {
            if (components.Length == 0)
            {
                return false;
            }

#if DEBUG
            var swCull = Stopwatch.StartNew();
#endif
            //Get draw context
            var context = GetDeferredDrawContext(passIndex, "Geometry", DrawerModes.Deferred);
            bool draw = !cull || CullingTest(Scene, context.Camera.Frustum, components, cullIndex);
#if DEBUG
            swCull.Stop();
            frameStats.ForwardCull = swCull.ElapsedTicks;
#endif

            if (!draw)
            {
                return false;
            }

            //Store a command list
            var dc = context.DeviceContext;

#if DEBUG
            var swDraw = Stopwatch.StartNew();
#endif
            if (!Scene.Game.SetVertexBuffers(dc))
            {
                return false;
            }

            //Binds the geometry buffer and the shared depth stencil, as the deferred renderer does
            var graphics = Scene.Game.Graphics;
            dc.SetViewport(graphics.Viewport);
            dc.SetRenderTargets(
                geometryTarget.Targets, true, Color4.Transparent,
                graphics.DefaultDepthStencil, true, true,
                true);

            //Draw the opaque components into the ambient occlusion sources
            DrawResultComponents(context, cullIndex, components, stream, BlendPhase.Opaques);
#if DEBUG
            swDraw.Stop();
            frameStats.ForwardDraw = swDraw.ElapsedTicks;
#endif

            QueueCommand(dc.FinishCommandList($"{nameof(DoGeometryPrepass)} {Targets.Objects}"), passIndex);

            return true;
        }
        /// <summary>
        /// Do rendering
        /// </summary>
        /// <param name="renderTarget">Render target</param>
        /// <param name="components">Components</param>
        /// <param name="cullIndex">Cull index</param>
        /// <param name="passIndex">Pass index</param>
        /// <param name="stream">Draw stream state of this stream</param>
        /// <param name="blendPhase">Blend phase to draw: opaques, transparents or both</param>
        /// <param name="cull">False to reuse the cull results of a previous pass over the same components</param>
        private void DoRender(RenderTargetParameters renderTarget, IDrawable[] components, int cullIndex, int passIndex, DrawStream stream, BlendPhase blendPhase = BlendPhase.Both, bool cull = true)
        {
            if (components.Length == 0)
            {
                return;
            }

#if DEBUG
            var swCull = Stopwatch.StartNew();
#endif
            //Get draw context
            var context = GetDeferredDrawContext(passIndex, "Forward", DrawerModes.Forward);
            bool draw = !cull || CullingTest(Scene, context.Camera.Frustum, components, cullIndex);
#if DEBUG
            swCull.Stop();
            frameStats.ForwardCull = swCull.ElapsedTicks;
#endif

            if (!draw)
            {
                return;
            }

            //Store a command list
            var dc = context.DeviceContext;

#if DEBUG
            var swDraw = Stopwatch.StartNew();
#endif
            if (!Scene.Game.SetVertexBuffers(dc))
            {
                return;
            }

            //Binds the result target
            SetTarget(dc, renderTarget);

            //Draw solid
            DrawResultComponents(context, cullIndex, components, stream, blendPhase);
#if DEBUG
            swDraw.Stop();
            frameStats.ForwardDraw = swDraw.ElapsedTicks;
#endif

            QueueCommand(dc.FinishCommandList($"{nameof(DoRender)} {renderTarget.Target}"), passIndex);
        }
        /// <summary>
        /// Draw components
        /// </summary>
        /// <param name="context">Context</param>
        /// <param name="cullIndex">Cull results index</param>
        /// <param name="components">Components</param>
        /// <param name="stream">Draw stream state of this stream</param>
        /// <param name="blendPhase">Blend phase to draw: opaques, transparents or both</param>
        private void DrawResultComponents(DrawContext context, int cullIndex, IDrawable[] components, DrawStream stream, BlendPhase blendPhase = BlendPhase.Both)
        {
            //Save current drawer mode
            var mode = context.DrawerMode;

            //Draw each layer, opaques first and then transparents
            foreach (var layerComponents in stream.Groups.Get(components))
            {
#if DEBUG
                var swFill = Stopwatch.StartNew();
#endif
                if (blendPhase != BlendPhase.Transparents)
                {
                    stream.FillOpaques(cullIndex, layerComponents);
                    DrawComponents(context, mode | DrawerModes.OpaqueOnly, stream.Opaques);
                }

                if (blendPhase != BlendPhase.Opaques)
                {
                    stream.FillTransparents(cullIndex, layerComponents);
                    DrawComponents(context, mode | DrawerModes.TransparentOnly, stream.Transparents);
                }
#if DEBUG
                WriteTrace($"Mode[{mode}] *Fill+Sort[{stream.Opaques.Count}/{stream.Transparents.Count}]", swFill.Elapsed.TotalMilliseconds);
#endif
            }

            //Reset drawer mode
            context.DrawerMode = mode;

#if DEBUG
            if (Scene.Game.CollectGameStatus)
            {
                Scene.Game.GameStatus.Add(dict);
            }
#endif
        }
        /// <summary>
        /// Draws scene components
        /// </summary>
        /// <param name="context">Drawing context</param>
        /// <param name="mode">Draw mode to apply</param>
        /// <param name="toDrawComponents">Pre-filtered and sorted component buffer</param>
        private void DrawComponents(DrawContext context, DrawerModes mode, List<IDrawable> toDrawComponents)
        {
            if (toDrawComponents.Count == 0)
            {
                return;
            }

            //Set drawer mode
            context.DrawerMode = mode;

#if DEBUG
            var sw = Stopwatch.StartNew();
            var swd = Stopwatch.StartNew();
            int count = 0;
#endif
            //Draw items
            for (int i = 0; i < toDrawComponents.Count; i++)
            {
                var c = toDrawComponents[i];
#if DEBUG
                swd.Restart();
                if (Draw(context, c))
                {
                    count++;
                    swd.Stop();
                    WriteTrace($"Mode[{mode}]     Draw[{i}.{c.Name}]=>{c.GetType()}", swd.Elapsed.TotalMilliseconds);
                }
#else
                Draw(context, c);
#endif
            }
#if DEBUG
            sw.Stop();
            WriteTrace($"Mode[{mode}] *Draw[{count} drawn]", sw.Elapsed.TotalMilliseconds);
#endif
        }
    }
}

