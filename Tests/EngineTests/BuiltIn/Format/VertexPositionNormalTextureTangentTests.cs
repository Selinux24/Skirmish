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
    /// Tests for the position normal texture tangent vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexPositionNormalTextureTangentTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly Vector3 NormalValue = new(0f, 1f, 0f);
        static readonly Vector3 TangentValue = new(1f, 0f, 0f);
        static readonly Vector2 TextureValue = new(0.4f, 0.5f);

        [TestMethod]
        public void HasChannel_PositionNormalTextureTangent_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexPositionNormalTextureTangent().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
            Assert.IsTrue(new VertexPositionNormalTextureTangent().HasChannel(VertexDataChannels.Normal), "The format must expose the normal channel");
            Assert.IsTrue(new VertexPositionNormalTextureTangent().HasChannel(VertexDataChannels.Texture), "The format must expose the texture channel");
            Assert.IsTrue(new VertexPositionNormalTextureTangent().HasChannel(VertexDataChannels.Tangent), "The format must expose the tangent channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexPositionNormalTextureTangent().HasChannel(VertexDataChannels.Color), "The format must not expose the color channel");
            Assert.IsFalse(new VertexPositionNormalTextureTangent().HasChannel(VertexDataChannels.BiNormal), "The format must not expose the binormal channel");
        }

        [TestMethod]
        public void GetChannelValue_ShouldReturnStoredValues()
        {
            var vertex = new VertexPositionNormalTextureTangent
            {
                Position = PositionValue,
                Normal = NormalValue,
                Texture = TextureValue,
                Tangent = TangentValue,
            };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
            Assert.AreEqual(NormalValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Normal), "The normal channel must return the stored value");
            Assert.AreEqual(TextureValue, vertex.GetChannelValue<Vector2>(VertexDataChannels.Texture), "The texture channel must return the stored value");
            Assert.AreEqual(TangentValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Tangent), "The tangent channel must return the stored value");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexPositionNormalTextureTangent().GetChannelValue<Color4>(VertexDataChannels.Color));
        }

        [TestMethod]
        public void SetChannelValue_ShouldSetFields()
        {
            var vertex = new VertexPositionNormalTextureTangent();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);
            vertex.SetChannelValue(VertexDataChannels.Normal, NormalValue);
            vertex.SetChannelValue(VertexDataChannels.Texture, TextureValue);
            vertex.SetChannelValue(VertexDataChannels.Tangent, TangentValue);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
            Assert.AreEqual(NormalValue, vertex.Normal, "The normal channel must store the value");
            Assert.AreEqual(TextureValue, vertex.Texture, "The texture channel must store the value");
            Assert.AreEqual(TangentValue, vertex.Tangent, "The tangent channel must store the value");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexPositionNormalTextureTangent().SetChannelValue(VertexDataChannels.Color, Color4.White));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexPositionNormalTextureTangent>(), new VertexPositionNormalTextureTangent().GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexPositionNormalTextureTangent().GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexPositionNormalTextureTangent.Input(0);
            var actual = new VertexPositionNormalTextureTangent().GetInput(0);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("NORMAL", actual[1].SemanticName, "The second semantic must be NORMAL");
            Assert.AreEqual("TEXCOORD", actual[2].SemanticName, "The third semantic must be TEXCOORD");
            Assert.AreEqual("TANGENT", actual[3].SemanticName, "The fourth semantic must be TANGENT");
            Assert.AreEqual(32u, actual[3].AlignedByteOffset, "The tangent offset must follow the texture");
            Assert.AreEqual(EngineInputClassification.PerVertexData, actual[0].Classification, "The classification must be per vertex data");
        }

        [TestMethod]
        public void Generate_ShouldMapAllComponents()
        {
            var positions = new[] { PositionValue };
            var normals = new[] { NormalValue };
            var uvs = new[] { TextureValue };
            var tangents = new[] { TangentValue };

            var result = VertexPositionNormalTextureTangent.Generate(positions, normals, uvs, tangents);

            Assert.HasCount(1, result, "The generated array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The position must match");
            Assert.AreEqual(NormalValue, result[0].Normal, "The normal must match");
            Assert.AreEqual(TextureValue, result[0].Texture, "The uv must match");
            Assert.AreEqual(TangentValue, result[0].Tangent, "The tangent must match");
        }

        [TestMethod]
        public void Generate_NullArguments_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => VertexPositionNormalTextureTangent.Generate(null, [NormalValue], [TextureValue], [TangentValue]));
            Assert.Throws<ArgumentNullException>(() => VertexPositionNormalTextureTangent.Generate([PositionValue], null, [TextureValue], [TangentValue]));
            Assert.Throws<ArgumentNullException>(() => VertexPositionNormalTextureTangent.Generate([PositionValue], [NormalValue], null, [TangentValue]));
            Assert.Throws<ArgumentNullException>(() => VertexPositionNormalTextureTangent.Generate([PositionValue], [NormalValue], [TextureValue], null));
        }

        [TestMethod]
        public void Generate_LengthMismatch_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => VertexPositionNormalTextureTangent.Generate([PositionValue], [NormalValue], [], [TangentValue]));
            Assert.Throws<ArgumentException>(() => VertexPositionNormalTextureTangent.Generate([PositionValue], [], [TextureValue], [TangentValue]));
            Assert.Throws<ArgumentException>(() => VertexPositionNormalTextureTangent.Generate([PositionValue], [NormalValue], [TextureValue], []));
        }

        [TestMethod]
        public void Generate_EmptyInput_ShouldReturnEmptyArray()
        {
            var result = VertexPositionNormalTextureTangent.Generate([], [], [], []);

            Assert.IsEmpty(result, "An empty input must produce an empty array");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_ShouldUseDefaultsForMissingData()
        {
            var data = new[]
            {
                new VertexData { Position = PositionValue, Normal = NormalValue, Texture = TextureValue, Tangent = TangentValue },
                new VertexData(),
            };

            var result = await VertexPositionNormalTextureTangent.Convert(data);

            Assert.HasCount(2, result, "The converted array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The provided position must be used");
            Assert.AreEqual(TangentValue, result[0].Tangent, "The provided tangent must be used");
            Assert.AreEqual(Vector3.Zero, result[1].Position, "A missing position must default to zero");
            Assert.AreEqual(Vector3.Zero, result[1].Normal, "A missing normal must default to zero");
            Assert.AreEqual(Vector2.Zero, result[1].Texture, "A missing texture must default to zero");
            Assert.AreEqual(Vector3.UnitX, result[1].Tangent, "A missing tangent must default to the X axis");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_NullArguments_ShouldThrow()
        {
            try
            {
                await VertexPositionNormalTextureTangent.Convert(null);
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
            var text = new VertexPositionNormalTextureTangent
            {
                Position = PositionValue,
                Normal = NormalValue,
                Texture = TextureValue,
                Tangent = TangentValue,
            }.ToString();

            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains("Normal", text, "The representation must mention the normal");
            Assert.Contains("Texture", text, "The representation must mention the texture");
            Assert.Contains("Tangent", text, "The representation must mention the tangent");
        }
    }
}