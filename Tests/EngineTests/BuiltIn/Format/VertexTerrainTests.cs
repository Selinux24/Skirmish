using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;
using System.Runtime.InteropServices;

namespace EngineTests.BuiltIn.Format
{
    /// <summary>
    /// Tests for the terrain vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexTerrainTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly Vector3 NormalValue = new(0f, 1f, 0f);
        static readonly Vector3 TangentValue = new(1f, 0f, 0f);
        static readonly Vector2 TextureValue = new(0.4f, 0.5f);
        static readonly Color4 ColorValue = new(0.5f, 0.6f, 0.7f, 0.8f);

        [TestMethod]
        public void HasChannel_SupportedChannels_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexTerrain().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
            Assert.IsTrue(new VertexTerrain().HasChannel(VertexDataChannels.Normal), "The format must expose the normal channel");
            Assert.IsTrue(new VertexTerrain().HasChannel(VertexDataChannels.Texture), "The format must expose the texture channel");
            Assert.IsTrue(new VertexTerrain().HasChannel(VertexDataChannels.Tangent), "The format must expose the tangent channel");
            Assert.IsTrue(new VertexTerrain().HasChannel(VertexDataChannels.Color), "The format must expose the color channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexTerrain().HasChannel(VertexDataChannels.Size), "The format must not expose the size channel");
            Assert.IsFalse(new VertexTerrain().HasChannel(VertexDataChannels.Weights), "The format must not expose the weights channel");
        }

        [TestMethod]
        public void GetChannelValue_ShouldReturnStoredValues()
        {
            var vertex = new VertexTerrain
            {
                Position = PositionValue,
                Normal = NormalValue,
                Texture = TextureValue,
                Tangent = TangentValue,
                Color = ColorValue,
            };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
            Assert.AreEqual(NormalValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Normal), "The normal channel must return the stored value");
            Assert.AreEqual(TextureValue, vertex.GetChannelValue<Vector2>(VertexDataChannels.Texture), "The texture channel must return the stored value");
            Assert.AreEqual(TangentValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Tangent), "The tangent channel must return the stored value");
            Assert.AreEqual(ColorValue, vertex.GetChannelValue<Color4>(VertexDataChannels.Color), "The color channel must return the stored value");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexTerrain().GetChannelValue<float>(VertexDataChannels.Size));
        }

        [TestMethod]
        public void SetChannelValue_ShouldSetFields()
        {
            var vertex = new VertexTerrain();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);
            vertex.SetChannelValue(VertexDataChannels.Normal, NormalValue);
            vertex.SetChannelValue(VertexDataChannels.Texture, TextureValue);
            vertex.SetChannelValue(VertexDataChannels.Tangent, TangentValue);
            vertex.SetChannelValue(VertexDataChannels.Color, ColorValue);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
            Assert.AreEqual(NormalValue, vertex.Normal, "The normal channel must store the value");
            Assert.AreEqual(TextureValue, vertex.Texture, "The texture channel must store the value");
            Assert.AreEqual(TangentValue, vertex.Tangent, "The tangent channel must store the value");
            Assert.AreEqual(ColorValue, vertex.Color, "The color channel must store the value");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexTerrain().SetChannelValue(VertexDataChannels.BoneIndices, (byte)0));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexTerrain>(), new VertexTerrain().GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexTerrain().GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexTerrain.Input(2);
            var actual = new VertexTerrain().GetInput(2);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("NORMAL", actual[1].SemanticName, "The second semantic must be NORMAL");
            Assert.AreEqual("TEXCOORD", actual[2].SemanticName, "The third semantic must be TEXCOORD");
            Assert.AreEqual("TANGENT", actual[3].SemanticName, "The fourth semantic must be TANGENT");
            Assert.AreEqual("COLOR", actual[4].SemanticName, "The fifth semantic must be COLOR");
            Assert.AreEqual(2u, actual[0].Slot, "The slot must propagate");
            Assert.AreEqual(EngineInputClassification.PerVertexData, actual[0].Classification, "The classification must be per vertex data");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_ShouldUseDefaultsForMissingData()
        {
            var data = new[]
            {
                new VertexData { Position = PositionValue, Normal = NormalValue, Texture = TextureValue, Tangent = TangentValue, Color = ColorValue },
                new VertexData(),
            };

            var result = (await VertexTerrain.Convert(data)).ToArray();

            Assert.HasCount(2, result, "The converted array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The provided position must be used");
            Assert.AreEqual(ColorValue, result[0].Color, "The provided color must be used");
            Assert.AreEqual(Vector3.Zero, result[1].Position, "A missing position must default to zero");
            Assert.AreEqual(Vector3.Zero, result[1].Normal, "A missing normal must default to zero");
            Assert.AreEqual(Vector2.Zero, result[1].Texture, "A missing texture must default to zero");
            Assert.AreEqual(Vector3.UnitX, result[1].Tangent, "A missing tangent must default to the X axis");
            Assert.AreEqual(Color4.White, result[1].Color, "A missing color must default to white");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_EmptyInput_ShouldReturnEmpty()
        {
            var result = (await VertexTerrain.Convert([])).ToArray();

            Assert.IsEmpty(result, "An empty input must produce an empty array");
        }

        [TestMethod]
        public void ToString_ShouldContainChannels()
        {
            var text = new VertexTerrain { Position = PositionValue, Normal = NormalValue }.ToString();

            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains("Normal", text, "The representation must mention the normal");
            Assert.Contains("Texture", text, "The representation must mention the texture");
            Assert.Contains("Tangent", text, "The representation must mention the tangent");
        }
    }
}