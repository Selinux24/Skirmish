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

        [TestMethod]
        public void DirectionalState_Properties_AreReadableAfterAssignment()
        {
            var state = new SceneLightDirectionalState
            {
                InitialDirection = new Vector3(0f, 0f, 1f),
                Direction = new Vector3(0f, 0f, -1f),
                BaseBrightness = 0.8f,
                Brightness = 1.2f,
                ShadowMapCount = 2,
                ToShadowSpace = Matrix4x4.Translation(1f, 2f, 3f),
                ToCascadeOffsetX = new Vector4(1f, 2f, 3f, 4f),
                ToCascadeOffsetY = new Vector4(5f, 6f, 7f, 8f),
                ToCascadeScale = new Vector4(9f, 10f, 11f, 12f),
            };

            Assert.AreEqual(new Vector3(0f, 0f, 1f), state.InitialDirection);
            Assert.AreEqual(new Vector3(0f, 0f, -1f), state.Direction);
            Assert.AreEqual(0.8f, state.BaseBrightness);
            Assert.AreEqual(1.2f, state.Brightness);
            Assert.AreEqual(2u, state.ShadowMapCount);
            Assert.AreEqual(Matrix4x4.Translation(1f, 2f, 3f), state.ToShadowSpace);
            Assert.AreEqual(new Vector4(1f, 2f, 3f, 4f), state.ToCascadeOffsetX);
            Assert.AreEqual(new Vector4(5f, 6f, 7f, 8f), state.ToCascadeOffsetY);
            Assert.AreEqual(new Vector4(9f, 10f, 11f, 12f), state.ToCascadeScale);
        }

        [TestMethod]
        public void SpotState_Properties_AreReadableAfterAssignment()
        {
            var state = new SceneLightSpotState
            {
                InitialTransform = Matrix4x4.Translation(1f, 2f, 3f),
                InitialRadius = 4f,
                InitialIntensity = 2f,
                Position = new Vector3(1f, 2f, 3f),
                Direction = new Vector3(0f, 0f, 1f),
                Angle = 45f,
                Radius = 10f,
                Intensity = 3f,
                ShadowMapCount = 1,
                FromLightVP = [Matrix4x4.Identity],
            };

            Assert.AreEqual(Matrix4x4.Translation(1f, 2f, 3f), state.InitialTransform);
            Assert.AreEqual(4f, state.InitialRadius);
            Assert.AreEqual(2f, state.InitialIntensity);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), state.Position);
            Assert.AreEqual(new Vector3(0f, 0f, 1f), state.Direction);
            Assert.AreEqual(45f, state.Angle);
            Assert.AreEqual(10f, state.Radius);
            Assert.AreEqual(3f, state.Intensity);
            Assert.AreEqual(1u, state.ShadowMapCount);
            Assert.HasCount(1, state.FromLightVP);
            Assert.AreEqual(Matrix4x4.Identity, state.FromLightVP[0]);
        }
    }
}