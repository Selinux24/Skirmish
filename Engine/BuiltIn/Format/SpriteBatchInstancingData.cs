using Engine.Common;
using Engine.Mathematics;
using System.Runtime.InteropServices;

namespace Engine.BuiltIn.Format
{
    using Format = Vortice.DXGI.Format;

    /// <summary>
    /// Sprite batch instancing data
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="local">Local transform</param>
    /// <param name="tintColor">Tint color</param>
    /// <param name="textureIndex">Texture index in the texture array</param>
    [StructLayout(LayoutKind.Sequential)]
    public struct SpriteBatchInstancingData(Matrix4x4 local, Color4 tintColor, uint textureIndex = 0) : IInstacingData
    {
        private const string LocalTransformString = "localTransform";
        private const string TintColorString = "tintColor";
        private const string TextureIndexString = "textureIndex";

        /// <summary>
        /// Local transformation for the sprite
        /// </summary>
        public Matrix4x4 Local = local;
        /// <summary>
        /// Tint color
        /// </summary>
        public Color4 TintColor = tintColor;
        /// <summary>
        /// Texture index in the texture array
        /// </summary>
        public uint TextureIndex = textureIndex;

        /// <inheritdoc/>
        public readonly EngineInputElement[] GetInput(uint slot)
        {
            return
            [
                new (LocalTransformString, 0, Format.R32G32B32A32_Float, 0, slot, EngineInputClassification.PerInstanceData, 1),
                new (LocalTransformString, 1, Format.R32G32B32A32_Float, 16, slot, EngineInputClassification.PerInstanceData, 1),
                new (LocalTransformString, 2, Format.R32G32B32A32_Float, 32, slot, EngineInputClassification.PerInstanceData, 1),
                new (LocalTransformString, 3, Format.R32G32B32A32_Float, 48, slot, EngineInputClassification.PerInstanceData, 1),
                new (TintColorString, 0, Format.R32G32B32A32_Float, 64, slot, EngineInputClassification.PerInstanceData, 1),
                new (TextureIndexString, 0, Format.R32_UInt, 80, slot, EngineInputClassification.PerInstanceData, 1),
            ];
        }

        /// <inheritdoc/>
        public readonly uint GetStride()
        {
            return (uint)Marshal.SizeOf<SpriteBatchInstancingData>();
        }
    }
}