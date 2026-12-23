using Engine.Mathematics;
using System.Runtime.InteropServices;

namespace Engine.BuiltIn.Drawers.PostProcess
{
    /// <summary>
    /// Ambient occlusion per pass data structure
    /// </summary>
    [StructLayout(LayoutKind.Explicit, Size = 16)]
    struct PerPassAO : IBufferData
    {
        public static PerPassAO Build(BuiltInPostProcessState state)
        {
            return new PerPassAO
            {
                Radius = state.AmbientOcclusionRadius,
                Bias = state.AmbientOcclusionBias,
                Power = state.AmbientOcclusionPower,
                Intensity = state.AmbientOcclusionIntensity,
            };
        }

        [FieldOffset(0)]
        public float Radius;
        [FieldOffset(4)]
        public float Bias;
        [FieldOffset(8)]
        public float Power;
        [FieldOffset(12)]
        public float Intensity;

        /// <inheritdoc/>
        public readonly uint GetStride()
        {
            return (uint)Marshal.SizeOf<PerPassAO>();
        }
    }

    /// <summary>
    /// Ambient occlusion temporal accumulation per pass data structure
    /// </summary>
    [StructLayout(LayoutKind.Explicit, Size = 80)]
    struct PerPassAOTemporal : IBufferData
    {
        /// <summary>
        /// Builds the temporal accumulation buffer
        /// </summary>
        /// <param name="previousViewProjection">Previous frame view projection, used to reproject the history</param>
        /// <param name="historyValid">True when there is a valid history to blend</param>
        public static PerPassAOTemporal Build(Matrix4x4 previousViewProjection, bool historyValid)
        {
            return new PerPassAOTemporal
            {
                PreviousViewProjection = previousViewProjection,
                HistoryValid = historyValid ? 1f : 0f,
            };
        }

        [FieldOffset(0)]
        public Matrix4x4 PreviousViewProjection;
        [FieldOffset(64)]
        public float HistoryValid;

        /// <inheritdoc/>
        public readonly uint GetStride()
        {
            return (uint)Marshal.SizeOf<PerPassAOTemporal>();
        }
    }
}