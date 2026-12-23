using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class SceneLightDirectionalTests
    {
        const float Tolerance = 1e-3f;

        static GameEnvironment CreateEnvironment()
        {
            return new GameEnvironment { LODDistanceMedium = 200f, ShadowRadiusDistanceThreshold = 0.25f };
        }

        static IGameTime Time(float elapsedSeconds)
        {
            var mock = new Mock<IGameTime>();
            mock.Setup(t => t.ElapsedSeconds).Returns(elapsedSeconds);
            mock.Setup(t => t.ElapsedTime).Returns(TimeSpan.FromSeconds(elapsedSeconds));
            return mock.Object;
        }

        static void AssertVec(Vector3 expected, Vector3 actual, string message)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, message);
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, message);
            Assert.AreEqual(expected.Z, actual.Z, Tolerance, message);
        }

        static void AssertVecExact(Vector3 expected, Vector3 actual, string message)
        {
            Assert.AreEqual(expected.X, actual.X, message);
            Assert.AreEqual(expected.Y, actual.Y, message);
            Assert.AreEqual(expected.Z, actual.Z, message);
        }

        static Camera CreateCamera()
        {
            var cam = Camera.CreateFree(new Vector3(0f, 0f, -10f), Vector3.Zero, 800, 600);
            cam.Update(Time(0f));
            return cam;
        }

        static SceneLightDirectional CreateLight(bool castShadow = true, Vector3 direction = default, float brightness = 1f)
        {
            return new SceneLightDirectional("Directional light", castShadow, Color3.White, Color3.Black, true, direction == Vector3.Zero ? Vector3.ForwardLH : direction, brightness);
        }

        [TestMethod]
        public void KeyLight_HasDefaultPrimaryLightValues()
        {
            var light = SceneLightDirectional.KeyLight;

            Assert.AreEqual("Key light", light.Name);
            Assert.IsTrue(light.CastShadow);
            Assert.IsTrue(light.Enabled);
            Assert.AreEqual(0.8f, light.Brightness, Tolerance);
            Assert.AreEqual(0.8f, light.BaseBrightness, Tolerance);
            AssertVecExact(new Vector3(-0.5265408f, -0.5735765f, -0.6275069f), light.Direction, "The key light direction must match the default");
            Assert.AreEqual(new Color3(1f, 0.9607844f, 0.8078432f) * 0.8f, light.DiffuseColor);
            Assert.AreEqual(light.DiffuseColor, light.SpecularColor);
        }

        [TestMethod]
        public void FillLight_HasDefaultSecondaryLightValues()
        {
            var light = SceneLightDirectional.FillLight;

            Assert.AreEqual("Fill light", light.Name);
            Assert.IsFalse(light.CastShadow);
            Assert.AreEqual(0.5f, light.Brightness, Tolerance);
            AssertVecExact(new Vector3(0.7198464f, 0.3420201f, 0.6040227f), light.Direction, "The fill light direction must match the default");
            Assert.AreEqual(Color3.Black, light.SpecularColor);
        }

        [TestMethod]
        public void BackLight_HasDefaultTertiaryLightValues()
        {
            var light = SceneLightDirectional.BackLight;

            Assert.AreEqual("Back light", light.Name);
            Assert.IsFalse(light.CastShadow);
            Assert.AreEqual(0.1f, light.Brightness, Tolerance);
            AssertVecExact(new Vector3(0.4545195f, -0.7660444f, 0.4545195f), light.Direction, "The back light direction must match the default");
        }

        [TestMethod]
        public void StaticLights_ReturnNewInstances()
        {
            var keyFirst = SceneLightDirectional.KeyLight;
            var keySecond = SceneLightDirectional.KeyLight;
            Assert.AreNotSame(keyFirst, keySecond, "Each access must create a new key light");

            var fillFirst = SceneLightDirectional.FillLight;
            var fillSecond = SceneLightDirectional.FillLight;
            Assert.AreNotSame(fillFirst, fillSecond, "Each access must create a new fill light");

            var backFirst = SceneLightDirectional.BackLight;
            var backSecond = SceneLightDirectional.BackLight;
            Assert.AreNotSame(backFirst, backSecond, "Each access must create a new back light");
        }

        [TestMethod]
        public void Ctor_SetsDirectionAndBrightness()
        {
            var light = CreateLight(true, Vector3.ForwardLH, 2f);

            Assert.AreEqual("Directional light", light.Name);
            Assert.IsTrue(light.CastShadow);
            Assert.AreEqual(Color3.White, light.DiffuseColor);
            Assert.AreEqual(Color3.Black, light.SpecularColor);
            Assert.IsTrue(light.Enabled);
            AssertVecExact(Vector3.ForwardLH, light.Direction, "Direction must come from the constructor");
            Assert.AreEqual(2f, light.Brightness, Tolerance);
            Assert.AreEqual(2f, light.BaseBrightness, Tolerance);
        }

        [TestMethod]
        public void ParentTransform_WithScaling_TransformsDirection()
        {
            var light = CreateLight(true, Vector3.ForwardLH, 1f);

            light.ParentTransform = Matrix4x4.Scaling(2f);

            AssertVecExact(new Vector3(0f, 0f, 2f), light.Direction, "The direction must be transformed by the parent transform");
        }

        [TestMethod]
        public void MarkForShadowCasting_UsesCastShadow()
        {
            GameEnvironment environment = CreateEnvironment();

            var key = SceneLightDirectional.KeyLight;
            Assert.IsTrue(key.MarkForShadowCasting(environment));
            Assert.IsTrue(key.CastShadowsMarked);

            var fill = SceneLightDirectional.FillLight;
            Assert.IsFalse(fill.MarkForShadowCasting(environment));
            Assert.IsFalse(fill.CastShadowsMarked);

            var custom = CreateLight(false, Vector3.ForwardLH, 1f);
            Assert.IsFalse(custom.MarkForShadowCasting(environment));
            Assert.IsFalse(custom.CastShadowsMarked);
        }

        [TestMethod]
        public void SetShadowParameters_WithCameraAndCascades_SetsShadowMatrices()
        {
            Camera cam = CreateCamera();
            var light = CreateLight(true, Vector3.ForwardLH, 2f);
            light.UpdateEnvironment(2048, [10f, 30f, 100f]);

            light.SetShadowParameters(cam, 2);

            Assert.AreEqual(2, light.ShadowMapIndex);
            Assert.AreEqual(1u, light.ShadowMapCount);
            Assert.HasCount(3, light.FromLightVP);
            AssertVec(new Vector3(0f, 0f, 40f), light.Position, "The light position must be the camera position moved half the cascade range");
            Assert.IsGreaterThan(0f, light.ToCascadeScale.X, "The cascade scale must be positive");

            var volume = light.GetLightVolume();
            Assert.IsInstanceOfType<IntersectionVolumeSphere>(volume);
            IntersectionVolumeSphere sphere = (IntersectionVolumeSphere)volume;
            AssertVec(new Vector3(0f, 0f, -10f), sphere.Sphere.Center, "The volume center must be the camera position");
            Assert.AreEqual(100f, sphere.Sphere.Radius, Tolerance, "The volume radius must be the camera far plane distance");

            Assert.AreNotEqual(Matrix4x4.Identity, light.FromLightVP[0], "The cascade projection must differ from identity");
            Assert.AreNotEqual(Matrix4x4.Identity, light.ToShadowSpace, "The shadow space must differ from identity");
        }

        [TestMethod]
        public void UpdateEnvironment_WithSameCascades_DoesNotRebuild()
        {
            Camera cam = CreateCamera();
            var light = CreateLight(true, Vector3.ForwardLH, 2f);
            light.UpdateEnvironment(2048, [10f, 30f, 100f]);
            light.UpdateEnvironment(2048, [10f, 30f, 100f]);

            light.SetShadowParameters(cam, 0);

            Assert.HasCount(3, light.FromLightVP);
        }

        [TestMethod]
        public void UpdateEnvironment_WithNewCascades_RebuildsMatrices()
        {
            Camera cam = CreateCamera();
            var light = CreateLight(true, Vector3.ForwardLH, 2f);
            light.UpdateEnvironment(2048, [10f, 50f]);

            light.SetShadowParameters(cam, 0);

            Assert.HasCount(2, light.FromLightVP);
        }

        [TestMethod]
        public void ClearShadowParameters_ResetsAllShadowState()
        {
            Camera cam = CreateCamera();
            var light = CreateLight(true, Vector3.ForwardLH, 2f);
            light.UpdateEnvironment(2048, [10f, 30f, 100f]);
            light.SetShadowParameters(cam, 1);

            light.ClearShadowParameters();

            Assert.AreEqual(-1, light.ShadowMapIndex);
            Assert.AreEqual(0u, light.ShadowMapCount);
            Assert.IsEmpty(light.FromLightVP);
            Assert.AreEqual(Matrix4x4.Identity, light.ToShadowSpace);
            Assert.IsTrue(light.ToCascadeOffsetX == Vector4.Zero);
            Assert.IsTrue(light.ToCascadeOffsetY == Vector4.Zero);
            Assert.IsTrue(light.ToCascadeScale == Vector4.Zero);
            AssertVec(Vector3.Zero, light.Position, "Position must be reset");
        }

        [TestMethod]
        public void Clone_CopiesValuesButNotBaseBrightness()
        {
            var light = CreateLight(true, Vector3.ForwardLH, 2f);

            SceneLightDirectional clone = (SceneLightDirectional)light.Clone();

            Assert.AreNotSame(light, clone);
            Assert.AreEqual(light.Name, clone.Name);
            Assert.AreEqual(light.CastShadow, clone.CastShadow);
            Assert.AreEqual(light.DiffuseColor, clone.DiffuseColor);
            Assert.AreEqual(light.SpecularColor, clone.SpecularColor);
            Assert.AreEqual(light.Enabled, clone.Enabled);
            AssertVecExact(light.Direction, clone.Direction, "The cloned direction must match");
            Assert.AreEqual(light.Brightness, clone.Brightness, Tolerance, "The cloned brightness must match");
            Assert.AreEqual(1f, clone.BaseBrightness, Tolerance, "The base brightness must not be cloned");
        }

        [TestMethod]
        public void GetStateAndSetState_RoundTripsValues()
        {
            var light = CreateLight(true, Vector3.ForwardLH, 2f);

            SceneLightDirectionalState state = (SceneLightDirectionalState)light.GetState();

            Assert.AreEqual(light.Name, state.Name);
            Assert.AreEqual(light.CastShadow, state.CastShadow);
            Assert.AreEqual(light.DiffuseColor, state.DiffuseColor);
            Assert.AreEqual(light.SpecularColor, state.SpecularColor);
            Assert.AreEqual(light.Enabled, state.Enabled);
            AssertVecExact(light.Direction, state.Direction, "The state direction must match");
            Assert.AreEqual(2f, state.BaseBrightness, Tolerance);
            Assert.AreEqual(2f, state.Brightness, Tolerance);

            var target = CreateLight(true, Vector3.Right, 1f);
            target.SetState(state);

            AssertVecExact(state.Direction, target.Direction, "The restored direction must match the state");
            Assert.AreEqual(state.BaseBrightness, target.BaseBrightness, Tolerance, "The restored base brightness must match the state");
            Assert.AreEqual(state.Brightness, target.Brightness, Tolerance, "The restored brightness must match the state");
        }

        [TestMethod]
        public void SetState_WithOtherState_DoesNothing()
        {
            var light = CreateLight(true, Vector3.ForwardLH, 2f);

            light.SetState(new DummyState());

            Assert.AreEqual("Directional light", light.Name);
            AssertVecExact(Vector3.ForwardLH, light.Direction, "The direction must not change with an unrelated state");
            Assert.AreEqual(2f, light.Brightness, Tolerance, "The brightness must not change with an unrelated state");
        }

        sealed class DummyState : IGameState
        {
        }
    }
}