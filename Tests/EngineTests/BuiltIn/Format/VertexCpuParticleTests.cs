using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Runtime.InteropServices;

namespace EngineTests.BuiltIn.Format
{
    /// <summary>
    /// Tests for the CPU particle vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexCpuParticleTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);

        [TestMethod]
        public void HasChannel_Position_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexCpuParticle().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexCpuParticle().HasChannel(VertexDataChannels.Normal), "The format must not expose the normal channel");
        }

        [TestMethod]
        public void GetChannelValue_Position_ShouldReturnValue()
        {
            var vertex = new VertexCpuParticle { Position = PositionValue };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexCpuParticle().GetChannelValue<Vector3>(VertexDataChannels.Color));
        }

        [TestMethod]
        public void SetChannelValue_Position_ShouldSetField()
        {
            var vertex = new VertexCpuParticle();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexCpuParticle().SetChannelValue(VertexDataChannels.Size, Vector2.Zero));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexCpuParticle>(), new VertexCpuParticle().GetStride(), "The stride must match the struct size");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexCpuParticle.Input(0);
            var actual = new VertexCpuParticle().GetInput(0);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("VELOCITY", actual[1].SemanticName, "The second semantic must be VELOCITY");
            Assert.AreEqual("RANDOM", actual[2].SemanticName, "The third semantic must be RANDOM");
            Assert.AreEqual("MAX_AGE", actual[3].SemanticName, "The fourth semantic must be MAX_AGE");
            Assert.AreEqual(EngineInputClassification.PerVertexData, actual[0].Classification, "The classification must be per vertex data");
        }

        [TestMethod]
        public void ToString_ShouldContainPosition()
        {
            var text = new VertexCpuParticle { Position = PositionValue }.ToString();

            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains(PositionValue.ToString(), text, "The representation must contain the position value");
        }
    }
}