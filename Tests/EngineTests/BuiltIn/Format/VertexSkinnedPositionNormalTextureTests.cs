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
    /// Tests for the skinned position normal texture vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexSkinnedPositionNormalTextureTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly Vector3 NormalValue = new(0f, 1f, 0f);
        static readonly Vector2 TextureValue = new(0.4f, 0.5f);
        static readonly float[] valueFloats = [0.5f, 0.3f, 0.1f, 0.1f];
        static readonly byte[] valueBytes = [1, 2, 3, 4];

        [TestMethod]
        public void HasChannel_PositionNormalTextureWeightsBones_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexSkinnedPositionNormalTexture().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
            Assert.IsTrue(new VertexSkinnedPositionNormalTexture().HasChannel(VertexDataChannels.Normal), "The format must expose the normal channel");
            Assert.IsTrue(new VertexSkinnedPositionNormalTexture().HasChannel(VertexDataChannels.Texture), "The format must expose the texture channel");
            Assert.IsTrue(new VertexSkinnedPositionNormalTexture().HasChannel(VertexDataChannels.Weights), "The format must expose the weights channel");
            Assert.IsTrue(new VertexSkinnedPositionNormalTexture().HasChannel(VertexDataChannels.BoneIndices), "The format must expose the bone indices channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexSkinnedPositionNormalTexture().HasChannel(VertexDataChannels.Color), "The format must not expose the color channel");
            Assert.IsFalse(new VertexSkinnedPositionNormalTexture().HasChannel(VertexDataChannels.Tangent), "The format must not expose the tangent channel");
        }

        [TestMethod]
        public void GetChannelValue_ShouldReturnStoredValues()
        {
            var vertex = new VertexSkinnedPositionNormalTexture
            {
                Position = PositionValue,
                Normal = NormalValue,
                Texture = TextureValue,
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
            Assert.Throws<EngineException>(() => new VertexSkinnedPositionNormalTexture().GetChannelValue<Color4>(VertexDataChannels.Color));
        }

        [TestMethod]
        public void SetChannelValue_ShouldSetFields()
        {
            var vertex = new VertexSkinnedPositionNormalTexture();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);
            vertex.SetChannelValue(VertexDataChannels.Normal, NormalValue);
            vertex.SetChannelValue(VertexDataChannels.Texture, TextureValue);
            vertex.SetChannelValue(VertexDataChannels.Weights, valueFloats);
            vertex.SetChannelValue(VertexDataChannels.BoneIndices, valueBytes);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
            Assert.AreEqual(NormalValue, vertex.Normal, "The normal channel must store the value");
            Assert.AreEqual(TextureValue, vertex.Texture, "The texture channel must store the value");
            Assert.AreEqual(0.5f, vertex.Weight1, "The first weight must be stored");
            Assert.AreEqual(1, vertex.BoneIndex1, "The first bone index must be stored");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexSkinnedPositionNormalTexture().SetChannelValue(VertexDataChannels.Color, Color4.White));
        }

        [TestMethod]
        public void GetBoneWeight_ShouldReturnEachSlot()
        {
            var vertex = new VertexSkinnedPositionNormalTexture { Weight1 = 0.5f, Weight2 = 0.3f, Weight3 = 0.1f };

            Assert.AreEqual(0.5f, vertex.GetBoneWeight(0), "The first bone weight must match");
            Assert.AreEqual(0.3f, vertex.GetBoneWeight(1), "The second bone weight must match");
            Assert.AreEqual(0.1f, vertex.GetBoneWeight(2), "The third bone weight must match");
            Assert.AreEqual(0.1f, vertex.GetBoneWeight(3), 0.0001f, "The last bone weight must complement the sum to one");
        }

        [TestMethod]
        public void GetBoneWeight_InvalidIndex_ShouldThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VertexSkinnedPositionNormalTexture().GetBoneWeight(4));
        }

        [TestMethod]
        public void GetBoneIndex_ShouldReturnEachSlot()
        {
            var vertex = new VertexSkinnedPositionNormalTexture { BoneIndex1 = 1, BoneIndex2 = 2, BoneIndex3 = 3, BoneIndex4 = 4 };

            Assert.AreEqual(1, vertex.GetBoneIndex(0), "The first bone index must match");
            Assert.AreEqual(4, vertex.GetBoneIndex(3), "The last bone index must match");
        }

        [TestMethod]
        public void GetBoneIndex_InvalidIndex_ShouldThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VertexSkinnedPositionNormalTexture().GetBoneIndex(-1));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexSkinnedPositionNormalTexture>(), new VertexSkinnedPositionNormalTexture().GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexSkinnedPositionNormalTexture().GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexSkinnedPositionNormalTexture.Input(0);
            var actual = new VertexSkinnedPositionNormalTexture().GetInput(0);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("NORMAL", actual[1].SemanticName, "The second semantic must be NORMAL");
            Assert.AreEqual("TEXCOORD", actual[2].SemanticName, "The third semantic must be TEXCOORD");
            Assert.AreEqual("WEIGHTS", actual[3].SemanticName, "The fourth semantic must be WEIGHTS");
            Assert.AreEqual("BONEINDICES", actual[4].SemanticName, "The fifth semantic must be BONEINDICES");
            Assert.AreEqual(EngineInputClassification.PerVertexData, actual[0].Classification, "The classification must be per vertex data");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_ShouldMatchWeightsNormalsAndTextures()
        {
            var boneNames = new[] { "boneA", "boneB" };
            var data = new[]
            {
                new VertexData { VertexIndex = 0, Position = PositionValue, Normal = NormalValue, Texture = TextureValue },
                new VertexData { VertexIndex = 1 },
            };
            var weights = new[]
            {
                new Weight { VertexIndex = 0, Joint = "boneB", WeightValue = 1f },
            };

            var result = await VertexSkinnedPositionNormalTexture.Convert(data, weights, boneNames);

            Assert.HasCount(2, result, "The converted array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The provided position must be used");
            Assert.AreEqual(NormalValue, result[0].Normal, "The provided normal must be used");
            Assert.AreEqual(TextureValue, result[0].Texture, "The provided texture must be used");
            Assert.AreEqual(1f, result[0].Weight1, "The weight must match");
            Assert.AreEqual(1, result[0].BoneIndex1, "The joint must resolve to its bone index");

            Assert.AreEqual(Vector3.Zero, result[1].Position, "A missing position must default to zero");
            Assert.AreEqual(Vector3.Zero, result[1].Normal, "A missing normal must default to zero");
            Assert.AreEqual(Vector2.Zero, result[1].Texture, "A missing texture must default to zero");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_NullArguments_ShouldThrow()
        {
            var data = new VertexData[] { new() { VertexIndex = 0 } };
            var weights = Array.Empty<Weight>();
            var boneNames = new[] { "boneA" };

            try
            {
                await VertexSkinnedPositionNormalTexture.Convert(null, weights, boneNames);
                Assert.Fail("A null vertices input must throw");
            }
            catch (ArgumentNullException)
            {
                // Expected
            }

            try
            {
                await VertexSkinnedPositionNormalTexture.Convert(data, null, boneNames);
                Assert.Fail("A null weights input must throw");
            }
            catch (ArgumentNullException)
            {
                // Expected
            }

            try
            {
                await VertexSkinnedPositionNormalTexture.Convert(data, weights, null);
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
            var text = new VertexSkinnedPositionNormalTexture { Position = PositionValue, Normal = NormalValue, Texture = TextureValue }.ToString();

            Assert.Contains("Skinned", text, "The representation must mention the skinned flag");
            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains("Normal", text, "The representation must mention the normal");
            Assert.Contains("Texture", text, "The representation must mention the texture");
        }
    }
}