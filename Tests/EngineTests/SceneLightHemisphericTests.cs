using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class SceneLightHemisphericTests
    {
        const float Tolerance = 1e-3f;

        static void AssertVec(Vector3 expected, Vector3 actual, string message)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, message);
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, message);
            Assert.AreEqual(expected.Z, actual.Z, Tolerance, message);
        }

        [TestMethod]
        public void Ctor_WithName_UsesDefaultAmbientColors()
        {
            var light = new SceneLightHemispheric("Hemispheric light");

            Assert.AreEqual("Hemispheric light", light.Name);
            Assert.IsTrue(light.Enabled);
            Assert.IsFalse(light.CastShadow);
            Assert.AreEqual(Color3.Black, light.DiffuseColor);
            Assert.AreEqual(Color3.Black, light.SpecularColor);
            Assert.AreEqual(new Color3(0f, 0f, 0f), light.AmbientDown);
            Assert.AreEqual(new Color3(0.1f, 0.1f, 0.1f), light.AmbientUp);
        }

        [TestMethod]
        public void Ctor_WithAmbientColors_UsesUnitBrightness()
        {
            var light = new SceneLightHemispheric("Hemispheric light", new Color3(0.2f, 0.4f, 0.6f), new Color3(0.8f, 0.6f, 0.4f), true);

            Assert.AreEqual(new Color3(0.2f, 0.4f, 0.6f), light.AmbientDown, "Unit brightness down must keep the ambient color");
            Assert.AreEqual(new Color3(0.8f, 0.6f, 0.4f), light.AmbientUp, "Unit brightness up must keep the ambient color");
            Assert.IsTrue(light.Enabled);
        }

        [TestMethod]
        public void Ctor_WithBrightness_ScalesAmbientColors()
        {
            var light = new SceneLightHemispheric("Hemispheric light", new Color3(0.2f, 0.4f, 0.6f), 2f, new Color3(0.8f, 0.6f, 0.4f), 0.5f, false);

            Assert.AreEqual(new Color3(0.4f, 0.8f, 1.2f), light.AmbientDown, "The down ambient must be scaled by its brightness");
            Assert.AreEqual(new Color3(0.4f, 0.3f, 0.2f), light.AmbientUp, "The up ambient must be scaled by its brightness");
            Assert.IsFalse(light.Enabled);
            Assert.IsFalse(light.CastShadow);
        }

        [TestMethod]
        public void SetShadowParameters_WithIndex_SetsIdentityMatrix()
        {
            var light = new SceneLightHemispheric("Hemispheric light");

            light.SetShadowParameters(null!, 3);

            Assert.AreEqual(3, light.ShadowMapIndex);
            Assert.AreEqual(1u, light.ShadowMapCount);
            Assert.HasCount(1, light.FromLightVP);
            Assert.AreEqual(Matrix4x4.Identity, light.FromLightVP[0]);
        }

        [TestMethod]
        public void ClearShadowParameters_ResetsIndexCountAndMatrices()
        {
            var light = new SceneLightHemispheric("Hemispheric light");
            light.SetShadowParameters(null!, 3);

            light.ClearShadowParameters();

            Assert.AreEqual(-1, light.ShadowMapIndex);
            Assert.AreEqual(0u, light.ShadowMapCount);
            Assert.IsEmpty(light.FromLightVP);
        }

        [TestMethod]
        public void GetLightVolume_ReturnsNull()
        {
            var light = new SceneLightHemispheric("Hemispheric light");

            Assert.IsNull(light.GetLightVolume());
        }

        [TestMethod]
        public void Clone_CopiesValues()
        {
            var light = new SceneLightHemispheric("Hemispheric light", new Color3(0.2f, 0.4f, 0.6f), 2f, new Color3(0.8f, 0.6f, 0.4f), 0.5f, true);

            SceneLightHemispheric clone = (SceneLightHemispheric)light.Clone();

            Assert.AreNotSame(light, clone);
            Assert.AreEqual(light.Name, clone.Name);
            Assert.AreEqual(light.Enabled, clone.Enabled);
            Assert.AreEqual(light.CastShadow, clone.CastShadow);
            Assert.AreEqual(light.DiffuseColor, clone.DiffuseColor);
            Assert.AreEqual(light.SpecularColor, clone.SpecularColor);
            Assert.AreEqual(light.AmbientDown, clone.AmbientDown);
            Assert.AreEqual(light.AmbientUp, clone.AmbientUp);
        }

        [TestMethod]
        public void GetStateAndSetState_RoundTripsValues()
        {
            var light = new SceneLightHemispheric("Hemispheric light", new Color3(0.2f, 0.4f, 0.6f), 2f, new Color3(0.8f, 0.6f, 0.4f), 0.5f, true);
            light.SetShadowParameters(null!, 3);

            SceneLightHemisphericState state = (SceneLightHemisphericState)light.GetState();

            Assert.AreEqual(light.Name, state.Name);
            Assert.AreEqual(light.Enabled, state.Enabled);
            Assert.AreEqual(light.CastShadow, state.CastShadow);
            Assert.AreEqual(light.AmbientDown, state.AmbientDown);
            Assert.AreEqual(light.AmbientUp, state.AmbientUp);
            Assert.AreEqual(3, state.ShadowMapIndex);

            var target = new SceneLightHemispheric("Other");
            target.SetState(state);

            Assert.AreEqual(state.Name, target.Name);
            Assert.AreEqual(state.Enabled, target.Enabled);
            Assert.AreEqual(state.AmbientDown, target.AmbientDown);
            Assert.AreEqual(state.AmbientUp, target.AmbientUp);
            Assert.AreEqual(state.ShadowMapIndex, target.ShadowMapIndex);
        }

        [TestMethod]
        public void SetState_WithOtherState_DoesNothing()
        {
            var light = new SceneLightHemispheric("Hemispheric light", new Color3(0.2f, 0.4f, 0.6f), 2f, new Color3(0.8f, 0.6f, 0.4f), 0.5f, true);

            light.SetState(new DummyState());

            Assert.AreEqual("Hemispheric light", light.Name);
            Assert.AreEqual(new Color3(0.4f, 0.8f, 1.2f), light.AmbientDown);
            Assert.AreEqual(new Color3(0.4f, 0.3f, 0.2f), light.AmbientUp);
            Assert.AreEqual(0, light.ShadowMapIndex);
        }

        sealed class DummyState : IGameState
        {
        }
    }
}