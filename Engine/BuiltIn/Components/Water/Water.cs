using Engine.BuiltIn.Components.Skies;
using Engine.BuiltIn.Drawers;
using Engine.BuiltIn.Drawers.Water;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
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
        /// Returns true if the buffers were ready
        /// </summary>
        public bool BuffersReady
        {
            get
            {
                if (vertexBuffer?.Ready != true)
                {
                    return false;
                }

                if (indexBuffer?.Ready != true)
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

            // Sample the resolved opaque scene for refraction when the renderer provides it;
            // otherwise the shader falls back to its procedural bottom color
            var refractionTarget = Scene.SceneRenderer?.GetResource(SceneRendererResults.SceneObjectsResolve);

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
            };
            waterDrawer.UpdateWater(dc, waterState);
            waterDrawer.UpdateRefraction(refractionTarget);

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
