using Engine.BuiltIn.Drawers.PostProcess;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Runtime.InteropServices;

namespace EngineTests.BuiltIn.PostProcess
{
    /// <summary>
    /// Tests for the ambient occlusion per-pass data structures
    /// </summary>
    /// <remarks>
    /// The structures feed the HLSL constant buffers, so the layout (size, field offsets and stride)
    /// must match the shader declarations exactly.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class AmbientOcclusionBuffersTests
    {
        /// <summary>
        /// The per-pass buffer must map the state parameters into the shader fields
        /// </summary>
        [TestMethod()]
        public void PerPassAO_Build_ShouldMapTheStateParameters()
        {
            // Arrange
            var state = new BuiltInPostProcessState();
            state.AddAmbientOcclusion(intensity: 0.7f, radius: 2.5f, bias: 0.1f, power: 1.8f);

            // Act
            var buffer = PerPassAO.Build(state);

            // Assert
            Assert.AreEqual(0.7f, buffer.Intensity);
            Assert.AreEqual(2.5f, buffer.Radius);
            Assert.AreEqual(0.1f, buffer.Bias);
            Assert.AreEqual(1.8f, buffer.Power);
        }
        /// <summary>
        /// The per-pass buffer must carry the default parameters when nothing is tuned
        /// </summary>
        [TestMethod()]
        public void PerPassAO_Build_ShouldCarryTheDefaultParameters()
        {
            // Arrange
            var state = new BuiltInPostProcessState();
            state.AddAmbientOcclusion();

            // Act
            var buffer = PerPassAO.Build(state);

            // Assert
            Assert.AreEqual(0.75f, buffer.Intensity);
            Assert.AreEqual(1.4f, buffer.Radius);
            Assert.AreEqual(0.05f, buffer.Bias);
            Assert.AreEqual(1f, buffer.Power);
        }
        /// <summary>
        /// The per-pass buffer layout must match the HLSL cbuffer declaration
        /// </summary>
        [TestMethod()]
        public void PerPassAO_ShouldMatchTheShaderLayout()
        {
            Assert.AreEqual(0, Marshal.OffsetOf<PerPassAO>(nameof(PerPassAO.Radius)).ToInt32());
            Assert.AreEqual(4, Marshal.OffsetOf<PerPassAO>(nameof(PerPassAO.Bias)).ToInt32());
            Assert.AreEqual(8, Marshal.OffsetOf<PerPassAO>(nameof(PerPassAO.Power)).ToInt32());
            Assert.AreEqual(12, Marshal.OffsetOf<PerPassAO>(nameof(PerPassAO.Intensity)).ToInt32());
            Assert.AreEqual(16, Marshal.SizeOf<PerPassAO>());
            Assert.AreEqual(16u, new PerPassAO().GetStride());
        }
        /// <summary>
        /// The temporal buffer must carry the previous view projection and the history validity flag
        /// </summary>
        [TestMethod()]
        public void PerPassAOTemporal_Build_ShouldCarryTheReprojectionData()
        {
            // Arrange
            var viewProjection = Matrix4x4.Identity;

            // Act
            var valid = PerPassAOTemporal.Build(viewProjection, true);
            var invalid = PerPassAOTemporal.Build(viewProjection, false);

            // Assert
            Assert.AreEqual(viewProjection, valid.PreviousViewProjection);
            Assert.AreEqual(1f, valid.HistoryValid, "A valid history must set the flag to 1");
            Assert.AreEqual(0f, invalid.HistoryValid, "An invalid history must set the flag to 0");
        }
        /// <summary>
        /// The temporal buffer layout must match the HLSL cbuffer declaration
        /// </summary>
        [TestMethod()]
        public void PerPassAOTemporal_ShouldMatchTheShaderLayout()
        {
            Assert.AreEqual(64, Marshal.SizeOf<Matrix4x4>());
            Assert.AreEqual(0, Marshal.OffsetOf<PerPassAOTemporal>(nameof(PerPassAOTemporal.PreviousViewProjection)).ToInt32());
            Assert.AreEqual(64, Marshal.OffsetOf<PerPassAOTemporal>(nameof(PerPassAOTemporal.HistoryValid)).ToInt32());
            Assert.AreEqual(80, Marshal.SizeOf<PerPassAOTemporal>());
            Assert.AreEqual(80u, new PerPassAOTemporal().GetStride());
        }
    }
}