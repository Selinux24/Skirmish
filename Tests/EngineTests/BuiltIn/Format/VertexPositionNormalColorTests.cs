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
    /// Tests for the position normal color vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexPositionNormalColorTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly Vector3 NormalValue = new(0f, 1f, 0f);
        static readonly Color4 ColorValue = new(0.5f, 0.6f, 0.7f, 0.8f);

        [TestMethod]
        public void HasChannel_PositionNormalColor_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexPositionNormalColor().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
            Assert.IsTrue(new VertexPositionNormalColor().HasChannel(VertexDataChannels.Normal), "The format must expose the normal channel");
            Assert.IsTrue(new VertexPositionNormalColor().HasChannel(VertexDataChannels.Color), "The format must expose the color channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexPositionNormalColor().HasChannel(VertexDataChannels.Texture), "The format must not expose the texture channel");
            Assert.IsFalse(new VertexPositionNormalColor().HasChannel(VertexDataChannels.Tangent), "The format must not expose the tangent channel");
        }

        [TestMethod]
        public void GetChannelValue_ShouldReturnStoredValues()
        {
            var vertex = new VertexPositionNormalColor { Position = PositionValue, Normal = NormalValue, Color = ColorValue };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
            Assert.AreEqual(NormalValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Normal), "The normal channel must return the stored value");
            Assert.AreEqual(ColorValue, vertex.GetChannelValue<Color4>(VertexDataChannels.Color), "The color channel must return the stored value");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexPositionNormalColor().GetChannelValue<Vector2>(VertexDataChannels.Texture));
        }

        [TestMethod]
        public void SetChannelValue_ShouldSetFields()
        {
            var vertex = new VertexPositionNormalColor();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);
            vertex.SetChannelValue(VertexDataChannels.Normal, NormalValue);
            vertex.SetChannelValue(VertexDataChannels.Color, ColorValue);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
            Assert.AreEqual(NormalValue, vertex.Normal, "The normal channel must store the value");
            Assert.AreEqual(ColorValue, vertex.Color, "The color channel must store the value");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexPositionNormalColor().SetChannelValue(VertexDataChannels.Texture, new Vector2(0f, 0f)));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexPositionNormalColor>(), new VertexPositionNormalColor().GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexPositionNormalColor().GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexPositionNormalColor.Input(2);
            var actual = new VertexPositionNormalColor().GetInput(2);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("NORMAL", actual[1].SemanticName, "The second semantic must be NORMAL");
            Assert.AreEqual("COLOR", actual[2].SemanticName, "The third semantic must be COLOR");
            Assert.AreEqual(2u, actual[0].Slot, "The slot must propagate");
            Assert.AreEqual(EngineInputClassification.PerVertexData, actual[0].Classification, "The classification must be per vertex data");
        }

        [TestMethod]
        public void Generate_WithSingleColor_ShouldApplyToAll()
        {
            var positions = new[] { PositionValue, Vector3.Zero };
            var normals = new[] { NormalValue, Vector3.UnitY };

            var result = VertexPositionNormalColor.Generate(positions, normals, ColorValue);

            Assert.HasCount(2, result, "The generated array must keep the input length");
            Assert.AreEqual(NormalValue, result[0].Normal, "The first normal must match");
            Assert.AreEqual(ColorValue, result[0].Color, "The shared color must be applied");
            Assert.AreEqual(ColorValue, result[1].Color, "The shared color must be applied to the last vertex");
        }

        [TestMethod]
        public void Generate_WithColorsPerVertex_ShouldMapValues()
        {
            var positions = new[] { PositionValue };
            var normals = new[] { NormalValue };
            var colors = new[] { ColorValue };

            var result = VertexPositionNormalColor.Generate(positions, normals, colors);

            Assert.HasCount(1, result, "The generated array must keep the input length");
            Assert.AreEqual(ColorValue, result[0].Color, "The color must match");
        }

        [TestMethod]
        public void Generate_WithColorsPerVertex_NullArguments_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => VertexPositionNormalColor.Generate(null, [NormalValue], [ColorValue]));
            Assert.Throws<ArgumentNullException>(() => VertexPositionNormalColor.Generate([PositionValue], null, [ColorValue]));
            Assert.Throws<ArgumentNullException>(() => VertexPositionNormalColor.Generate([PositionValue], [NormalValue], null));
        }

        [TestMethod]
        public void Generate_LengthMismatch_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => VertexPositionNormalColor.Generate([PositionValue], [PositionValue, Vector3.Zero], ColorValue));
            Assert.Throws<ArgumentException>(() => VertexPositionNormalColor.Generate([PositionValue], [NormalValue], [ColorValue, Color4.Transparent]));
            Assert.Throws<ArgumentException>(() => VertexPositionNormalColor.Generate([PositionValue], [NormalValue, NormalValue], [ColorValue]));
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_ShouldUseDefaultsForMissingData()
        {
            var data = new[]
            {
                new VertexData { Position = PositionValue, Normal = NormalValue, Color = ColorValue },
                new VertexData(),
            };

            var result = await VertexPositionNormalColor.Convert(data);

            Assert.HasCount(2, result, "The converted array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The provided position must be used");
            Assert.AreEqual(NormalValue, result[0].Normal, "The provided normal must be used");
            Assert.AreEqual(ColorValue, result[0].Color, "The provided color must be used");
            Assert.AreEqual(Vector3.Zero, result[1].Position, "A missing position must default to zero");
            Assert.AreEqual(Vector3.Zero, result[1].Normal, "A missing normal must default to zero");
            Assert.AreEqual(Color4.White, result[1].Color, "A missing color must default to white");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_NullArguments_ShouldThrow()
        {
            try
            {
                await VertexPositionNormalColor.Convert(null);
                Assert.Fail("A null input must throw");
            }
            catch (ArgumentNullException)
            {
                // Expected
            }
        }

        [TestMethod]
        public void ToString_ShouldContainPositionAndColor()
        {
            var text = new VertexPositionNormalColor { Position = PositionValue, Color = ColorValue }.ToString();

            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains("Color", text, "The representation must mention the color");
        }
    }
}