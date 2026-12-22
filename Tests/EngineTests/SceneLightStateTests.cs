using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class SceneLightStateTests
    {
        sealed class TestLightState : SceneLightState
        {
        }

        [TestMethod]
        public void NewState_HasDefaultValues()
        {
            var state = new TestLightState();

            Assert.IsNull(state.Name);
            Assert.IsFalse(state.Enabled);
            Assert.IsFalse(state.CastShadow);
            Assert.IsFalse(state.CastShadowsMarked);
            Assert.AreEqual(new Color3(), state.DiffuseColor);
            Assert.AreEqual(new Color3(), state.SpecularColor);
            Assert.AreEqual(0, state.ShadowMapIndex);
            Assert.IsNull(state.State);
            Assert.AreEqual(new Matrix4x4(), state.ParentTransform);
        }

        [TestMethod]
        public void Properties_AreReadableAfterAssignment()
        {
            var state = new TestLightState
            {
                Name = "torch",
                Enabled = true,
                CastShadow = true,
                CastShadowsMarked = true,
                DiffuseColor = new Color3(1f, 0f, 0f),
                SpecularColor = new Color3(0f, 1f, 0f),
                ShadowMapIndex = 2,
                State = 42,
                ParentTransform = Matrix4x4.Translation(3f, 4f, 5f),
            };

            Assert.AreEqual("torch", state.Name);
            Assert.IsTrue(state.Enabled);
            Assert.IsTrue(state.CastShadow);
            Assert.IsTrue(state.CastShadowsMarked);
            Assert.AreEqual(new Color3(1f, 0f, 0f), state.DiffuseColor);
            Assert.AreEqual(new Color3(0f, 1f, 0f), state.SpecularColor);
            Assert.AreEqual(2, state.ShadowMapIndex);
            Assert.AreEqual(42, state.State);
            Assert.AreEqual(Matrix4x4.Translation(3f, 4f, 5f), state.ParentTransform);
        }

        [TestMethod]
        public void Properties_AreMutableAfterCreation()
        {
            var state = new TestLightState
            {
                Name = "spot",
                Enabled = true,
                ShadowMapIndex = 7
            };

            Assert.AreEqual("spot", state.Name);
            Assert.IsTrue(state.Enabled);
            Assert.AreEqual(7, state.ShadowMapIndex);
        }

        [TestMethod]
        public void State_ImplementsGameState()
        {
            Assert.IsInstanceOfType<IGameState>(new TestLightState());
        }
    }
}