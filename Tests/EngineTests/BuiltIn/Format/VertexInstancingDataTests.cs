using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;
using System.Runtime.InteropServices;

namespace EngineTests.BuiltIn.Format
{
    /// <summary>
    /// Tests for the instancing vertex data format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class VertexInstancingDataTests
    {
        static readonly Matrix4x4 LocalValue = Matrix4x4.Translation(new Vector3(1f, 2f, 3f));
        static readonly Color4 TintValue = new(0.2f, 0.3f, 0.4f, 1f);

        [TestMethod]
        public void Constructor_WithTintColor_ShouldAssignAllFields()
        {
            var data = new VertexInstancingData(LocalValue, TintValue, 1, 2, 3, 4, 0.5f);

            Assert.AreEqual(LocalValue, data.Local, "The local transform must be stored");
            Assert.AreEqual(TintValue, data.TintColor, "The tint color must be stored");
            Assert.AreEqual(1u, data.TextureIndex, "The texture index must be stored");
            Assert.AreEqual(2u, data.MaterialIndex, "The material index must be stored");
            Assert.AreEqual(3u, data.AnimationOffset, "The first animation offset must be stored");
            Assert.AreEqual(4u, data.AnimationOffsetB, "The second animation offset must be stored");
            Assert.AreEqual(0.5f, data.AnimationInterpolation, "The animation interpolation must be stored");
        }

        [TestMethod]
        public void Constructor_WithoutTintColor_ShouldDefaultToWhite()
        {
            var data = new VertexInstancingData(LocalValue);

            Assert.AreEqual(LocalValue, data.Local, "The local transform must be stored");
            Assert.AreEqual(Color4.White, data.TintColor, "The tint color must default to white");
            Assert.AreEqual(0u, data.TextureIndex, "The texture index must default to zero");
            Assert.AreEqual(0u, data.MaterialIndex, "The material index must default to zero");
            Assert.AreEqual(0u, data.AnimationOffset, "The first animation offset must default to zero");
            Assert.AreEqual(0u, data.AnimationOffsetB, "The second animation offset must default to zero");
            Assert.AreEqual(0f, data.AnimationInterpolation, "The animation interpolation must default to zero");
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<VertexInstancingData>(), new VertexInstancingData(Matrix4x4.Identity).GetStride(), "The stride must match the struct size");
            Assert.IsGreaterThan(0u, new VertexInstancingData(Matrix4x4.Identity).GetStride(), "The stride must be positive");
        }

        [TestMethod]
        public void GetInput_ShouldDeclareInstanceChannels()
        {
            var data = new VertexInstancingData(LocalValue, TintValue);
            var input = data.GetInput(1);

            Assert.HasCount(10, input, "The transform, tint and animation inputs must be declared");
            Assert.AreEqual("localTransform", input[0].SemanticName, "The transform semantic must be localTransform");
            Assert.AreEqual(0u, input[0].SemanticIndex, "The first transform row must have index zero");
            Assert.AreEqual(3u, input[3].SemanticIndex, "The last transform row must have index three");
            Assert.AreEqual("tintColor", input[4].SemanticName, "The tint semantic must be tintColor");
            Assert.AreEqual("textureIndex", input[5].SemanticName, "The texture index semantic must be textureIndex");
            Assert.AreEqual("materialIndex", input[6].SemanticName, "The material index semantic must be materialIndex");
            Assert.AreEqual("animationOffset", input[7].SemanticName, "The animation offset semantic must be animationOffset");
            Assert.AreEqual("animationOffsetB", input[8].SemanticName, "The second animation offset semantic must be animationOffsetB");
            Assert.AreEqual("animationInterpolation", input[9].SemanticName, "The animation interpolation semantic must be animationInterpolation");
            Assert.AreEqual(64u, input[4].AlignedByteOffset);
            Assert.AreEqual(1u, input[0].Slot, "The slot must propagate");
        }

        [TestMethod]
        public void GetInput_ShouldUsePerInstanceClassificationAndStepRate()
        {
            var input = new VertexInstancingData(Matrix4x4.Identity).GetInput(0);

            Assert.IsTrue(input.All(e => e.Classification == EngineInputClassification.PerInstanceData), "All inputs must be per instance data");
            Assert.IsTrue(input.All(e => e.InstanceDataStepRate == 1), "All inputs must step once per instance");
        }
    }
}