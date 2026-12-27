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
    /// <summary>
    /// Forward renderer class
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    public class SceneRendererForward : BaseSceneRenderer
    {
        /// <summary>
        /// Objects pass index: opaque drawables (post-resolves excluded)
        /// </summary>
        private const int ObjectsPass = NextPass;
        /// <summary>
        /// Objects resolve pass index: blits the opaque scene into the resolve target
        /// </summary>
        private const int ObjectsResolvePass = NextPass + 1;
        /// <summary>
        /// Objects post-resolve pass index: post-resolves and transparents, drawn over the resolved scene
        /// </summary>
        private const int ObjectsPostResolvePass = NextPass + 2;
        /// <summary>
        /// Objects post-processing pass index
        /// </summary>
        private const int ObjectsPostProcessingPass = NextPass + 3;
        /// <summary>
        /// UI pass index
        /// </summary>
        private const int UIPass = NextPass + 4;
        /// <summary>
        /// UI post processing pass index
        /// </summary>
        private const int UIPostProcessingPass = NextPass + 5;
        /// <summary>
        /// Draw stream state of the objects stream
        /// </summary>
        private readonly DrawStream objectsStream;
        /// <summary>
        /// Draw stream state of the objects post-resolve stream. Separate instance because the post-resolve phase runs as a parallel action
        /// </summary>
        private readonly DrawStream objectsPostResolveStream;
        /// <summary>
        /// Draw stream state of the UI stream
        /// </summary>
        private readonly DrawStream uiStream;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="scene">Scene</param>
        public SceneRendererForward(Scene scene) : base(scene)
        {
            objectsStream = new(this);
            objectsPostResolveStream = new(this);
            uiStream = new(this);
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

        /// <inheritdoc/>
        public override void PrepareScene()
        {
            base.PrepareScene();

            //Create commandList
            AddPassContext(ObjectsPass, "Objects");
            AddPassContext(ObjectsResolvePass, "Objects Resolve");
            AddPassContext(ObjectsPostResolvePass, "Objects Post resolve");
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

            //Cull once here: the draw phases run as parallel actions and must not race the cull manager
            bool draw = CullingTest(Scene, Scene.Camera.Frustum, objectComponents, CullObjects);

            if (draw)
            {
                QueueAction(() =>
                {
                    //Render opaques (post-resolve drawables are excluded)
                    var rt = new RenderTargetParameters
                    {
                        Target = Targets.Objects,
                        ClearRT = true,
                        ClearRTColor = Scene.GameEnvironment.Background,
                        ClearDepth = true,
                        ClearStencil = true,
                    };
                    DoRender(rt, objectComponents, CullObjects, ObjectsPass, objectsStream, DrawBatches.Opaques);
                });

                QueueAction(() =>
                {
                    //Resolve the opaque scene so post-resolves can sample it as a texture
                    DoSceneResolve(ObjectsResolvePass);
                });

                //Mark the resolve texture valid here: the resolve action runs in parallel with the post-resolve
                //phase, so setting the flag inside the action would race the water draw that reads it
                sceneObjectsResolveValid = true;

                QueueAction(() =>
                {
                    //Render post-resolves and transparents over the resolved scene, keeping the opaque depth
                    var rt = new RenderTargetParameters
                    {
                        Target = Targets.Objects,
                        ClearRT = false,
                    };
                    DoRender(rt, objectComponents, CullObjects, ObjectsPostResolvePass, objectsPostResolveStream, DrawBatches.PostResolves | DrawBatches.Transparents);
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

            //Cull once here: the UI phases run as parallel actions and must not race the cull manager
            bool draw = CullingTest(Scene, Scene.Camera.Frustum, uiComponents, CullUI);

            if (draw)
            {
                QueueAction(() =>
                {
                    //Render UI
                    var rt = new RenderTargetParameters
                    {
                        Target = Targets.UI,
                        ClearRT = true,
                        ClearRTColor = Color4.Transparent,
                    };
                    DoRender(rt, uiComponents, CullUI, UIPass, uiStream, DrawBatches.All);
                });
            }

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
        /// Do rendering. Culling is performed by the caller before queueing the action
        /// </summary>
        /// <param name="renderTarget">Render target</param>
        /// <param name="components">Components</param>
        /// <param name="cullIndex">Cull index</param>
        /// <param name="passIndex">Pass index</param>
        /// <param name="stream">Draw stream state of this stream</param>
        /// <param name="batches">Draw batches to include</param>
        private void DoRender(RenderTargetParameters renderTarget, IDrawable[] components, int cullIndex, int passIndex, DrawStream stream, DrawBatches batches)
        {
            if (components.Length == 0)
            {
                return;
            }

            //Get draw context
            var context = GetDeferredDrawContext(passIndex, "Forward", DrawerModes.Forward);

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
            DrawResultComponents(context, cullIndex, components, stream, batches);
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
        /// <param name="batches">Draw batches to include</param>
        private void DrawResultComponents(DrawContext context, int cullIndex, IDrawable[] components, DrawStream stream, DrawBatches batches)
        {
            //Save current drawer mode
            var mode = context.DrawerMode;

            //Draw each layer, opaques first and then transparents
            foreach (var layerComponents in stream.Groups.Get(components))
            {
#if DEBUG
                var swFill = Stopwatch.StartNew();
#endif
                if (batches.HasFlag(DrawBatches.Opaques))
                {
                    stream.FillOpaques(cullIndex, layerComponents);
                    DrawComponents(context, mode | DrawerModes.OpaqueOnly, stream.Opaques);
                }

                if (batches.HasFlag(DrawBatches.PostResolves))
                {
                    stream.FillPostResolves(cullIndex, layerComponents);
                    DrawComponents(context, mode | DrawerModes.OpaqueOnly, stream.PostResolves);
                }

                if (batches.HasFlag(DrawBatches.Transparents))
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

