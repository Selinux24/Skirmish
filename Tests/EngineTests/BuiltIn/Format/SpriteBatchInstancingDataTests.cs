using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;
using System.Runtime.InteropServices;

namespace EngineTests.BuiltIn.Format
{
    /// <summary>
    /// Tests for the sprite batch instancing data format
    /// </summary>
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class SpriteBatchInstancingDataTests
    {
        static readonly Matrix4x4 LocalValue = Matrix4x4.Translation(new Vector3(1f, 2f, 3f));
        static readonly Color4 TintValue = new(0.2f, 0.3f, 0.4f, 1f);

        [TestMethod]
        public void Constructor_ShouldAssignAllFields()
        {
            var data = new SpriteBatchInstancingData(LocalValue, TintValue, 2);

            Assert.AreEqual(LocalValue, data.Local, "The local transform must be stored");
            Assert.AreEqual(TintValue, data.TintColor, "The tint color must be stored");
            Assert.AreEqual(2u, data.TextureIndex, "The texture index must be stored");
        }

        [TestMethod]
        public void Constructor_WithoutTextureIndex_ShouldDefaultToFirstSlice()
        {
            var data = new SpriteBatchInstancingData(LocalValue, TintValue);

            Assert.AreEqual(0u, data.TextureIndex, "The texture index must default to the first slice");
        }

        [TestMethod]
        public void GetStride_ShouldMatchStructSize()
        {
            Assert.AreEqual((uint)Marshal.SizeOf<SpriteBatchInstancingData>(), new SpriteBatchInstancingData(Matrix4x4.Identity, Color4.White).GetStride(), "The stride must match the struct size");
            Assert.AreEqual(84u, new SpriteBatchInstancingData(Matrix4x4.Identity, Color4.White).GetStride(), "The stride must hold the transform, the tint and the texture index");
        }

        [TestMethod]
        public void GetInput_ShouldDeclareInstanceChannels()
        {
            var input = new SpriteBatchInstancingData(LocalValue, TintValue, 1).GetInput(2);

            Assert.HasCount(6, input, "The transform, tint and texture index inputs must be declared");
            Assert.AreEqual("localTransform", input[0].SemanticName, "The transform semantic must be localTransform");
            Assert.AreEqual(3u, input[3].SemanticIndex, "The last transform row must have index three");
            Assert.AreEqual("tintColor", input[4].SemanticName, "The tint semantic must be tintColor");
            Assert.AreEqual("textureIndex", input[5].SemanticName, "The texture index semantic must be textureIndex");
            Assert.AreEqual(48u, input[3].AlignedByteOffset, "The last transform row must start at byte 48");
            Assert.AreEqual(64u, input[4].AlignedByteOffset, "The tint must start after the transform");
            Assert.AreEqual(80u, input[5].AlignedByteOffset, "The texture index must start after the tint");
            Assert.AreEqual(2u, input[0].Slot, "The slot must propagate");
        }

        [TestMethod]
        public void GetInput_ShouldUsePerInstanceClassificationAndStepRate()
        {
            var input = new SpriteBatchInstancingData(Matrix4x4.Identity, Color4.White).GetInput(0);

            Assert.IsTrue(input.All(e => e.Classification == EngineInputClassification.PerInstanceData), "All inputs must be per instance data");
            Assert.IsTrue(input.All(e => e.InstanceDataStepRate == 1), "All inputs must step once per instance");
        }
    }
}