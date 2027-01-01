using Engine.BuiltIn.Drawers.Foliage;
using Engine.Common;
using Engine.Helpers;
using Engine.Mathematics;
using Engine.Shaders.Properties;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Runtime.InteropServices;
using System.Text;
using Vortice.D3DCompiler;
using Vortice.Direct3D;

namespace EngineTests.BuiltIn.Components.Foliage
{
    /// <summary>
    /// Tests for the foliage wind data path and the foliage shader sources
    /// </summary>
    /// <remarks>
    /// The per patch constant buffer must stay in sync with the HLSL cbPerPatch layout, otherwise the
    /// wind parameters never reach the shader, and the foliage shaders must compile against the library
    /// includes. The compilation is CPU side, so no device is needed
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FoliageWindTests
    {
        /// <summary>
        /// The per patch structure must occupy the 64 bytes the HLSL cbPerPatch declares and keep every
        /// field at the offset the shader reads it from
        /// </summary>
        [TestMethod()]
        public void PerPatch_ShouldMatchTheShaderConstantBufferLayout()
        {
            var state = new BuiltInFoliageState
            {
                PointOfView = new Vector3(1f, 2f, 3f),
                StartRadius = 4f,
                EndRadius = 5f,
                Instances = BuiltInFoliageInstances.Two,
                Delta = new Vector3(6f, 7f, 8f),
                WindEffect = 9f,
                WindStrengthScale = 10f,
            };

            Assert.AreEqual(64, Marshal.SizeOf<PerPatch>());

            var patch = PerPatch.Build(state);
            var bytes = new byte[64];
            MemoryMarshal.Write(bytes, in patch);

            Assert.AreEqual(1f, BitConverter.ToSingle(bytes, 0), "PointOfView");
            Assert.AreEqual(4f, BitConverter.ToSingle(bytes, 16), "StartRadius");
            Assert.AreEqual(5f, BitConverter.ToSingle(bytes, 20), "EndRadius");
            Assert.AreEqual(2u, BitConverter.ToUInt32(bytes, 24), "Instances");
            Assert.AreEqual(6f, BitConverter.ToSingle(bytes, 32), "Delta");
            Assert.AreEqual(9f, BitConverter.ToSingle(bytes, 48), "WindEffect");
            Assert.AreEqual(10f, BitConverter.ToSingle(bytes, 52), "WindStrengthScale");
        }
        /// <summary>
        /// The three foliage shaders must compile against the library includes
        /// </summary>
        [TestMethod()]
        public void FoliageShaders_ShouldCompile()
        {
            AssertCompiles(HelperShaders.VSProfile, ForwardRenderingResources.Foliage_vs);
            AssertCompiles(HelperShaders.GSProfile, ForwardRenderingResources.Foliage_gs);
            AssertCompiles(HelperShaders.PSProfile, ForwardRenderingResources.Foliage_ps);
        }

        private static void AssertCompiles(string profile, byte[] byteCode)
        {
            using var includeManager = new ShaderIncludeManager();
            var result = Compiler.Compile(
                byteCode,
                [],
                includeManager,
                "main",
                null,
                profile,
                ShaderFlags.Debug | ShaderFlags.SkipOptimization | ShaderFlags.DebugNameForSource,
                EffectFlags.None,
                out Blob blob,
                out Blob errorBlob);

            using (blob)
            using (errorBlob)
            {
                if (result.Failure)
                {
                    Assert.Fail(Encoding.UTF8.GetString(errorBlob.AsBytes()));
                }
            }
        }
    }
}