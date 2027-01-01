using Engine.Common;
using Engine.Mathematics;
using System;
using System.Runtime.InteropServices;

namespace Engine.BuiltIn.Drawers
{
    /// <summary>
    /// Built-in shaders
    /// </summary>
    internal static partial class BuiltInShaders
    {
        /// <summary>
        /// Global data structure
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 16)]
        struct Global : IBufferData
        {
            /// <summary>
            /// Builds the main vertex shader global buffer
            /// </summary>
            public static Global Build()
            {
                return new Global();
            }

            /// <summary>
            /// Padding
            /// </summary>
            [FieldOffset(0)]
            public Vector4 PAD0;

            /// <inheritdoc/>
            public readonly uint GetStride()
            {
                return (uint)Marshal.SizeOf<Global>();
            }
        }


        /// <summary>
        /// Per-frame data structure
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 256)]
        struct PerFrame : IBufferData
        {
            /// <summary>
            /// Builds the main vertex shader Per-Frame buffer
            /// </summary>
            /// <param name="context">Draw context</param>
            public static PerFrame Build(DrawContext context)
            {
                return new PerFrame
                {
                    ViewProjection = Matrix4x4.Transpose(context.Camera.ViewProjection),
                    OrthoViewProjection = Matrix4x4.Transpose(context.Form.GetOrthoProjectionMatrix()),
                    EyePosition = context.Camera.Position,
                    ScreenResolution = context.Form.RenderRectangle.BottomRight,
                    TotalTime = context.GameTime.TotalSeconds,
                    ElapsedTime = context.GameTime.ElapsedSeconds,
                    LevelOfDetail = context.GameEnvironment.GetLODDistances(),
                    ShadowIntensity = context.Lights?.ShadowIntensity ?? 0,
                    FogColor = context.Lights?.FogColor ?? Color.Transparent,
                    FogStart = context.Lights?.FogStart ?? 0,
                    FogRange = context.Lights?.FogRange ?? 0,

                    WindStrength = context.GameEnvironment.WindStrength,
                    WindDirection = context.GameEnvironment.WindDirection,

                    GustSpeed = context.GameEnvironment.WindShape.GustSpeed,
                    GustDepth = context.GameEnvironment.WindShape.GustDepth,
                    GustWaveLength = context.GameEnvironment.WindShape.GustWaveLength,
                    SwaySpeed = context.GameEnvironment.WindShape.SwaySpeed,
                    SwayWaveLength = context.GameEnvironment.WindShape.SwayWaveLength,
                    SwayAmplitude = context.GameEnvironment.WindShape.SwayAmplitude,
                    Octave2Speed = context.GameEnvironment.WindShape.Octave2Speed,
                    Octave2Amplitude = context.GameEnvironment.WindShape.Octave2Amplitude,
                };
            }

            /// <summary>
            /// View projection matrix
            /// </summary>
            [FieldOffset(0)]
            public Matrix4x4 ViewProjection;

            /// <summary>
            /// Ortho view projection matrix
            /// </summary>
            [FieldOffset(64)]
            public Matrix4x4 OrthoViewProjection;

            /// <summary>
            /// Eye position
            /// </summary>
            [FieldOffset(128)]
            public Vector3 EyePosition;

            /// <summary>
            /// Screen resolution
            /// </summary>
            [FieldOffset(144)]
            public Vector2 ScreenResolution;
            /// <summary>
            /// Total time
            /// </summary>
            [FieldOffset(152)]
            public float TotalTime;
            /// <summary>
            /// Elapsed time
            /// </summary>
            [FieldOffset(156)]
            public float ElapsedTime;

            /// <summary>
            /// Level of detail values
            /// </summary>
            [FieldOffset(160)]
            public Vector3 LevelOfDetail;
            /// <summary>
            /// Shadow intensity
            /// </summary>
            [FieldOffset(172)]
            public float ShadowIntensity;

            /// <summary>
            /// Fog color
            /// </summary>
            [FieldOffset(176)]
            public Color4 FogColor;

            /// <summary>
            /// Fog start distance
            /// </summary>
            [FieldOffset(192)]
            public float FogStart;
            /// <summary>
            /// Fog range distance
            /// </summary>
            [FieldOffset(196)]
            public float FogRange;

            /// <summary>
            /// Wind strength
            /// </summary>
            [FieldOffset(200)]
            public float WindStrength;
            /// <summary>
            /// Padding to align the wind direction to a 16-byte row
            /// </summary>
            [FieldOffset(204)]
            public float PAD1;

            /// <summary>
            /// Wind direction
            /// </summary>
            [FieldOffset(208)]
            public Vector3 WindDirection;

            /// <summary>
            /// Gust envelope sweep speed
            /// </summary>
            [FieldOffset(220)]
            public float GustSpeed;
            /// <summary>
            /// Gust envelope depth
            /// </summary>
            [FieldOffset(224)]
            public float GustDepth;
            /// <summary>
            /// Gust envelope spatial wave length
            /// </summary>
            [FieldOffset(228)]
            public float GustWaveLength;
            /// <summary>
            /// Main sway frequency
            /// </summary>
            [FieldOffset(232)]
            public float SwaySpeed;

            /// <summary>
            /// Main sway spatial wave length
            /// </summary>
            [FieldOffset(236)]
            public float SwayWaveLength;
            /// <summary>
            /// Global sway amplitude multiplier
            /// </summary>
            [FieldOffset(240)]
            public float SwayAmplitude;
            /// <summary>
            /// Second octave sway frequency
            /// </summary>
            [FieldOffset(244)]
            public float Octave2Speed;
            /// <summary>
            /// Second octave sway amplitude
            /// </summary>
            [FieldOffset(248)]
            public float Octave2Amplitude;

            /// <inheritdoc/>
            public readonly uint GetStride()
            {
                return (uint)Marshal.SizeOf<PerFrame>();
            }
        }


        /// <summary>
        /// Hemispheric light buffer
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 32)]
        struct BufferLightHemispheric : IBufferData
        {
            /// <summary>
            /// Builds a hemispheric light buffer
            /// </summary>
            /// <param name="light">Light</param>
            /// <returns>Returns the new buffer</returns>
            public static BufferLightHemispheric Build(ISceneLightHemispheric light)
            {
                return new BufferLightHemispheric
                {
                    AmbientDown = light?.AmbientDown ?? Color3.Black,
                    AmbientUp = light?.AmbientUp ?? Color3.Black,
                };
            }

            /// <summary>
            /// Ambient Up
            /// </summary>
            [FieldOffset(0)]
            public Color3 AmbientDown;
            /// <summary>
            /// Ambient Down
            /// </summary>
            [FieldOffset(16)]
            public Color3 AmbientUp;

            /// <inheritdoc/>
            public readonly uint GetStride()
            {
                return (uint)Marshal.SizeOf<BufferLightHemispheric>();
            }
        }
        /// <summary>
        /// Per frame data structure
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 32)]
        struct PSHemispheric : IBufferData
        {
            /// <summary>
            /// Builds the main pixel shader Per-Frame buffer with lighting
            /// </summary>
            /// <param name="context">Draw context</param>
            public static PSHemispheric Build(DrawContext context)
            {
                var hemiLight = BufferLightHemispheric.Build(context.Lights?.GetVisibleHemisphericLight());

                return new PSHemispheric
                {
                    HemiLight = hemiLight,
                };
            }

            /// <summary>
            /// Hemispheric light
            /// </summary>
            [FieldOffset(0)]
            public BufferLightHemispheric HemiLight;

            /// <inheritdoc/>
            public readonly uint GetStride()
            {
                return (uint)Marshal.SizeOf<PSHemispheric>();
            }
        }


        /// <summary>
        /// Directional light buffer
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 160)]
        public struct BufferLightDirectional : IBufferData
        {
            /// <summary>
            /// Builds a light buffer collection
            /// </summary>
            /// <param name="lights">Light list</param>
            /// <param name="maxLights">Maximum lights</param>
            /// <param name="lightCount">Returns the assigned light count</param>
            /// <returns>Returns a light buffer collection</returns>
            public static BufferLightDirectional[] Build(ISceneLightDirectional[] lights, int maxLights, out int lightCount)
            {
                ArgumentNullException.ThrowIfNull(lights);

                if (lights.Length == 0)
                {
                    lightCount = 0;

                    return new BufferLightDirectional[maxLights];
                }

                var bDirLights = new BufferLightDirectional[maxLights];

                for (int i = 0; i < Math.Min(lights.Length, maxLights); i++)
                {
                    bDirLights[i] = Build(lights[i]);
                }

                lightCount = Math.Min(lights.Length, maxLights);

                return bDirLights;
            }
            /// <summary>
            /// Builds a light buffer
            /// </summary>
            /// <param name="light">Light</param>
            /// <returns>Returns a light buffer</returns>
            public static BufferLightDirectional Build(ISceneLightDirectional light)
            {
                if (light == null)
                {
                    return new BufferLightDirectional();
                }

                return new BufferLightDirectional
                {
                    DiffuseColor = light.DiffuseColor * light.Brightness,
                    SpecularColor = light.SpecularColor * light.Brightness,
                    DirToLight = -light.Direction,
                    CastShadow = light.CastShadowsMarked ? 1 : 0,
                    ToCascadeOffsetX = light.ToCascadeOffsetX,
                    ToCascadeOffsetY = light.ToCascadeOffsetY,
                    ToCascadeScale = light.ToCascadeScale,
                    ToShadowSpace = Matrix4x4.Transpose(light.ToShadowSpace),
                };
            }

            /// <summary>
            /// Diffuse color
            /// </summary>
            [FieldOffset(0)]
            public Color3 DiffuseColor;

            /// <summary>
            /// Specular color
            /// </summary>
            [FieldOffset(16)]
            public Color3 SpecularColor;

            /// <summary>
            /// Light direction vector
            /// </summary>
            [FieldOffset(32)]
            public Vector3 DirToLight;
            /// <summary>
            /// The light casts shadow
            /// </summary>
            [FieldOffset(44)]
            public float CastShadow;

            /// <summary>
            /// X cascade offsets
            /// </summary>
            [FieldOffset(48)]
            public Vector4 ToCascadeOffsetX;

            /// <summary>
            /// Y cascade offsets
            /// </summary>
            [FieldOffset(64)]
            public Vector4 ToCascadeOffsetY;

            /// <summary>
            /// Cascade scales
            /// </summary>
            [FieldOffset(80)]
            public Vector4 ToCascadeScale;

            /// <summary>
            /// From light view * projection matrix array
            /// </summary>
            [FieldOffset(96)]
            public Matrix4x4 ToShadowSpace;

            /// <inheritdoc/>
            public readonly uint GetStride()
            {
                return (uint)Marshal.SizeOf<BufferLightDirectional>();
            }
        }
        /// <summary>
        /// Per frame data structure
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 16 + (160 * MaxDirectional))]
        struct PSDirectional : IBufferData
        {
            /// <summary>
            /// Maximum directional lights
            /// </summary>
            public const int MaxDirectional = 3;

            /// <summary>
            /// Builds the main pixel shader Per-Frame buffer with lighting
            /// </summary>
            /// <param name="context">Draw context</param>
            public static PSDirectional Build(DrawContext context)
            {
                if (context.Lights == null)
                {
                    return new();
                }

                var dirLights = BufferLightDirectional.Build(context.Lights.GetVisibleDirectionalLights(), MaxDirectional, out int dirLength);

                return new()
                {
                    DirLightsCount = (uint)dirLength,
                    DirLights = dirLights,
                };
            }

            /// <summary>
            /// Directional lights count
            /// </summary>
            [FieldOffset(0)]
            public uint DirLightsCount;
            /// <summary>
            /// Directional lights
            /// </summary>
            [FieldOffset(16), MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxDirectional)]
            public BufferLightDirectional[] DirLights;

            /// <inheritdoc/>
            public readonly uint GetStride()
            {
                return (uint)Marshal.SizeOf<PSDirectional>();
            }
        }


        /// <summary>
        /// Spot light buffer
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 144)]
        public struct BufferLightSpot : IBufferData
        {
            /// <summary>
            /// Builds a light buffer collection
            /// </summary>
            /// <param name="lights">Light list</param>
            /// <param name="maxLights">Maximum lights</param>
            /// <param name="lightCount">Returns the assigned light count</param>
            /// <returns>Returns a light buffer collection</returns>
            public static BufferLightSpot[] Build(ISceneLightSpot[] lights, int maxLights, out int lightCount)
            {
                ArgumentNullException.ThrowIfNull(lights);

                if (lights.Length == 0)
                {
                    lightCount = 0;

                    return new BufferLightSpot[maxLights];
                }

                var bSpotLights = new BufferLightSpot[maxLights];

                for (int i = 0; i < Math.Min(lights.Length, maxLights); i++)
                {
                    bSpotLights[i] = Build(lights[i]);
                }

                lightCount = Math.Min(lights.Length, maxLights);

                return bSpotLights;
            }
            /// <summary>
            /// Builds a light buffer
            /// </summary>
            /// <param name="light">Light</param>
            /// <returns>Returns a light buffer</returns>
            public static BufferLightSpot Build(ISceneLightSpot light)
            {
                if (light == null)
                {
                    return new BufferLightSpot();
                }

                return new BufferLightSpot
                {
                    Position = light.Position,
                    Direction = light.Direction,
                    DiffuseColor = light.DiffuseColor,
                    SpecularColor = light.SpecularColor,
                    Intensity = light.Intensity,
                    Angle = light.FallOffAngleRadians,
                    Radius = light.Radius,
                    CastShadow = light.CastShadowsMarked ? 1 : 0,
                    MapIndex = light.ShadowMapIndex,
                    MapCount = light.ShadowMapCount,
                    FromLightVP = (light.FromLightVP?.Length ?? 0) != 0 ? Matrix4x4.Transpose(light.FromLightVP[0]) : Matrix4x4.Zero,
                };
            }

            /// <summary>
            /// Diffuse color
            /// </summary>
            [FieldOffset(0)]
            public Color3 DiffuseColor;

            /// <summary>
            /// Specular color
            /// </summary>
            [FieldOffset(16)]
            public Color3 SpecularColor;

            /// <summary>
            /// Light position
            /// </summary>
            [FieldOffset(32)]
            public Vector3 Position;
            /// <summary>
            /// Spot radius
            /// </summary>
            [FieldOffset(44)]
            public float Angle;

            /// <summary>
            /// Light direction vector
            /// </summary>
            [FieldOffset(48)]
            public Vector3 Direction;
            /// <summary>
            /// Intensity
            /// </summary>
            [FieldOffset(60)]
            public float Intensity;

            /// <summary>
            /// Light radius
            /// </summary>
            [FieldOffset(64)]
            public float Radius;
            /// <summary>
            /// The light casts shadow
            /// </summary>
            [FieldOffset(68)]
            public float CastShadow;
            /// <summary>
            /// Shadow map index
            /// </summary>
            [FieldOffset(72)]
            public int MapIndex;
            /// <summary>
            /// Sub-shadow map count
            /// </summary>
            [FieldOffset(76)]
            public uint MapCount;

            /// <summary>
            /// From light view * projection matrix array
            /// </summary>
            [FieldOffset(80)]
            public Matrix4x4 FromLightVP;

            /// <inheritdoc/>
            public readonly uint GetStride()
            {
                return (uint)Marshal.SizeOf<BufferLightSpot>();
            }
        }
        /// <summary>
        /// Per frame data structure
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 16 + (144 * MaxSpots))]
        struct PSSpots : IBufferData
        {
            /// <summary>
            /// Maximum spot lights
            /// </summary>
            public const int MaxSpots = 16;

            /// <summary>
            /// Builds the main pixel shader Per-Frame buffer with lighting
            /// </summary>
            /// <param name="context">Draw context</param>
            public static PSSpots Build(DrawContext context)
            {
                var spotLights = BufferLightSpot.Build(context.Lights?.GetVisibleSpotLights(), MaxSpots, out int spotLength);

                return new PSSpots
                {
                    SpotLightsCount = (uint)spotLength,
                    SpotLights = spotLights,
                };
            }

            /// <summary>
            /// Spot lights count
            /// </summary>
            [FieldOffset(0)]
            public uint SpotLightsCount;
            /// <summary>
            /// Spot lights
            /// </summary>
            [FieldOffset(16), MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxSpots)]
            public BufferLightSpot[] SpotLights;

            /// <inheritdoc/>
            public readonly uint GetStride()
            {
                return (uint)Marshal.SizeOf<PSSpots>();
            }
        }


        /// <summary>
        /// Point light buffer
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 80)]
        public struct BufferLightPoint : IBufferData
        {
            /// <summary>
            /// Builds a light buffer collection
            /// </summary>
            /// <param name="lights">Light list</param>
            /// <param name="maxLights">Maximum lights</param>
            /// <param name="lightCount">Returns the assigned light count</param>
            /// <returns>Returns a light buffer collection</returns>
            public static BufferLightPoint[] Build(ISceneLightPoint[] lights, int maxLights, out int lightCount)
            {
                ArgumentNullException.ThrowIfNull(lights);

                if (lights.Length == 0)
                {
                    lightCount = 0;

                    return new BufferLightPoint[maxLights];
                }

                var bPointLights = new BufferLightPoint[maxLights];

                for (int i = 0; i < Math.Min(lights.Length, maxLights); i++)
                {
                    bPointLights[i] = Build(lights[i]);
                }

                lightCount = Math.Min(lights.Length, maxLights);

                return bPointLights;
            }
            /// <summary>
            /// Builds a light buffer
            /// </summary>
            /// <param name="light">Light</param>
            /// <returns>Returns a light buffer</returns>
            public static BufferLightPoint Build(ISceneLightPoint light)
            {
                if (light == null)
                {
                    return new BufferLightPoint();
                }

                float radius = light.Radius;
                var perspectiveMatrix = Matrix4x4.PerspectiveFovLH(MathUtils.PiOver2, 1, 0.1f, radius + 0.1f);

                return new BufferLightPoint
                {
                    Position = light.Position,
                    DiffuseColor = light.DiffuseColor,
                    SpecularColor = light.SpecularColor,
                    Intensity = light.Intensity,
                    Radius = radius,
                    CastShadow = light.CastShadowsMarked ? 1 : 0,
                    MapIndex = light.ShadowMapIndex,
                    PerspectiveValues = new Vector2(perspectiveMatrix[2, 2], perspectiveMatrix[3, 2]),
                };
            }

            /// <summary>
            /// Diffuse color
            /// </summary>
            [FieldOffset(0)]
            public Color3 DiffuseColor;

            /// <summary>
            /// Specular color
            /// </summary>
            [FieldOffset(16)]
            public Color3 SpecularColor;

            /// <summary>
            /// Light position
            /// </summary>
            [FieldOffset(32)]
            public Vector3 Position;
            /// <summary>
            /// Intensity
            /// </summary>
            [FieldOffset(44)]
            public float Intensity;

            /// <summary>
            /// Light radius
            /// </summary>
            [FieldOffset(48)]
            public float Radius;
            /// <summary>
            /// The light casts shadow
            /// </summary>
            [FieldOffset(52)]
            public float CastShadow;
            /// <summary>
            /// Perspective values
            /// </summary>
            [FieldOffset(56)]
            public Vector2 PerspectiveValues;

            /// <summary>
            /// Shadow map index
            /// </summary>
            [FieldOffset(64)]
            public int MapIndex;

            /// <inheritdoc/>
            public readonly uint GetStride()
            {
                return (uint)Marshal.SizeOf<BufferLightPoint>();
            }
        }
        /// <summary>
        /// Per frame data structure
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 16 + (80 * MaxPoints))]
        struct PSPoints : IBufferData
        {
            /// <summary>
            /// Maximum point lights
            /// </summary>
            public const int MaxPoints = 16;

            /// <summary>
            /// Builds the main pixel shader Per-Frame buffer with lighting
            /// </summary>
            /// <param name="context">Draw context</param>
            public static PSPoints Build(DrawContext context)
            {
                var pointLights = BufferLightPoint.Build(context.Lights?.GetVisiblePointLights(), MaxPoints, out int pointLength);

                return new PSPoints
                {
                    PointLightsCount = (uint)pointLength,
                    PointLights = pointLights,
                };
            }

            /// <summary>
            /// Point lights count
            /// </summary>
            [FieldOffset(0)]
            public uint PointLightsCount;
            /// <summary>
            /// Point lights
            /// </summary>
            [FieldOffset(16), MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxPoints)]
            public BufferLightPoint[] PointLights;

            /// <inheritdoc/>
            public readonly uint GetStride()
            {
                return (uint)Marshal.SizeOf<PSPoints>();
            }
        }
    }
}
