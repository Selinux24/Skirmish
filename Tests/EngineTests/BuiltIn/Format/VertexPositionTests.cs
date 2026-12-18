using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Runtime.InteropServices;

namespace EngineTests.BuiltIn.Format
{
    /// <summary>
    /// Tests for the position vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexPositionTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);

        [TestMethod]
        public void HasChannel_Position_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexPosition().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexPosition().HasChannel(VertexDataChannels.Normal), "The format must not expose the normal channel");
            Assert.IsFalse(new VertexPosition().HasChannel(VertexDataChannels.Color), "The format must not expose the color channel");
        }

        [TestMethod]
        public void GetChannelValue_Position_ShouldReturnValue()
        {
            var vertex = new VertexPosition { Position = PositionValue };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexPosition().GetChannelValue<Vector3>(VertexDataChannels.Normal));
        }

        [TestMethod]
        public void SetChannelValue_Position_ShouldSetField()
        {
            var vertex = new VertexPosition();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexPosition().SetChannelValue(VertexDataChannels.Texture, new Vector2(0f, 0f)));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexPosition>(), new VertexPosition().GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexPosition().GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexPosition.Input(2);
            var actual = new VertexPosition().GetInput(2);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The semantic must be POSITION");
            Assert.AreEqual(0u, actual[0].AlignedByteOffset, "The offset must be zero");
            Assert.AreEqual(2u, actual[0].Slot, "The slot must propagate");
            Assert.AreEqual(EngineInputClassification.PerVertexData, actual[0].Classification, "The classification must be per vertex data");
        }

        [TestMethod]
        public void Generate_ShouldMapPositions()
        {
            var positions = new[] { PositionValue, Vector3.Zero };

            var result = VertexPosition.Generate(positions);

            Assert.HasCount(2, result, "The generated array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The first position must match");
            Assert.AreEqual(Vector3.Zero, result[1].Position, "The second position must match");
        }

        [TestMethod]
        public void Generate_EmptyInput_ShouldReturnEmptyArray()
        {
            var result = VertexPosition.Generate([]);

            Assert.IsEmpty(result, "An empty input must produce an empty array");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task Convert_ShouldUseDefaultsForMissingData()
        {
            var data = new[]
            {
                new VertexData { Position = PositionValue },
                new VertexData(),
            };

            var result = await VertexPosition.Convert(data);

            Assert.HasCount(2, result, "The converted array must keep the input length");
            Assert.AreEqual(PositionValue, result[0].Position, "The provided position must be used");
            Assert.AreEqual(Vector3.Zero, result[1].Position, "A missing position must default to zero");
        }

        [TestMethod]
        public void ToString_ShouldContainPosition()
        {
            var text = new VertexPosition { Position = PositionValue }.ToString();

            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains(PositionValue.ToString(), text, "The representation must contain the position value");
        }
    }
}