using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Runtime.InteropServices;

namespace EngineTests.BuiltIn.Format
{
    /// <summary>
    /// Tests for the GPU particle vertex format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexGPUParticleTests
    {
        static readonly Vector3 PositionValue = new(1f, 2f, 3f);
        static readonly Vector3 VelocityValue = new(4f, 5f, 6f);

        [TestMethod]
        public void HasChannel_Position_ShouldBeTrue()
        {
            Assert.IsTrue(new VertexGpuParticle().HasChannel(VertexDataChannels.Position), "The format must expose the position channel");
        }

        [TestMethod]
        public void HasChannel_UnsupportedChannel_ShouldBeFalse()
        {
            Assert.IsFalse(new VertexGpuParticle().HasChannel(VertexDataChannels.Normal), "The format must not expose the normal channel");
            Assert.IsFalse(new VertexGpuParticle().HasChannel(VertexDataChannels.Texture), "The format must not expose the texture channel");
        }

        [TestMethod]
        public void GetChannelValue_Position_ShouldReturnValue()
        {
            var vertex = new VertexGpuParticle { Position = PositionValue };

            Assert.AreEqual(PositionValue, vertex.GetChannelValue<Vector3>(VertexDataChannels.Position), "The position channel must return the stored value");
        }

        [TestMethod]
        public void GetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexGpuParticle().GetChannelValue<Vector3>(VertexDataChannels.Color));
        }

        [TestMethod]
        public void SetChannelValue_Position_ShouldSetField()
        {
            var vertex = new VertexGpuParticle();
            vertex.SetChannelValue(VertexDataChannels.Position, PositionValue);

            Assert.AreEqual(PositionValue, vertex.Position, "The position channel must store the value");
        }

        [TestMethod]
        public void SetChannelValue_UnsupportedChannel_ShouldThrow()
        {
            Assert.Throws<EngineException>(() => new VertexGpuParticle().SetChannelValue(VertexDataChannels.Color, Color4.White));
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexGpuParticle>(), new VertexGpuParticle().GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexGpuParticle().GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldMatchStaticInput()
        {
            var expected = VertexGpuParticle.Input(3);
            var actual = new VertexGpuParticle().GetInput(3);

            Assert.HasCount(expected.Length, actual, "The input collection must match");
            Assert.AreEqual("POSITION", actual[0].SemanticName, "The first semantic must be POSITION");
            Assert.AreEqual("VELOCITY", actual[1].SemanticName, "The second semantic must be VELOCITY");
            Assert.AreEqual("RANDOM", actual[2].SemanticName, "The third semantic must be RANDOM");
            Assert.AreEqual("MAX_AGE", actual[3].SemanticName, "The fourth semantic must be MAX_AGE");
            Assert.AreEqual("TYPE", actual[4].SemanticName, "The fifth semantic must be TYPE");
            Assert.AreEqual("EMISSION_TIME", actual[5].SemanticName, "The sixth semantic must be EMISSION_TIME");
            Assert.AreEqual(3u, actual[0].Slot, "The slot must propagate");
            Assert.AreEqual(EngineInputClassification.PerVertexData, actual[0].Classification, "The classification must be per vertex data");
        }

        [TestMethod]
        public void ToString_ShouldContainPosition()
        {
            var text = new VertexGpuParticle { Position = PositionValue }.ToString();

            Assert.Contains("Position", text, "The representation must mention the position");
            Assert.Contains(PositionValue.ToString(), text, "The representation must contain the position value");
        }
    }
}