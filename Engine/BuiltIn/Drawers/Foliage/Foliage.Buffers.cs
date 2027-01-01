using Engine.Mathematics;
using System.Runtime.InteropServices;

namespace Engine.BuiltIn.Drawers.Foliage
{
    /// <summary>
    /// Per material data structure
    /// </summary>
    [StructLayout(LayoutKind.Explicit, Size = 32)]
    struct PerMaterial : IBufferData
    {
        public static PerMaterial Build(BuiltInFoliageState state)
        {
            return new PerMaterial
            {
                TintColor = state.TintColor,

                MaterialIndex = state.MaterialIndex,
                TextureCount = state.TextureCount,
                NormalMapCount = state.NormalMapCount,
            };
        }

        /// <summary>
        /// Tint color
        /// </summary>
        [FieldOffset(0)]
        public Color4 TintColor;

        /// <summary>
        /// Material index
        /// </summary>
        [FieldOffset(16)]
        public uint MaterialIndex;
        /// <summary>
        /// Texture count
        /// </summary>
        [FieldOffset(20)]
        public uint TextureCount;
        /// <summary>
        /// Normal map count
        /// </summary>
        [FieldOffset(24)]
        public uint NormalMapCount;

        /// <inheritdoc/>
        public readonly uint GetStride()
        {
            return (uint)Marshal.SizeOf<PerMaterial>();
        }
    }

    /// <summary>
    /// Per patch data structure
    /// </summary>
    /// <remarks>
    /// The size must match the HLSL cbPerPatch of Foliage.gs.hlsl (4 packed rows of 16 bytes):
    /// a smaller size leaves the upload short and the shader reads zeros
    /// </remarks>
    [StructLayout(LayoutKind.Explicit, Size = 64)]
    struct PerPatch : IBufferData
    {
        public static PerPatch Build(BuiltInFoliageState state)
        {
            return new PerPatch
            {
                PointOfView = state.PointOfView,

                StartRadius = state.StartRadius,
                EndRadius = state.EndRadius,
                Instances = (uint)state.Instances,

                Delta = state.Delta,

                WindEffect = state.WindEffect,
                WindStrengthScale = state.WindStrengthScale,
            };
        }

        /// <summary>
        /// Point of view
        /// </summary>
        [FieldOffset(0)]
        public Vector3 PointOfView;

        /// <summary>
        /// Drawing start radius
        /// </summary>
        [FieldOffset(16)]
        public float StartRadius;
        /// <summary>
        /// Drawing end radius
        /// </summary>
        [FieldOffset(20)]
        public float EndRadius;
        /// <summary>
        /// Instance count
        /// </summary>
        [FieldOffset(24)]
        public uint Instances;

        /// <summary>
        /// Position delta for additional instances
        /// </summary>
        [FieldOffset(32)]
        public Vector3 Delta;

        /// <summary>
        /// Wind effect
        /// </summary>
        [FieldOffset(48)]
        public float WindEffect;
        /// <summary>
        /// Per-channel wind strength scale (wind effect and stiffness)
        /// </summary>
        [FieldOffset(52)]
        public float WindStrengthScale;

        /// <inheritdoc/>
        public readonly uint GetStride()
        {
            return (uint)Marshal.SizeOf<PerPatch>();
        }
    }
}
