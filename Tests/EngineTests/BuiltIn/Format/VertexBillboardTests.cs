using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Runtime.InteropServices;

namespace EngineTests.BuiltIn.Format
{
    /// <summary>
    /// Tests for the billboard vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexBillboardTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly Vector2 SizeValue = new(4f, 5f);

        [TestMethod]
        public void HasChannel_DeclaredChannels_ShouldBeTrue()
        {
            var vertex = new VertexBillboard();

            Assert.IsTrue(vertex.HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
            Assert.IsTrue(vertex.HasChannel(VertexDataChannels.Size), "The format must expose the size channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexBillboard().HasChannel(VertexDataChannels.Normal), "The format must not expose the normal channel");
        }

        [TestMethod]
        public void GetChannelValue_ShouldReturnStoredValues()
        {
            var vertex = new VertexBillboard { Position = PositionValue, Size = SizeValue };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
            Assert.AreEqual(SizeValue, vertex.GetChannelValue<Vector2>(VertexDataChannels.Size), "The size channel must return the stored value");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexBillboard().GetChannelValue<Vector3>(VertexDataChannels.Color));
        }

        [TestMethod]
        public void SetChannelValue_ShouldSetFields()
        {
            var vertex = new VertexBillboard();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);
            vertex.SetChannelValue(VertexDataChannels.Size, SizeValue);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
            Assert.AreEqual(SizeValue, vertex.Size, "The size channel must store the value");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexBillboard().SetChannelValue(VertexDataChannels.Tangent, Vector3.Zero));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexBillboard>(), new VertexBillboard().GetStride(), "The stride must match the struct size");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexBillboard.Input(1);
            var actual = new VertexBillboard().GetInput(1);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("SIZE", actual[1].SemanticName, "The second semantic must be SIZE");
            Assert.AreEqual(1u, actual[0].Slot, "The slot must propagate");
            Assert.AreEqual(EngineInputClassification.PerVertexData, actual[0].Classification, "The classification must be per vertex data");
        }

        [TestMethod]
        public void ToString_ShouldContainPositionAndSize()
        {
            var text = new VertexBillboard { Position = PositionValue, Size = SizeValue }.ToString();

            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains("Size", text, "The representation must mention the size");
            Assert.Contains(PositionValue.ToString(), text, "The representation must contain the position value");
            Assert.Contains(SizeValue.ToString(), text, "The representation must contain the size value");
        }
    }
}