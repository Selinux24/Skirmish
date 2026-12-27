using Engine.BuiltIn.Components.Skies;
using Engine.BuiltIn.Drawers;
using Engine.BuiltIn.Drawers.Water;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Engine.BuiltIn.Components.Water
{
    /// <summary>
    /// Water drawer
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="scene">Scene</param>
    /// <param name="id">Id</param>
    /// <param name="name">Name</param>
    public sealed class Water(Scene scene, string id, string name) : Drawable<WaterDescription>(scene, id, name)
    {
        /// <summary>
        /// Vertex buffer descriptor
        /// </summary>
        private BufferDescriptor vertexBuffer = null;
        /// <summary>
        /// Index buffer descriptor
        /// </summary>
        private BufferDescriptor indexBuffer = null;
        /// <summary>
        /// Water drawer
        /// </summary>
        private BuiltInWater waterDrawer = null;

        /// <summary>
        /// Water state
        /// </summary>
        public WaterState WaterState { get; private set; }
        /// <summary>
        /// True when the camera is below the water plane and the underwater effects are applied
        /// </summary>
        private bool underwater;
        /// <summary>
        /// Saved hemispheric ambient colors to restore when leaving the water
        /// </summary>
        private Color3 savedAmbientUp;
        /// <summary>
        /// Saved hemispheric ambient colors to restore when leaving the water
        /// </summary>
        private Color3 savedAmbientDown;
        /// <summary>
        /// Saved fog parameters to restore when leaving the water
        /// </summary>
        private float savedFogStart;
        /// <summary>
        /// Saved fog parameters to restore when leaving the water
        /// </summary>
        private float savedFogRange;
        /// <summary>
        /// Saved fog colors to restore when leaving the water
        /// </summary>
        private Color4 savedBaseFogColor;
        /// <summary>
        /// Saved fog colors to restore when leaving the water
        /// </summary>
        private Color4 savedFogColor;
        /// <summary>
        /// Saved environment background to restore when leaving the water
        /// </summary>
        private Color4 savedBackground;
        /// <summary>
        /// Returns true if the buffers were ready
        /// </summary>
        public bool BuffersReady
        {
            get
            {
                if (vertexBuffer?.Ready is not true)
                {
                    return false;
                }

                if (indexBuffer?.Ready is not true)
                {
                    return false;
                }

                if (indexBuffer.Count <= 0)
                {
                    return false;
                }

                return true;
            }
        }

        /// <summary>
        /// Destructor
        /// </summary>
        ~Water()
        {
            // Finalizer calls Dispose(false)  
            Dispose(false);
        }
        /// <summary>
        /// Internal resources disposition
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                //Remove data from buffer manager
                BufferManager?.RemoveVertexData(vertexBuffer);
                BufferManager?.RemoveIndexData(indexBuffer);
            }
        }

        /// <inheritdoc/>
        public override async Task ReadAssets(WaterDescription description)
        {
            await base.ReadAssets(description);

            WaterState = new WaterState
            {
                BaseColor = Description.BaseColor,
                WaterColor = Description.WaterColor,
                WaveHeight = Description.WaveHeight,
                WaveChoppy = Description.WaveChoppy,
                WaveSpeed = Description.WaveSpeed,
                WaveFrequency = Description.WaveFrequency,
                Steps = Description.HeightmapIterations,
                GeometryIterations = Description.GeometryIterations,
                ColorIterations = Description.ColorIterations,
            };

            InitializeBuffers(Name, Description.PlaneSize, Description.PlaneHeight);
        }
        /// <summary>
        /// Initialize buffers
        /// </summary>
        /// <param name="name">Buffer name</param>
        /// <param name="planeSize">Plane size</param>
        /// <param name="planeHeight">Plane height</param>
        private void InitializeBuffers(string name, float planeSize, float planeHeight)
        {
            var plane = GeometryUtil.CreateXZPlane(planeSize, planeSize, planeHeight);

            var vertices = VertexPositionTexture.Generate(plane.Vertices, plane.Uvs);
            var indices = plane.Indices;

            vertexBuffer = BufferManager.AddVertexData(name, false, vertices);
            indexBuffer = BufferManager.AddIndexData(name, false, indices);

            waterDrawer = BuiltInShaders.GetDrawer<BuiltInWater>();
        }

        /// <inheritdoc/>
        public override void Update(UpdateContext context)
        {
            base.Update(context);

            var sceneRenderer = Scene.SceneRenderer;
            if (sceneRenderer == null)
            {
                return;
            }

            //Mirror the camera about the water plane and request the planar reflection of the opaque objects.
            //The request is queued and rendered by the renderer before the objects pass
            var planeY = Description.PlaneHeight;
            var mirror = Camera.CreateMirrored(Scene.Camera, planeY);
            if (mirror == null)
            {
                return;
            }

            //The water is the reflector, not the reflected: exclude it from its own reflection
            var opaques = Scene.Components.Get<IDrawable>(c => c.Visible
                && c is not Water
                && !c.Usage.HasFlag(SceneObjectUsages.UI)
                && c.BlendMode.HasFlag(BlendModes.Opaque)
                && !c.PostResolve)
                //Depth-disabled components (the sky) are drawn first so they don't overwrite the geometry
                .OrderBy(c => c.DepthEnabled)
                .ToArray();

            sceneRenderer.RenderToTarget(opaques, SceneRendererResults.PlanarReflection, mirror);
        }

        /// <inheritdoc/>
        public override void LateUpdate(UpdateContext context)
        {
            base.LateUpdate(context);

            if (!Description.UnderwaterEnabled)
            {
                return;
            }

            var camera = Scene.Camera;
            if (camera == null)
            {
                return;
            }

            bool submerged = camera.Position.Y < Description.PlaneHeight;

            if (submerged && !underwater)
            {
                underwater = true;
                EnterUnderwater();
            }
            else if (!submerged && underwater)
            {
                underwater = false;
                ExitUnderwater();
            }
            else if (submerged)
            {
                // Sky components rewrite the fog base color every frame; keep the underwater fog
                ApplyUnderwaterFog();
            }
        }
        /// <summary>
        /// Saves the scene state and applies the underwater effects
        /// </summary>
        private void EnterUnderwater()
        {
            var lights = Scene.Lights;
            var hemiLight = lights?.HemisphericLigth;

            if (hemiLight != null)
            {
                savedAmbientUp = hemiLight.AmbientUp;
                savedAmbientDown = hemiLight.AmbientDown;

                hemiLight.AmbientUp = Color3.Black;
                hemiLight.AmbientDown = Description.WaterColor.ToVector3() * 1.5f;
            }

            if (lights != null)
            {
                savedFogStart = lights.FogStart;
                savedFogRange = lights.FogRange;
                savedBaseFogColor = lights.BaseFogColor;
                savedFogColor = lights.FogColor;
            }

            ApplyUnderwaterFog();

            var environment = Scene.GameEnvironment;
            if (environment != null)
            {
                savedBackground = environment.Background;
                environment.Background = Description.WaterColor * 0.26f;
            }
        }
        /// <summary>
        /// Applies the underwater fog based on the camera depth below the plane
        /// </summary>
        private void ApplyUnderwaterFog()
        {
            var lights = Scene.Lights;
            if (lights == null)
            {
                return;
            }

            float depth = Description.PlaneHeight - Scene.Camera.Position.Y;
            lights.EnableFog(1, MathF.Max((1f - (depth / 300f)) * 500f, 25f), Description.WaterColor * 0.25f);
        }
        /// <summary>
        /// Restores the scene state saved on entering the water
        /// </summary>
        private void ExitUnderwater()
        {
            var lights = Scene.Lights;
            var hemiLight = lights?.HemisphericLigth;

            if (hemiLight != null)
            {
                hemiLight.AmbientUp = savedAmbientUp;
                hemiLight.AmbientDown = savedAmbientDown;
            }

            if (lights != null)
            {
                lights.FogStart = savedFogStart;
                lights.FogRange = savedFogRange;
                lights.BaseFogColor = savedBaseFogColor;
                lights.FogColor = savedFogColor;
            }

            var environment = Scene.GameEnvironment;
            if (environment != null)
            {
                environment.Background = savedBackground;
            }
        }

        /// <inheritdoc/>
        public override bool Draw(DrawContext context)
        {
            if (!Visible)
            {
                return false;
            }

            if (!BuffersReady)
            {
                return false;
            }

            if (waterDrawer == null)
            {
                return false;
            }

            bool draw = context.ValidateDraw(BlendMode);
            if (!draw)
            {
                return false;
            }

            var dc = context.DeviceContext;

            //The water plane is single-sided (front faces up); from below the water the surface
            //would be culled, so disable culling while the camera is under the plane
            bool underwater = Scene.Camera != null && Scene.Camera.Position.Y < Description.PlaneHeight;
            if (underwater)
            {
                dc.SetRasterizerState(Scene.Game.Graphics.GetRasterizerCullNone());
            }

            // Sample the resolved opaque scene for refraction when the renderer provides it;
            // otherwise the shader falls back to its procedural bottom color
            var refractionTarget = Scene.SceneRenderer?.GetResource(SceneRendererResults.SceneObjectsResolve);

            // Sample the mirrored scene for the planar reflection when the renderer provides it;
            // otherwise the shader falls back to the scattering sky
            var reflectionTarget = Scene.SceneRenderer?.GetResource(SceneRendererResults.PlanarReflection);

            var waterState = new BuiltInWaterState
            {
                BaseColor = WaterState.BaseColor,
                WaterColor = WaterState.WaterColor,
                WaveHeight = WaterState.WaveHeight,
                WaveChoppy = WaterState.WaveChoppy,
                WaveSpeed = WaterState.WaveSpeed,
                WaveFrequency = WaterState.WaveFrequency,
                Steps = WaterState.Steps,
                GeometryIterations = WaterState.GeometryIterations,
                ColorIterations = WaterState.ColorIterations,
                RefractionEnabled = refractionTarget != null,
                PlanarReflectionEnabled = reflectionTarget != null,
                Underwater = underwater,
            };
            waterDrawer.UpdateWater(dc, waterState);
            waterDrawer.UpdateRefraction(refractionTarget);
            waterDrawer.UpdateReflection(reflectionTarget);

            // Use the real scattering sky for the reflections when a scattering sky is present;
            // otherwise the shader falls back to its procedural gradient
            var keyLight = context.Lights?.KeyLight;
            var sky = Scene.Components.Get<SkyScattering>().FirstOrDefault();

            var waterSkyState = new WaterSkyState { Enabled = false };
            if (sky != null && keyLight != null)
            {
                waterSkyState = new WaterSkyState
                {
                    Enabled = true,
                    PlanetRadius = sky.PlanetRadius,
                    PlanetAtmosphereRadius = sky.PlanetAtmosphereRadius,
                    SphereInnerRadius = sky.SphereInnerRadius,
                    SphereOuterRadius = sky.SphereOuterRadius,
                    RayleighScattering = sky.RayleighScattering,
                    RayleighScattering4PI = sky.RayleighScattering4PI,
                    RayleighScaleDepth = sky.RayleighScaleDepth,
                    MieScattering = sky.MieScattering,
                    MieScattering4PI = sky.MieScattering4PI,
                    Brightness = sky.Brightness,
                    InvWaveLength = sky.InvWaveLength4,
                    Scale = 1f / (sky.SphereOuterRadius - sky.SphereInnerRadius),
                    BackColor = context.Lights.FogColor,
                    HdrExposure = sky.HDRExposure,
                    Samples = (uint)sky.Resolution,
                };
            }

            waterDrawer.UpdateWaterSky(dc, keyLight?.Direction ?? Vector3.Zero, waterSkyState);

            var drawOptions = new DrawOptions
            {
                VertexBuffer = vertexBuffer,
                IndexBuffer = indexBuffer,
                Topology = Topology.TriangleList,
            };
            return waterDrawer.Draw(dc, drawOptions);
        }
    }
}
