using Engine.Common;
using Engine.Mathematics;
using System.Runtime.InteropServices;

namespace Engine.BuiltIn.Drawers.Water
{
    /// <summary>
    /// Water drawer
    /// </summary>
    public class BuiltInWater : BuiltInDrawer
    {
        #region Buffers

        /// <summary>
        /// Per water data structure
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 80)]
        struct PerWater : IBufferData
        {
            public static PerWater Build(BuiltInWaterState state)
            {
                return new PerWater
                {
                    WaveHeight = state.WaveHeight,
                    WaveChoppy = state.WaveChoppy,
                    WaveSpeed = state.WaveSpeed,
                    WaveFrequency = state.WaveFrequency,

                    WaterColor = state.WaterColor,

                    BaseColor = state.BaseColor,

                    Steps = state.Steps,
                    GeometryIterations = state.GeometryIterations,
                    ColorIterations = state.ColorIterations,

                    RefractionEnabled = state.RefractionEnabled ? 1f : 0f,
                    PlanarReflectionEnabled = state.PlanarReflectionEnabled ? 1f : 0f,
                    Underwater = state.Underwater ? 1f : 0f,
                };
            }

            /// <summary>
            /// Wave height
            /// </summary>
            [FieldOffset(0)]
            public float WaveHeight;
            /// <summary>
            /// Wave choppy
            /// </summary>
            [FieldOffset(4)]
            public float WaveChoppy;
            /// <summary>
            /// Wave speed
            /// </summary>
            [FieldOffset(8)]
            public float WaveSpeed;
            /// <summary>
            /// Wave frequency
            /// </summary>
            [FieldOffset(12)]
            public float WaveFrequency;

            /// <summary>
            /// Water color
            /// </summary>
            [FieldOffset(16)]
            public Color4 WaterColor;

            /// <summary>
            /// Base color
            /// </summary>
            [FieldOffset(32)]
            public Color3 BaseColor;

            /// <summary>
            /// Steps
            /// </summary>
            [FieldOffset(48)]
            public uint Steps;
            /// <summary>
            /// Geometry iterations
            /// </summary>
            [FieldOffset(52)]
            public uint GeometryIterations;
            /// <summary>
            /// Color iterations
            /// </summary>
            [FieldOffset(56)]
            public uint ColorIterations;

            /// <summary>
            /// True when a resolved scene texture is available for the refraction effect
            /// </summary>
            [FieldOffset(60)]
            public float RefractionEnabled;

            /// <summary>
            /// True when a planar reflection texture is available
            /// </summary>
            [FieldOffset(64)]
            public float PlanarReflectionEnabled;

            /// <summary>
            /// True when the camera is below the water plane and the underwater shading applies
            /// </summary>
            [FieldOffset(68)]
            public float Underwater;

            /// <inheritdoc/>
            public readonly uint GetStride()
            {
                return (uint)Marshal.SizeOf<PerWater>();
            }
        }

        /// <summary>
        /// Per water sky data structure, mirroring the sky scattering constant buffer layout
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 112)]
        struct PerWaterSky : IBufferData
        {
            public static PerWaterSky Build(Vector3 lightDirection, WaterSkyState state)
            {
                return new PerWaterSky
                {
                    SphereRadii = new Vector4(
                        state.SphereOuterRadius, state.SphereOuterRadius * state.SphereOuterRadius,
                        state.SphereInnerRadius, state.SphereInnerRadius * state.SphereInnerRadius),

                    ScatteringCoefficients = new Vector4(
                        state.RayleighScattering * state.Brightness, state.RayleighScattering4PI,
                        state.MieScattering * state.Brightness, state.MieScattering4PI),

                    InverseWaveLength = new Vector4(state.InvWaveLength, 1f),

                    Misc = new Vector4(
                        state.PlanetRadius, state.PlanetAtmosphereRadius,
                        state.Scale, state.Scale / state.RayleighScaleDepth),

                    BackColor = state.BackColor,

                    LightDirection = -lightDirection,
                    HDRExposure = state.HdrExposure,

                    Samples = state.Samples,

                    Enabled = state.Enabled ? 1f : 0f,
                };
            }

            /// <summary>
            /// Sphere radii
            /// </summary>
            [FieldOffset(0)]
            public Vector4 SphereRadii;

            /// <summary>
            /// Scattering coefficients
            /// </summary>
            [FieldOffset(16)]
            public Vector4 ScatteringCoefficients;

            /// <summary>
            /// Inverse wave length
            /// </summary>
            [FieldOffset(32)]
            public Vector4 InverseWaveLength;

            /// <summary>
            /// Miscelanea
            /// </summary>
            [FieldOffset(48)]
            public Vector4 Misc;

            /// <summary>
            /// Backcolor
            /// </summary>
            [FieldOffset(64)]
            public Color4 BackColor;

            /// <summary>
            /// Light direction
            /// </summary>
            [FieldOffset(80)]
            public Vector3 LightDirection;
            /// <summary>
            /// HDR exposure
            /// </summary>
            [FieldOffset(92)]
            public float HDRExposure;

            /// <summary>
            /// Number of samples
            /// </summary>
            [FieldOffset(96)]
            public uint Samples;

            /// <summary>
            /// True when a scattering sky is present and the real sky must be used
            /// </summary>
            [FieldOffset(100)]
            public float Enabled;

            /// <inheritdoc/>
            public readonly uint GetStride()
            {
                return (uint)Marshal.SizeOf<PerWaterSky>();
            }
        }

        #endregion

        /// <summary>
        /// Per water constant buffer
        /// </summary>
        private readonly EngineConstantBuffer<PerWater> cbPerWater;

        /// <summary>
        /// Per water sky constant buffer
        /// </summary>
        private readonly EngineConstantBuffer<PerWaterSky> cbWaterSky;

        /// <summary>
        /// Constructor
        /// </summary>
        public BuiltInWater(Game game) : base(game)
        {
            SetVertexShader<WaterVs>();
            SetPixelShader<WaterPs>();

            cbPerWater = BuiltInShaders.GetConstantBuffer<PerWater>();
            cbWaterSky = BuiltInShaders.GetConstantBuffer<PerWaterSky>();
        }

        /// <summary>
        /// Updates the water drawer state
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="state">Drawer state</param>
        public void UpdateWater(IEngineDeviceContext dc, BuiltInWaterState state)
        {
            dc.UpdateConstantBuffer(cbPerWater, PerWater.Build(state));

            var pixelShader = GetPixelShader<WaterPs>();
            pixelShader?.SetPerWaterConstantBuffer(cbPerWater);
        }

        /// <summary>
        /// Updates the water sky scattering state used for the water reflections
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="lightDirection">Key light direction</param>
        /// <param name="state">Sky state</param>
        public void UpdateWaterSky(IEngineDeviceContext dc, Vector3 lightDirection, WaterSkyState state)
        {
            dc.UpdateConstantBuffer(cbWaterSky, PerWaterSky.Build(lightDirection, state));

            var pixelShader = GetPixelShader<WaterPs>();
            pixelShader?.SetWaterSkyConstantBuffer(cbWaterSky);
        }

        /// <summary>
        /// Updates the refraction target used by the water refraction effect
        /// </summary>
        /// <param name="target">Resolved scene texture, null to fall back to the procedural water</param>
        public void UpdateRefraction(EngineShaderResourceView target)
        {
            var pixelShader = GetPixelShader<WaterPs>();
            pixelShader?.SetRefractionTarget(target);
        }

        /// <summary>
        /// Updates the planar reflection target used by the water reflection effect
        /// </summary>
        /// <param name="target">Mirrored scene texture, null to fall back to the scattering sky</param>
        public void UpdateReflection(EngineShaderResourceView target)
        {
            var pixelShader = GetPixelShader<WaterPs>();
            pixelShader?.SetReflectionTarget(target);
        }
    }
}
