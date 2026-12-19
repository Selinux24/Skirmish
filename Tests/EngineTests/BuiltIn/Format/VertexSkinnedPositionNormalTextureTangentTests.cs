using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Runtime.InteropServices;

namespace EngineTests.BuiltIn.Format
{
    /// <summary>
    /// Tests for the skinned position normal texture tangent vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexSkinnedPositionNormalTextureTangentTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly Vector3 NormalValue = new(0f, 1f, 0f);
        static readonly Vector3 TangentValue = new(1f, 0f, 0f);
        static readonly Vector2 TextureValue = new(0.4f, 0.5f);
        static readonly float[] valueFloats = [0.5f, 0.3f, 0.1f, 0.1f];
        static readonly byte[] valueBytes = [1, 2, 3, 4];

        [TestMethod]
        public void HasChannel_PositionNormalTextureTangentWeightsBones_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexSkinnedPositionNormalTextureTangent().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
            Assert.IsTrue(new VertexSkinnedPositionNormalTextureTangent().HasChannel(VertexDataChannels.Normal), "The format must expose the normal channel");
            Assert.IsTrue(new VertexSkinnedPositionNormalTextureTangent().HasChannel(VertexDataChannels.Texture), "The format must expose the texture channel");
            Assert.IsTrue(new VertexSkinnedPositionNormalTextureTangent().HasChannel(VertexDataChannels.Tangent), "The format must expose the tangent channel");
            Assert.IsTrue(new VertexSkinnedPositionNormalTextureTangent().HasChannel(VertexDataChannels.Weights), "The format must expose the weights channel");
            Assert.IsTrue(new VertexSkinnedPositionNormalTextureTangent().HasChannel(VertexDataChannels.BoneIndices), "The format must expose the bone indices channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexSkinnedPositionNormalTextureTangent().HasChannel(VertexDataChannels.Color), "The format must not expose the color channel");
            Assert.IsFalse(new VertexSkinnedPositionNormalTextureTangent().HasChannel(VertexDataChannels.Size), "The format must not expose the size channel");
        }

        [TestMethod]
        public void GetChannelValue_ShouldReturnStoredValues()
        {
            var vertex = new VertexSkinnedPositionNormalTextureTangent
            {
                Position = PositionValue,
                Normal = NormalValue,
                Texture = TextureValue,
                Tangent = TangentValue,
                Weight1 = 0.5f,
                Weight2 = 0.3f,
                Weight3 = 0.1f,
                BoneIndex1 = 1,
                BoneIndex2 = 2,
                BoneIndex3 = 3,
                BoneIndex4 = 4,
            };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
            Assert.AreEqual(NormalValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Normal), "The normal channel must return the stored value");
            Assert.AreEqual(TextureValue, vertex.GetChannelValue<Vector2>(VertexDataChannels.Texture), "The texture channel must return the stored value");
            Assert.AreEqual(TangentValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Tangent), "The tangent channel must return the stored value");

            var weights = vertex.GetChannelValue<float[]>(VertexDataChannels.Weights);
            Assert.HasCount(4, weights, "The weights channel must return four values");
            Assert.AreEqual(0.5f, weights[0], "The first weight must match");
            Assert.AreEqual(0.1f, weights[3], 0.0001f, "The last weight must complement the sum to one");

            var bones = vertex.GetChannelValue<byte[]>(VertexDataChannels.BoneIndices);
            Assert.HasCount(4, bones, "The bone indices channel must return four values");
            Assert.AreEqual(1, bones[0], "The first bone index must match");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexSkinnedPositionNormalTextureTangent().GetChannelValue<Color4>(VertexDataChannels.Color));
        }

        [TestMethod]
        public void SetChannelValue_ShouldSetFields()
        {
            var vertex = new VertexSkinnedPositionNormalTextureTangent();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);
            vertex.SetChannelValue(VertexDataChannels.Normal, NormalValue);
            vertex.SetChannelValue(VertexDataChannels.Texture, TextureValue);
            vertex.SetChannelValue(VertexDataChannels.Tangent, TangentValue);
            vertex.SetChannelValue(VertexDataChannels.Weights, valueFloats);
            vertex.SetChannelValue(VertexDataChannels.BoneIndices, valueBytes);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
            Assert.AreEqual(NormalValue, vertex.Normal, "The normal channel must store the value");
            Assert.AreEqual(TextureValue, vertex.Texture, "The texture channel must store the value");
            Assert.AreEqual(TangentValue, vertex.Tangent, "The tangent channel must store the value");
            Assert.AreEqual(0.5f, vertex.Weight1, "The first weight must be stored");
            Assert.AreEqual(1, vertex.BoneIndex1, "The first bone index must be stored");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexSkinnedPositionNormalTextureTangent().SetChannelValue(VertexDataChannels.Color, Color4.White));
        }

        [TestMethod]
        public void GetBoneWeight_ShouldReturnEachSlot()
        {
            var vertex = new VertexSkinnedPositionNormalTextureTangent { Weight1 = 0.5f, Weight2 = 0.3f, Weight3 = 0.1f };

            Assert.AreEqual(0.5f, vertex.GetBoneWeight(0), "The first bone weight must match");
            Assert.AreEqual(0.3f, vertex.GetBoneWeight(1), "The second bone weight must match");
            Assert.AreEqual(0.1f, vertex.GetBoneWeight(2), "The third bone weight must match");
            Assert.AreEqual(0.1f, vertex.GetBoneWeight(3), 0.0001f, "The last bone weight must complement the sum to one");
        }

        [TestMethod]
        public void GetBoneWeight_InvalidIndex_ShouldThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VertexSkinnedPositionNormalTextureTangent().GetBoneWeight(4));
        }

        [TestMethod]
        public void GetBoneIndex_ShouldReturnEachSlot()
        {
            var vertex = new VertexSkinnedPositionNormalTextureTangent { BoneIndex1 = 1, BoneIndex2 = 2, BoneIndex3 = 3, BoneIndex4 = 4 };

            Assert.AreEqual(1, vertex.GetBoneIndex(0), "The first bone index must match");
            Assert.AreEqual(4, vertex.GetBoneIndex(3), "The last bone index must match");
        }

        [TestMethod]
        public void GetBoneIndex_InvalidIndex_ShouldThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VertexSkinnedPositionNormalTextureTangent().GetBoneIndex(-1));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexSkinnedPositionNormalTextureTangent>(), new VertexSkinnedPositionNormalTextureTangent().GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexSkinnedPositionNormalTextureTangent().GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexSkinnedPositionNormalTextureTangent.Input(1);
            var actual = new VertexSkinnedPositionNormalTextureTangent().GetInput(1);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("NORMAL", actual[1].SemanticName, "The second semantic must be NORMAL");
            Assert.AreEqual("TEXCOORD", actual[2].SemanticName, "The third semantic must be TEXCOORD");
            Assert.AreEqual("TANGENT", actual[3].SemanticName, "The fourth semantic must be TANGENT");
            Assert.AreEqual("WEIGHTS", actual[4].SemanticName, "The fifth semantic must be WEIGHTS");
            Assert.AreEqual("BONEINDICES", actual[5].SemanticName, "The sixth semantic must be BONEINDICES");
            Assert.AreEqual(1u, actual[0].Slot, "The slot must propagate");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_ShouldMatchAllComponents()
        {
            var boneNames = new[] { "boneA", "boneB" };
            var data = new[]
            {
                new VertexData { VertexIndex = 0, Position = PositionValue, Normal = NormalValue, Texture = TextureValue, Tangent = TangentValue },
                new VertexData { VertexIndex = 1 },
            };
            var weights = new[]
            {
                new Weight { VertexIndex = 0, Joint = "boneA", WeightValue = 0.6f },
                new Weight { VertexIndex = 0, Joint = "boneB", WeightValue = 0.4f },
            };

            var result = await VertexSkinnedPositionNormalTextureTangent.Convert(data, weights, boneNames);

            Assert.HasCount(2, result, "The converted array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The provided position must be used");
            Assert.AreEqual(NormalValue, result[0].Normal, "The provided normal must be used");
            Assert.AreEqual(TextureValue, result[0].Texture, "The provided texture must be used");
            Assert.AreEqual(TangentValue, result[0].Tangent, "The provided tangent must be used");
            Assert.AreEqual(0.6f, result[0].Weight1, "The first weight must match");
            Assert.AreEqual(0.4f, result[0].Weight2, "The second weight must match");
            Assert.AreEqual(0, result[0].BoneIndex1, "The first joint must resolve to boneA");
            Assert.AreEqual(1, result[0].BoneIndex2, "The second joint must resolve to boneB");

            Assert.AreEqual(Vector3.Zero, result[1].Position, "A missing position must default to zero");
            Assert.AreEqual(Vector3.Zero, result[1].Normal, "A missing normal must default to zero");
            Assert.AreEqual(Vector2.Zero, result[1].Texture, "A missing texture must default to zero");
            Assert.AreEqual(Vector3.UnitX, result[1].Tangent, "A missing tangent must default to the X axis");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_NullArguments_ShouldThrow()
        {
            var data = new VertexData[] { new() { VertexIndex = 0 } };
            var weights = Array.Empty<Weight>();
            var boneNames = new[] { "boneA" };

            try
            {
                await VertexSkinnedPositionNormalTextureTangent.Convert(null, weights, boneNames);
                Assert.Fail("A null vertices input must throw");
            }
            catch (ArgumentNullException)
            {
                // Expected
            }

            try
            {
                await VertexSkinnedPositionNormalTextureTangent.Convert(data, null, boneNames);
                Assert.Fail("A null weights input must throw");
            }
            catch (ArgumentNullException)
            {
                // Expected
            }

            try
            {
                await VertexSkinnedPositionNormalTextureTangent.Convert(data, weights, null);
                Assert.Fail("A null bone names input must throw");
            }
            catch (ArgumentNullException)
            {
                // Expected
            }
        }

        [TestMethod]
        public void ToString_ShouldMentionSkinnedChannels()
        {
            var text = new VertexSkinnedPositionNormalTextureTangent
            {
                Position = PositionValue,
                Normal = NormalValue,
                Texture = TextureValue,
                Tangent = TangentValue,
            }.ToString();

            Assert.Contains("Skinned", text, "The representation must mention the skinned flag");
            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains("Normal", text, "The representation must mention the normal");
            Assert.Contains("Texture", text, "The representation must mention the texture");
            Assert.Contains("Tangent", text, "The representation must mention the tangent");
        }
    }
}