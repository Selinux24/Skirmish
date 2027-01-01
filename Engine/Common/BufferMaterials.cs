using Engine.Mathematics;
using System.Runtime.InteropServices;

namespace Engine.Common
{
    /// <summary>
    /// Material buffer
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct BufferMaterials : IBufferData
    {
        /// <summary>
        /// Material block 1 - Algorithm
        /// </summary>
        public uint Algorithm;
        /// <summary>
        /// Material block 1 - Padding
        /// </summary>
        public uint Pad12;
        /// <summary>
        /// Material block 1 - Padding
        /// </summary>
        public uint Pad13;
        /// <summary>
        /// Material block 1 - Padding
        /// </summary>
        public uint Pad14;
        /// <summary>
        /// Material block 2 - Metallic
        /// </summary>
        public float Metallic;
        /// <summary>
        /// Material block 2 - Roughness
        /// </summary>
        public float Roughness;
        /// <summary>
        /// Material block 2 - Padding
        /// </summary>
        public float Pad23;
        /// <summary>
        /// Material block 2 - Padding
        /// </summary>
        public float Pad24;
        /// <summary>
        /// Material block 3 - Diffuse color
        /// </summary>
        public Color4 Diffuse;
        /// <summary>
        /// Material block 4 - Emissive color
        /// </summary>
        public Color4 Emissive;
        /// <summary>
        /// Material block 5 - Ambient color
        /// </summary>
        public Color4 Ambient;
        /// <summary>
        /// Material block 6 - Specular color
        /// </summary>
        public Color4 Specular;

        /// <summary>
        /// Packs current instance into a Vector4 array
        /// </summary>
        /// <returns>Returns the packed material</returns>
        /// <remarks>The entry count must stay synchronized with MATERIAL_STRIDE in IncMaterials.hlsl</remarks>
        public readonly Vector4[] Pack()
        {
            return
            [
                new Vector4(Algorithm, Pad12, Pad13, Pad14),
                new Vector4(Metallic, Roughness, Pad23, Pad24),
                Diffuse,
                Emissive,
                Ambient,
                Specular,
            ];
        }

        /// <summary>
        /// Size in bytes
        /// </summary>
        public readonly uint GetStride()
        {
#if DEBUG
            uint size = (uint)Marshal.SizeOf<BufferMaterials>();
            if (size % 8 != 0) throw new EngineException("Buffer strides must be divisible by 8 in order to be sent to shaders and effects as arrays");
            return size;
#else
            return (uint)Marshal.SizeOf<BufferMaterials>();
#endif
        }
    };
}
