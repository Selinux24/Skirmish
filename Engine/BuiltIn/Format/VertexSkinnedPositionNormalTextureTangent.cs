using Engine.Common;
using Engine.Mathematics;
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.BuiltIn.Format
{
    using Format = Vortice.DXGI.Format;

    /// <summary>
    /// Skinned position normal texture and tangent vertex format
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct VertexSkinnedPositionNormalTextureTangent : ISkinnedVertexData
    {
        /// <summary>
        /// Defined input colection
        /// </summary>
        /// <param name="slot">Slot</param>
        /// <returns>Returns input elements</returns>
        public static EngineInputElement[] Input(uint slot)
        {
            return
            [
                new ("POSITION", 0, Format.R32G32B32_Float, 0, slot, EngineInputClassification.PerVertexData, 0),
                new ("NORMAL", 0, Format.R32G32B32_Float, 12, slot, EngineInputClassification.PerVertexData, 0),
                new ("TEXCOORD", 0, Format.R32G32_Float, 24, slot, EngineInputClassification.PerVertexData, 0),
                new ("TANGENT", 0, Format.R32G32B32_Float, 32, slot, EngineInputClassification.PerVertexData, 0),
                new ("WEIGHTS", 0, Format.R32G32B32_Float, 44, slot, EngineInputClassification.PerVertexData, 0),
                new ("BONEINDICES", 0, Format.R8G8B8A8_UInt, 56, slot, EngineInputClassification.PerVertexData, 0 ),
            ];
        }
        /// <summary>
        /// Converts a vertex data list to a vertex array
        /// </summary>
        /// <param name="vertices">Vertices list</param>
        public static Task<VertexSkinnedPositionNormalTextureTangent[]> Convert(VertexData[] vertices, Weight[] weights, string[] skinBoneNames, CancellationToken cancellationToken = default)
        {
            return Task.Run(() =>
            {
                ArgumentNullException.ThrowIfNull(vertices);
                ArgumentNullException.ThrowIfNull(weights);
                ArgumentNullException.ThrowIfNull(skinBoneNames);

                var res = new VertexSkinnedPositionNormalTextureTangent[vertices.Length];

                Parallel.For(0, vertices.Length, new ParallelOptions { CancellationToken = cancellationToken }, (index) =>
                {
                    var v = vertices[index];

                    var p = v.Position ?? Vector3.Zero;
                    var n = v.Normal ?? Vector3.Zero;
                    var t = v.Texture ?? Vector2.Zero;
                    var tn = v.Tangent ?? Vector3.UnitX;

                    var vw = Array.FindAll(weights, w => w.VertexIndex == v.VertexIndex);
                    int vwCount = vw?.Length ?? 0;

                    float wg0 = vwCount > 0 ? vw[0].WeightValue : 0f;
                    float wg1 = vwCount > 1 ? vw[1].WeightValue : 0f;
                    float wg2 = vwCount > 2 ? vw[2].WeightValue : 0f;

                    int bn0 = vwCount > 0 ? Math.Max(0, Array.IndexOf(skinBoneNames, vw[0].Joint)) : 0;
                    int bn1 = vwCount > 1 ? Math.Max(0, Array.IndexOf(skinBoneNames, vw[1].Joint)) : 0;
                    int bn2 = vwCount > 2 ? Math.Max(0, Array.IndexOf(skinBoneNames, vw[2].Joint)) : 0;
                    int bn3 = vwCount > 3 ? Math.Max(0, Array.IndexOf(skinBoneNames, vw[3].Joint)) : 0;

                    res[index] = new VertexSkinnedPositionNormalTextureTangent
                    {
                        Position = p,
                        Normal = n,
                        Texture = t,
                        Tangent = tn,
                        Weight1 = wg0,
                        Weight2 = wg1,
                        Weight3 = wg2,
                        BoneIndex1 = (byte)bn0,
                        BoneIndex2 = (byte)bn1,
                        BoneIndex3 = (byte)bn2,
                        BoneIndex4 = (byte)bn3,
                    };
                });

                return res;
            }, cancellationToken);
        }

        /// <summary>
        /// Position
        /// </summary>
        public Vector3 Position;
        /// <summary>
        /// Normal
        /// </summary>
        public Vector3 Normal;
        /// <summary>
        /// Texture
        /// </summary>
        public Vector2 Texture;
        /// <summary>
        /// Tangent
        /// </summary>
        public Vector3 Tangent;
        /// <summary>
        /// Weight 1
        /// </summary>
        public float Weight1;
        /// <summary>
        /// Weight 2
        /// </summary>
        public float Weight2;
        /// <summary>
        /// Weight 3
        /// </summary>
        public float Weight3;
        /// <summary>
        /// Bone 1
        /// </summary>
        public byte BoneIndex1;
        /// <summary>
        /// Bone 2
        /// </summary>
        public byte BoneIndex2;
        /// <summary>
        /// Bone 3
        /// </summary>
        public byte BoneIndex3;
        /// <summary>
        /// Bone 4
        /// </summary>
        public byte BoneIndex4;

        /// <inheritdoc/>
        public readonly bool HasChannel(VertexDataChannels channel)
        {
            if (channel == VertexDataChannels.Position) return true;
            else if (channel == VertexDataChannels.Normal) return true;
            else if (channel == VertexDataChannels.Texture) return true;
            else if (channel == VertexDataChannels.Tangent) return true;
            else if (channel == VertexDataChannels.Weights) return true;
            else if (channel == VertexDataChannels.BoneIndices) return true;
            else return false;
        }
        /// <inheritdoc/>
        public readonly T GetChannelValue<T>(VertexDataChannels channel)
        {
            if (channel == VertexDataChannels.Position) return (T)(object)Position;
            else if (channel == VertexDataChannels.Normal) return (T)(object)Normal;
            else if (channel == VertexDataChannels.Texture) return (T)(object)Texture;
            else if (channel == VertexDataChannels.Tangent) return (T)(object)Tangent;
            else if (channel == VertexDataChannels.Weights) return (T)(object)(new[] { Weight1, Weight2, Weight3, 1.0f - Weight1 - Weight2 - Weight3 });
            else if (channel == VertexDataChannels.BoneIndices) return (T)(object)(new[] { BoneIndex1, BoneIndex2, BoneIndex3, BoneIndex4 });
            else throw new EngineException($"Channel data not found: {channel}");
        }
        /// <inheritdoc/>
        public void SetChannelValue<T>(VertexDataChannels channel, T value)
        {
            if (channel == VertexDataChannels.Position) Position = (Vector3)(object)value;
            else if (channel == VertexDataChannels.Normal) Normal = (Vector3)(object)value;
            else if (channel == VertexDataChannels.Texture) Texture = (Vector2)(object)value;
            else if (channel == VertexDataChannels.Tangent) Tangent = (Vector3)(object)value;
            else if (channel == VertexDataChannels.Weights)
            {
                float[] weights = (float[])(object)value;

                Weight1 = weights[0];
                Weight2 = weights[1];
                Weight3 = weights[2];
            }
            else if (channel == VertexDataChannels.BoneIndices)
            {
                byte[] boneIndices = (byte[])(object)value;

                BoneIndex1 = boneIndices[0];
                BoneIndex2 = boneIndices[1];
                BoneIndex3 = boneIndices[2];
                BoneIndex4 = boneIndices[3];
            }
            else throw new EngineException($"Channel data not found: {channel}");
        }

        /// <inheritdoc/>
        public readonly float GetBoneWeight(int index) => index switch
        {
            0 => Weight1,
            1 => Weight2,
            2 => Weight3,
            3 => 1.0f - Weight1 - Weight2 - Weight3,
            _ => throw new ArgumentOutOfRangeException(nameof(index)),
        };
        /// <inheritdoc/>
        public readonly byte GetBoneIndex(int index) => index switch
        {
            0 => BoneIndex1,
            1 => BoneIndex2,
            2 => BoneIndex3,
            3 => BoneIndex4,
            _ => throw new ArgumentOutOfRangeException(nameof(index)),
        };

        /// <inheritdoc/>
        public readonly uint GetStride()
        {
            return (uint)Marshal.SizeOf<VertexSkinnedPositionNormalTextureTangent>();
        }
        /// <inheritdoc/>
        public readonly EngineInputElement[] GetInput(uint slot)
        {
            return Input(slot);
        }

        /// <inheritdoc/>
        public override readonly string ToString()
        {
            return $"Skinned; Position: {Position}; Normal: {Normal}; Texture: {Texture}; Tangent: {Tangent};";
        }
    }
}
