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
    /// Tests for the position normal texture vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexPositionNormalTextureTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly Vector3 NormalValue = new(0f, 1f, 0f);
        static readonly Vector2 TextureValue = new(0.4f, 0.5f);

        [TestMethod]
        public void HasChannel_PositionNormalTexture_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexPositionNormalTexture().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
            Assert.IsTrue(new VertexPositionNormalTexture().HasChannel(VertexDataChannels.Normal), "The format must expose the normal channel");
            Assert.IsTrue(new VertexPositionNormalTexture().HasChannel(VertexDataChannels.Texture), "The format must expose the texture channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexPositionNormalTexture().HasChannel(VertexDataChannels.Color), "The format must not expose the color channel");
            Assert.IsFalse(new VertexPositionNormalTexture().HasChannel(VertexDataChannels.Tangent), "The format must not expose the tangent channel");
        }

        [TestMethod]
        public void GetChannelValue_ShouldReturnStoredValues()
        {
            var vertex = new VertexPositionNormalTexture { Position = PositionValue, Normal = NormalValue, Texture = TextureValue };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
            Assert.AreEqual(NormalValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Normal), "The normal channel must return the stored value");
            Assert.AreEqual(TextureValue, vertex.GetChannelValue<Vector2>(VertexDataChannels.Texture), "The texture channel must return the stored value");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexPositionNormalTexture().GetChannelValue<Color4>(VertexDataChannels.Color));
        }

        [TestMethod]
        public void SetChannelValue_ShouldSetFields()
        {
            var vertex = new VertexPositionNormalTexture();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);
            vertex.SetChannelValue(VertexDataChannels.Normal, NormalValue);
            vertex.SetChannelValue(VertexDataChannels.Texture, TextureValue);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
            Assert.AreEqual(NormalValue, vertex.Normal, "The normal channel must store the value");
            Assert.AreEqual(TextureValue, vertex.Texture, "The texture channel must store the value");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexPositionNormalTexture().SetChannelValue(VertexDataChannels.Color, Color4.White));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexPositionNormalTexture>(), new VertexPositionNormalTexture().GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexPositionNormalTexture().GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexPositionNormalTexture.Input(1);
            var actual = new VertexPositionNormalTexture().GetInput(1);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("NORMAL", actual[1].SemanticName, "The second semantic must be NORMAL");
            Assert.AreEqual("TEXCOORD", actual[2].SemanticName, "The third semantic must be TEXCOORD");
            Assert.AreEqual(1u, actual[0].Slot, "The slot must propagate");
            Assert.AreEqual(EngineInputClassification.PerVertexData, actual[0].Classification, "The classification must be per vertex data");
        }

        [TestMethod]
        public void Generate_ShouldMapAllComponents()
        {
            var positions = new[] { PositionValue, Vector3.Zero };
            var normals = new[] { NormalValue, Vector3.UnitY };
            var uvs = new[] { TextureValue, Vector2.Zero };

            var result = VertexPositionNormalTexture.Generate(positions, normals, uvs);

            Assert.HasCount(2, result, "The generated array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The first position must match");
            Assert.AreEqual(NormalValue, result[0].Normal, "The first normal must match");
            Assert.AreEqual(TextureValue, result[0].Texture, "The first uv must match");
            Assert.AreEqual(Vector3.Zero, result[1].Position, "The last position must match");
        }

        [TestMethod]
        public void Generate_NullArguments_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => VertexPositionNormalTexture.Generate(null, [NormalValue], [TextureValue]));
            Assert.Throws<ArgumentNullException>(() => VertexPositionNormalTexture.Generate([PositionValue], null, [TextureValue]));
            Assert.Throws<ArgumentNullException>(() => VertexPositionNormalTexture.Generate([PositionValue], [NormalValue], null));
        }

        [TestMethod]
        public void Generate_LengthMismatch_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => VertexPositionNormalTexture.Generate([PositionValue], [NormalValue], []));
            Assert.Throws<ArgumentException>(() => VertexPositionNormalTexture.Generate([PositionValue], [], [TextureValue]));
        }

        [TestMethod]
        public void Generate_EmptyInput_ShouldReturnEmptyArray()
        {
            var result = VertexPositionNormalTexture.Generate([], [], []);

            Assert.IsEmpty(result, "An empty input must produce an empty array");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_ShouldUseDefaultsForMissingData()
        {
            var data = new[]
            {
                new VertexData { Position = PositionValue, Normal = NormalValue, Texture = TextureValue },
                new VertexData(),
            };

            var result = await VertexPositionNormalTexture.Convert(data);

            Assert.HasCount(2, result, "The converted array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The provided position must be used");
            Assert.AreEqual(NormalValue, result[0].Normal, "The provided normal must be used");
            Assert.AreEqual(TextureValue, result[0].Texture, "The provided texture must be used");
            Assert.AreEqual(Vector3.Zero, result[1].Position, "A missing position must default to zero");
            Assert.AreEqual(Vector3.Zero, result[1].Normal, "A missing normal must default to zero");
            Assert.AreEqual(Vector2.Zero, result[1].Texture, "A missing texture must default to zero");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_NullArguments_ShouldThrow()
        {
            try
            {
                await VertexPositionNormalTexture.Convert(null);
                Assert.Fail("A null input must throw");
            }
            catch (ArgumentNullException)
            {
                // Expected
            }
        }

        [TestMethod]
        public void ToString_ShouldContainAllChannels()
        {
            var text = new VertexPositionNormalTexture { Position = PositionValue, Normal = NormalValue, Texture = TextureValue }.ToString();

            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains("Normal", text, "The representation must mention the normal");
            Assert.Contains("Texture", text, "The representation must mention the texture");
        }
    }
}