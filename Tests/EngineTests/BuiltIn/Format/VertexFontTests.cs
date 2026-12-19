using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;
using System.Runtime.InteropServices;

namespace EngineTests.BuiltIn.Format
{
    /// <summary>
    /// Tests for the font vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexFontTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly Vector2 UvValue = new(0.5f, 0.25f);
        static readonly Color4 ColorValue = new(1f, 0.5f, 0.25f, 1f);

        [TestMethod]
        public void HasChannel_DeclaredChannels_ShouldBeTrue()
        {
            var vertex = new VertexFont();

            Assert.IsTrue(vertex.HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
            Assert.IsTrue(vertex.HasChannel(VertexDataChannels.Texture), "The format must expose the texture channel");
            Assert.IsTrue(vertex.HasChannel(VertexDataChannels.Color), "The format must expose the color channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexFont().HasChannel(VertexDataChannels.Normal), "The format must not expose the normal channel");
        }

        [TestMethod]
        public void GetChannelValue_ShouldReturnStoredValues()
        {
            var vertex = new VertexFont { Position = PositionValue, Texture = UvValue, Color = ColorValue };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
            Assert.AreEqual(UvValue, vertex.GetChannelValue<Vector2>(VertexDataChannels.Texture), "The texture channel must return the stored value");
            Assert.AreEqual(ColorValue, vertex.GetChannelValue<Color4>(VertexDataChannels.Color), "The color channel must return the stored value");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexFont().GetChannelValue<Vector3>(VertexDataChannels.Tangent));
        }

        [TestMethod]
        public void SetChannelValue_ShouldSetFields()
        {
            var vertex = new VertexFont();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);
            vertex.SetChannelValue(VertexDataChannels.Texture, UvValue);
            vertex.SetChannelValue(VertexDataChannels.Color, ColorValue);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
            Assert.AreEqual(UvValue, vertex.Texture, "The texture channel must store the value");
            Assert.AreEqual(ColorValue, vertex.Color, "The color channel must store the value");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexFont().SetChannelValue(VertexDataChannels.BoneIndices, new byte[4]));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexFont>(), new VertexFont().GetStride(), "The stride must match the struct size");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexFont.Input(3);
            var actual = new VertexFont().GetInput(3);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("TEXCOORD", actual[1].SemanticName, "The second semantic must be TEXCOORD");
            Assert.AreEqual("COLOR", actual[2].SemanticName, "The third semantic must be COLOR");
            Assert.AreEqual(3u, actual[0].Slot, "The slot must propagate");
        }

        [TestMethod]
        public void Generate_WithSingleColor_ShouldApplyItToAllVertices()
        {
            var vertices = new[] { PositionValue, Vector3.Zero };
            var uvs = new[] { UvValue, Vector2.Zero };

            var result = VertexFont.Generate(vertices, uvs, ColorValue).ToArray();

            Assert.HasCount(2, result, "The generated collection must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The position must match");
            Assert.AreEqual(UvValue, result[0].Texture, "The uv must match");
            Assert.AreEqual(ColorValue, result[0].Color, "The single color must be applied to every vertex");
            Assert.AreEqual(ColorValue, result[1].Color, "The single color must be applied to every vertex");
        }

        [TestMethod]
        public void Generate_WithSingleColor_NullArguments_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => VertexFont.Generate(null, [], ColorValue));
            Assert.Throws<ArgumentNullException>(() => VertexFont.Generate([], null, ColorValue));
        }

        [TestMethod]
        public void Generate_WithSingleColor_LengthMismatch_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => VertexFont.Generate([PositionValue], [UvValue, Vector2.Zero], ColorValue));
        }

        [TestMethod]
        public void Generate_WithSingleColor_EmptyVertices_ShouldReturnEmpty()
        {
            var result = VertexFont.Generate([], [], ColorValue).ToArray();

            Assert.IsEmpty(result, "Empty vertices must produce an empty collection");
        }

        [TestMethod]
        public void Generate_WithColorsPerVertex_ShouldPairValues()
        {
            var vertices = new[] { PositionValue, Vector3.Zero };
            var uvs = new[] { UvValue, Vector2.Zero };
            var colors = new[] { ColorValue, Color4.Transparent };

            var result = VertexFont.Generate(vertices, uvs, colors);

            Assert.HasCount(2, result, "The generated array must keep the input length");
            Assert.AreEqual(ColorValue, result[0].Color, "The first color must match");
            Assert.AreEqual(Color4.Transparent, result[1].Color, "The second color must match");
        }

        [TestMethod]
        public void Generate_WithColorsPerVertex_Mismatches_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => VertexFont.Generate([PositionValue], [UvValue], [ColorValue, Color4.Transparent]));
            Assert.Throws<ArgumentException>(() => VertexFont.Generate([PositionValue], [UvValue, Vector2.Zero], [ColorValue]));
        }

        [TestMethod]
        public void Generate_WithColorsPerVertex_NullArguments_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => VertexFont.Generate(null, [], [ColorValue]));
            Assert.Throws<ArgumentNullException>(() => VertexFont.Generate([], null, [ColorValue]));
        }

        [TestMethod]
        public void ToString_ShouldContainAllChannels()
        {
            var text = new VertexFont { Position = PositionValue, Texture = UvValue, Color = ColorValue }.ToString();

            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains("Texture", text, "The representation must mention the texture");
            Assert.Contains("Color", text, "The representation must mention the color");
        }
    }
}