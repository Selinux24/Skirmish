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
    /// Tests for the skinned position color vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexSkinnedPositionColorTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly Color4 ColorValue = new(0.5f, 0.6f, 0.7f, 0.8f);
        static readonly float[] valueFloats = [0.5f, 0.3f, 0.1f, 0.1f];
        static readonly byte[] valueBytes = [1, 2, 3, 4];

        [TestMethod]
        public void HasChannel_PositionColorWeightsBones_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexSkinnedPositionColor().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
            Assert.IsTrue(new VertexSkinnedPositionColor().HasChannel(VertexDataChannels.Color), "The format must expose the color channel");
            Assert.IsTrue(new VertexSkinnedPositionColor().HasChannel(VertexDataChannels.Weights), "The format must expose the weights channel");
            Assert.IsTrue(new VertexSkinnedPositionColor().HasChannel(VertexDataChannels.BoneIndices), "The format must expose the bone indices channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexSkinnedPositionColor().HasChannel(VertexDataChannels.Normal), "The format must not expose the normal channel");
            Assert.IsFalse(new VertexSkinnedPositionColor().HasChannel(VertexDataChannels.Texture), "The format must not expose the texture channel");
        }

        [TestMethod]
        public void GetChannelValue_ShouldReturnStoredValues()
        {
            var vertex = new VertexSkinnedPositionColor
            {
                Position = PositionValue,
                Color = ColorValue,
                Weight1 = 0.5f,
                Weight2 = 0.3f,
                Weight3 = 0.1f,
                BoneIndex1 = 1,
                BoneIndex2 = 2,
                BoneIndex3 = 3,
                BoneIndex4 = 4,
            };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
            Assert.AreEqual(ColorValue, vertex.GetChannelValue<Color4>(VertexDataChannels.Color), "The color channel must return the stored value");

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
            Assert.Throws<EngineException>(() => new VertexSkinnedPositionColor().GetChannelValue<Vector3>(VertexDataChannels.Normal));
        }

        [TestMethod]
        public void SetChannelValue_ShouldSetFields()
        {
            var vertex = new VertexSkinnedPositionColor();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);
            vertex.SetChannelValue(VertexDataChannels.Color, ColorValue);
            vertex.SetChannelValue(VertexDataChannels.Weights, valueFloats);
            vertex.SetChannelValue(VertexDataChannels.BoneIndices, valueBytes);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
            Assert.AreEqual(ColorValue, vertex.Color, "The color channel must store the value");
            Assert.AreEqual(0.5f, vertex.Weight1, "The first weight must be stored");
            Assert.AreEqual(0.1f, vertex.Weight3, "The third weight must be stored");
            Assert.AreEqual(1, vertex.BoneIndex1, "The first bone index must be stored");
            Assert.AreEqual(4, vertex.BoneIndex4, "The last bone index must be stored");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexSkinnedPositionColor().SetChannelValue(VertexDataChannels.Tangent, Vector3.UnitX));
        }

        [TestMethod]
        public void GetBoneWeight_ShouldReturnEachSlot()
        {
            var vertex = new VertexSkinnedPositionColor { Weight1 = 0.5f, Weight2 = 0.3f, Weight3 = 0.1f };

            Assert.AreEqual(0.5f, vertex.GetBoneWeight(0), "The first bone weight must match");
            Assert.AreEqual(0.3f, vertex.GetBoneWeight(1), "The second bone weight must match");
            Assert.AreEqual(0.1f, vertex.GetBoneWeight(2), "The third bone weight must match");
            Assert.AreEqual(0.1f, vertex.GetBoneWeight(3), 0.0001f, "The last bone weight must complement the sum to one");
        }

        [TestMethod]
        public void GetBoneWeight_InvalidIndex_ShouldThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VertexSkinnedPositionColor().GetBoneWeight(4));
        }

        [TestMethod]
        public void GetBoneIndex_ShouldReturnEachSlot()
        {
            var vertex = new VertexSkinnedPositionColor { BoneIndex1 = 1, BoneIndex2 = 2, BoneIndex3 = 3, BoneIndex4 = 4 };

            Assert.AreEqual(1, vertex.GetBoneIndex(0), "The first bone index must match");
            Assert.AreEqual(4, vertex.GetBoneIndex(3), "The last bone index must match");
        }

        [TestMethod]
        public void GetBoneIndex_InvalidIndex_ShouldThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VertexSkinnedPositionColor().GetBoneIndex(-1));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexSkinnedPositionColor>(), new VertexSkinnedPositionColor().GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexSkinnedPositionColor().GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexSkinnedPositionColor.Input(1);
            var actual = new VertexSkinnedPositionColor().GetInput(1);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("COLOR", actual[1].SemanticName, "The second semantic must be COLOR");
            Assert.AreEqual("WEIGHTS", actual[2].SemanticName, "The third semantic must be WEIGHTS");
            Assert.AreEqual("BONEINDICES", actual[3].SemanticName, "The fourth semantic must be BONEINDICES");
            Assert.AreEqual(1u, actual[0].Slot, "The slot must propagate");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_ShouldMatchWeightsAndColors()
        {
            var boneNames = new[] { "boneA", "boneB" };
            var data = new[]
            {
                new VertexData { VertexIndex = 0, Position = PositionValue, Color = ColorValue },
                new VertexData { VertexIndex = 1 },
            };
            var weights = new[]
            {
                new Weight { VertexIndex = 0, Joint = "boneA", WeightValue = 1f },
                new Weight { VertexIndex = 0, Joint = "unknown", WeightValue = 0.5f },
            };

            var result = await VertexSkinnedPositionColor.Convert(data, weights, boneNames);

            Assert.HasCount(2, result, "The converted array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The provided position must be used");
            Assert.AreEqual(ColorValue, result[0].Color, "The provided color must be used");
            Assert.AreEqual(1f, result[0].Weight1, "The first weight must match");
            Assert.AreEqual(0, result[0].BoneIndex1, "A known joint must resolve to its bone index");
            Assert.AreEqual(0, result[0].BoneIndex2, "An unknown joint must resolve to bone zero");

            Assert.AreEqual(Vector3.Zero, result[1].Position, "A missing position must default to zero");
            Assert.AreEqual(Color4.White, result[1].Color, "A missing color must default to white");
        }

        [TestMethod]
        public void ToString_ShouldMentionSkinnedPositionAndColor()
        {
            var text = new VertexSkinnedPositionColor { Position = PositionValue, Color = ColorValue }.ToString();

            Assert.Contains("Skinned", text, "The representation must mention the skinned flag");
            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains("Color", text, "The representation must mention the color");
        }
    }
}