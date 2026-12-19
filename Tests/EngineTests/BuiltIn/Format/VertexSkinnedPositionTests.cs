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
    /// Tests for the skinned position vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexSkinnedPositionTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly float[] valueFloats = [0.5f, 0.3f, 0.1f, 0.1f];
        static readonly byte[] valueBytes = [1, 2, 3, 4];

        [TestMethod]
        public void HasChannel_PositionWeightsBones_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexSkinnedPosition().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
            Assert.IsTrue(new VertexSkinnedPosition().HasChannel(VertexDataChannels.Weights), "The format must expose the weights channel");
            Assert.IsTrue(new VertexSkinnedPosition().HasChannel(VertexDataChannels.BoneIndices), "The format must expose the bone indices channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexSkinnedPosition().HasChannel(VertexDataChannels.Normal), "The format must not expose the normal channel");
            Assert.IsFalse(new VertexSkinnedPosition().HasChannel(VertexDataChannels.Texture), "The format must not expose the texture channel");
        }

        [TestMethod]
        public void GetChannelValue_ShouldReturnStoredValues()
        {
            var vertex = new VertexSkinnedPosition
            {
                Position = PositionValue,
                Weight1 = 0.5f,
                Weight2 = 0.3f,
                Weight3 = 0.1f,
                BoneIndex1 = 1,
                BoneIndex2 = 2,
                BoneIndex3 = 3,
                BoneIndex4 = 4,
            };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");

            var weights = vertex.GetChannelValue<float[]>(VertexDataChannels.Weights);
            Assert.HasCount(4, weights, "The weights channel must return four values");
            Assert.AreEqual(0.5f, weights[0], "The first weight must match");
            Assert.AreEqual(0.3f, weights[1], "The second weight must match");
            Assert.AreEqual(0.1f, weights[2], "The third weight must match");
            Assert.AreEqual(0.1f, weights[3], 0.0001f, "The last weight must complement the sum to one");

            var bones = vertex.GetChannelValue<byte[]>(VertexDataChannels.BoneIndices);
            Assert.HasCount(4, bones, "The bone indices channel must return four values");
            Assert.AreEqual(1, bones[0], "The first bone index must match");
            Assert.AreEqual(4, bones[3], "The last bone index must match");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexSkinnedPosition().GetChannelValue<Color4>(VertexDataChannels.Color));
        }

        [TestMethod]
        public void SetChannelValue_ShouldSetFields()
        {
            var vertex = new VertexSkinnedPosition();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);
            vertex.SetChannelValue(VertexDataChannels.Weights, valueFloats);
            vertex.SetChannelValue(VertexDataChannels.BoneIndices, valueBytes);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
            Assert.AreEqual(0.5f, vertex.Weight1, "The first weight must be stored");
            Assert.AreEqual(0.3f, vertex.Weight2, "The second weight must be stored");
            Assert.AreEqual(0.1f, vertex.Weight3, "The third weight must be stored");
            Assert.AreEqual(1, vertex.BoneIndex1, "The first bone index must be stored");
            Assert.AreEqual(4, vertex.BoneIndex4, "The last bone index must be stored");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexSkinnedPosition().SetChannelValue(VertexDataChannels.Texture, new Vector2(0f, 0f)));
        }

        [TestMethod]
        public void GetBoneWeight_ShouldReturnEachSlot()
        {
            var vertex = new VertexSkinnedPosition { Weight1 = 0.5f, Weight2 = 0.3f, Weight3 = 0.1f };

            Assert.AreEqual(0.5f, vertex.GetBoneWeight(0), "The first bone weight must match");
            Assert.AreEqual(0.3f, vertex.GetBoneWeight(1), "The second bone weight must match");
            Assert.AreEqual(0.1f, vertex.GetBoneWeight(2), "The third bone weight must match");
            Assert.AreEqual(0.1f, vertex.GetBoneWeight(3), 0.0001f, "The last bone weight must complement the sum to one");
        }

        [TestMethod]
        public void GetBoneWeight_InvalidIndex_ShouldThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VertexSkinnedPosition().GetBoneWeight(4));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VertexSkinnedPosition().GetBoneWeight(-1));
        }

        [TestMethod]
        public void GetBoneIndex_ShouldReturnEachSlot()
        {
            var vertex = new VertexSkinnedPosition { BoneIndex1 = 1, BoneIndex2 = 2, BoneIndex3 = 3, BoneIndex4 = 4 };

            Assert.AreEqual(1, vertex.GetBoneIndex(0), "The first bone index must match");
            Assert.AreEqual(2, vertex.GetBoneIndex(1), "The second bone index must match");
            Assert.AreEqual(3, vertex.GetBoneIndex(2), "The third bone index must match");
            Assert.AreEqual(4, vertex.GetBoneIndex(3), "The last bone index must match");
        }

        [TestMethod]
        public void GetBoneIndex_InvalidIndex_ShouldThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VertexSkinnedPosition().GetBoneIndex(4));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexSkinnedPosition>(), new VertexSkinnedPosition().GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexSkinnedPosition().GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexSkinnedPosition.Input(0);
            var actual = new VertexSkinnedPosition().GetInput(0);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("WEIGHTS", actual[1].SemanticName, "The second semantic must be WEIGHTS");
            Assert.AreEqual("BONEINDICES", actual[2].SemanticName, "The third semantic must be BONEINDICES");
            Assert.AreEqual(EngineInputClassification.PerVertexData, actual[0].Classification, "The classification must be per vertex data");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_ShouldMatchWeightsByVertexIndex()
        {
            var boneNames = new[] { "boneA", "boneB", "boneC" };
            var data = new[]
            {
                new VertexData { VertexIndex = 0, Position = PositionValue },
                new VertexData { VertexIndex = 1 },
            };
            var weights = new[]
            {
                new Weight { VertexIndex = 0, Joint = "boneA", WeightValue = 0.7f },
                new Weight { VertexIndex = 0, Joint = "boneB", WeightValue = 0.3f },
                new Weight { VertexIndex = 5, Joint = "boneC", WeightValue = 1f },
            };

            var result = await VertexSkinnedPosition.Convert(data, weights, boneNames);

            Assert.HasCount(2, result, "The converted array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The provided position must be used");
            Assert.AreEqual(0.7f, result[0].Weight1, "The first weight must match");
            Assert.AreEqual(0.3f, result[0].Weight2, "The second weight must match");
            Assert.AreEqual(0f, result[0].Weight3, "A missing third weight must default to zero");
            Assert.AreEqual(0, result[0].BoneIndex1, "The first bone index must resolve to boneA");
            Assert.AreEqual(1, result[0].BoneIndex2, "The second bone index must resolve to boneB");

            Assert.AreEqual(Vector3.Zero, result[1].Position, "A missing position must default to zero");
            Assert.AreEqual(0f, result[1].Weight1, "A vertex without weights must default to zero");
            Assert.AreEqual(0, result[1].BoneIndex1, "A vertex without weights must default to bone zero");
        }

        [TestMethod]
        public void ToString_ShouldMentionSkinnedAndPosition()
        {
            var text = new VertexSkinnedPosition { Position = PositionValue }.ToString();

            Assert.Contains("Skinned", text, "The representation must mention the skinned flag");
            Assert.Contains("Position", text, "The representation must mention the position");
        }
    }
}