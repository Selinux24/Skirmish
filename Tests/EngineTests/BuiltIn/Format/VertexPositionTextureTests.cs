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
    /// Tests for the position texture vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexPositionTextureTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly Vector2 TextureValue = new(0.4f, 0.5f);

        [TestMethod]
        public void HasChannel_PositionAndTexture_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexPositionTexture().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
            Assert.IsTrue(new VertexPositionTexture().HasChannel(VertexDataChannels.Texture), "The format must expose the texture channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexPositionTexture().HasChannel(VertexDataChannels.Normal), "The format must not expose the normal channel");
            Assert.IsFalse(new VertexPositionTexture().HasChannel(VertexDataChannels.Color), "The format must not expose the color channel");
        }

        [TestMethod]
        public void GetChannelValue_ShouldReturnStoredValues()
        {
            var vertex = new VertexPositionTexture { Position = PositionValue, Texture = TextureValue };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
            Assert.AreEqual(TextureValue, vertex.GetChannelValue<Vector2>(VertexDataChannels.Texture), "The texture channel must return the stored value");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexPositionTexture().GetChannelValue<Vector3>(VertexDataChannels.Normal));
        }

        [TestMethod]
        public void SetChannelValue_ShouldSetFields()
        {
            var vertex = new VertexPositionTexture();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);
            vertex.SetChannelValue(VertexDataChannels.Texture, TextureValue);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
            Assert.AreEqual(TextureValue, vertex.Texture, "The texture channel must store the value");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexPositionTexture().SetChannelValue(VertexDataChannels.Color, Color4.White));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexPositionTexture>(), new VertexPositionTexture().GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexPositionTexture().GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexPositionTexture.Input(0);
            var actual = new VertexPositionTexture().GetInput(0);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("TEXCOORD", actual[1].SemanticName, "The second semantic must be TEXCOORD");
            Assert.AreEqual(12u, actual[1].AlignedByteOffset, "The texture offset must be after the position");
            Assert.AreEqual(0u, actual[0].Slot, "The slot must propagate");
            Assert.AreEqual(EngineInputClassification.PerVertexData, actual[0].Classification, "The classification must be per vertex data");
        }

        [TestMethod]
        public void Generate_ShouldMapPositionsAndUv()
        {
            var positions = new[] { PositionValue, Vector3.Zero };
            var uvs = new[] { TextureValue, Vector2.Zero };

            var result = VertexPositionTexture.Generate(positions, uvs);

            Assert.HasCount(2, result, "The generated array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The first position must match");
            Assert.AreEqual(TextureValue, result[0].Texture, "The first uv must match");
            Assert.AreEqual(Vector2.Zero, result[1].Texture, "The last uv must match");
        }

        [TestMethod]
        public void Generate_NullArguments_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => VertexPositionTexture.Generate(null, []));
            Assert.Throws<ArgumentNullException>(() => VertexPositionTexture.Generate([], null));
        }

        [TestMethod]
        public void Generate_LengthMismatch_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => VertexPositionTexture.Generate([PositionValue], []));
        }

        [TestMethod]
        public void Generate_EmptyInput_ShouldReturnEmptyArray()
        {
            var result = VertexPositionTexture.Generate([], []);

            Assert.IsEmpty(result, "An empty input must produce an empty array");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_ShouldUseDefaultsForMissingData()
        {
            var data = new[]
            {
                new VertexData { Position = PositionValue, Texture = TextureValue },
                new VertexData(),
            };

            var result = await VertexPositionTexture.Convert(data);

            Assert.HasCount(2, result, "The converted array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The provided position must be used");
            Assert.AreEqual(TextureValue, result[0].Texture, "The provided texture must be used");
            Assert.AreEqual(Vector3.Zero, result[1].Position, "A missing position must default to zero");
            Assert.AreEqual(Vector2.Zero, result[1].Texture, "A missing texture must default to zero");
        }

        [TestMethod]
        public void ToString_ShouldContainPositionAndTexture()
        {
            var text = new VertexPositionTexture { Position = PositionValue, Texture = TextureValue }.ToString();

            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains("Texture", text, "The representation must mention the texture");
        }
    }
}