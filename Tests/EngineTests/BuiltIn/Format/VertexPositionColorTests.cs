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
    /// Tests for the position color vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexPositionColorTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly Color4 ColorValue = new(0.5f, 0.6f, 0.7f, 0.8f);

        [TestMethod]
        public void HasChannel_PositionAndColor_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexPositionColor().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
            Assert.IsTrue(new VertexPositionColor().HasChannel(VertexDataChannels.Color), "The format must expose the color channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexPositionColor().HasChannel(VertexDataChannels.Normal), "The format must not expose the normal channel");
            Assert.IsFalse(new VertexPositionColor().HasChannel(VertexDataChannels.Texture), "The format must not expose the texture channel");
        }

        [TestMethod]
        public void GetChannelValue_ShouldReturnStoredValues()
        {
            var vertex = new VertexPositionColor { Position = PositionValue, Color = ColorValue };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
            Assert.AreEqual(ColorValue, vertex.GetChannelValue<Color4>(VertexDataChannels.Color), "The color channel must return the stored value");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexPositionColor().GetChannelValue<Vector3>(VertexDataChannels.Normal));
        }

        [TestMethod]
        public void SetChannelValue_ShouldSetFields()
        {
            var vertex = new VertexPositionColor();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);
            vertex.SetChannelValue(VertexDataChannels.Color, ColorValue);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
            Assert.AreEqual(ColorValue, vertex.Color, "The color channel must store the value");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexPositionColor().SetChannelValue(VertexDataChannels.Texture, new Vector2(0f, 0f)));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexPositionColor>(), new VertexPositionColor().GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexPositionColor().GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexPositionColor.Input(1);
            var actual = new VertexPositionColor().GetInput(1);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("COLOR", actual[1].SemanticName, "The second semantic must be COLOR");
            Assert.AreEqual(1u, actual[0].Slot, "The slot must propagate");
            Assert.AreEqual(EngineInputClassification.PerVertexData, actual[0].Classification, "The classification must be per vertex data");
        }

        [TestMethod]
        public void Generate_WithSingleColor_ShouldApplyToAll()
        {
            var positions = new[] { PositionValue, Vector3.Zero };

            var result = VertexPositionColor.Generate(positions, ColorValue);

            Assert.HasCount(2, result, "The generated array must keep the input length");
            Assert.AreEqual(PositionValue, result.First().Position, "The first position must match");
            Assert.AreEqual(ColorValue, result.First().Color, "The shared color must be applied");
            Assert.AreEqual(ColorValue, result.Last().Color, "The shared color must be applied to the last vertex");
        }

        [TestMethod]
        public void Generate_WithColorsPerVertex_ShouldMapValues()
        {
            var positions = new[] { PositionValue, Vector3.Zero };
            var colors = new[] { ColorValue, Color4.Transparent };

            var result = VertexPositionColor.Generate(positions, colors);

            Assert.HasCount(2, result, "The generated array must keep the input length");
            Assert.AreEqual(ColorValue, result.First().Color, "The first color must match");
            Assert.AreEqual(Color4.Transparent, result.Last().Color, "The last color must match");
        }

        [TestMethod]
        public void Generate_WithColorsPerVertex_LengthMismatch_ShouldThrow()
        {
            var positions = new[] { PositionValue };
            var colors = new[] { ColorValue, Color4.Transparent };

            Assert.Throws<ArgumentException>(() => VertexPositionColor.Generate(positions, colors));
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_ShouldUseDefaultsForMissingData()
        {
            var data = new[]
            {
                new VertexData { Position = PositionValue, Color = ColorValue },
                new VertexData(),
            };

            var result = await VertexPositionColor.Convert(data);

            Assert.HasCount(2, result, "The converted array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The provided position must be used");
            Assert.AreEqual(ColorValue, result[0].Color, "The provided color must be used");
            Assert.AreEqual(Vector3.Zero, result[1].Position, "A missing position must default to zero");
            Assert.AreEqual(Color4.White, result[1].Color, "A missing color must default to white");
        }

        [TestMethod]
        public void ToString_ShouldContainPositionAndColor()
        {
            var text = new VertexPositionColor { Position = PositionValue, Color = ColorValue }.ToString();

            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains("Color", text, "The representation must mention the color");
        }
    }
}