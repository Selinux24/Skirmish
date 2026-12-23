using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class SceneLightPointTests
    {
        const float Tolerance = 1e-3f;
        const string Name = "Point light";

        static SceneLightPoint CreateLight()
        {
            return new SceneLightPoint(Name, true, Color3.White, Color3.Black, true, SceneLightPointDescription.Create(new Vector3(1f, 2f, 3f), 4f, 2f));
        }

        static GameEnvironment CreateEnvironment()
        {
            return new GameEnvironment { LODDistanceMedium = 200f, ShadowRadiusDistanceThreshold = 0.25f };
        }

        static void AssertVec(Vector3 expected, Vector3 actual, string message)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, message);
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, message);
            Assert.AreEqual(expected.Z, actual.Z, Tolerance, message);
        }

        static void AssertMatrix(Matrix4x4 expected, Matrix4x4 actual, string message)
        {
            Assert.IsTrue(Matrix4x4.NearEqual(expected, actual, Tolerance), $"{message}. Expected {expected}, actual {actual}");
        }

        [TestMethod]
        public void Ctor_WithDescription_SetsTransformAndRadiusIntensity()
        {
            var light = CreateLight();

            Assert.AreEqual(Name, light.Name);
            Assert.IsTrue(light.CastShadow);
            Assert.AreEqual(Color3.White, light.DiffuseColor);
            Assert.AreEqual(Color3.Black, light.SpecularColor);
            Assert.IsTrue(light.Enabled);
            AssertVec(new Vector3(1f, 2f, 3f), light.Position, "Position must come from the description");
            Assert.AreEqual(4f, light.Radius, Tolerance, "Radius must come from the description");
            Assert.AreEqual(2f, light.Intensity, Tolerance, "Intensity must come from the description");
        }

        [TestMethod]
        public void ParentTransform_WithoutScaling_KeepsInitialValues()
        {
            var light = CreateLight();

            light.ParentTransform = Matrix4x4.Identity;

            AssertVec(new Vector3(1f, 2f, 3f), light.Position, "Identity parent transform must not change the position");
            Assert.AreEqual(4f, light.Radius, Tolerance, "Identity parent transform must not change the radius");
            Assert.AreEqual(2f, light.Intensity, Tolerance, "Identity parent transform must not change the intensity");
        }

        [TestMethod]
        public void ParentTransform_WithScaling_ScalesRadiusIntensityAndPosition()
        {
            var light = CreateLight();

            light.ParentTransform = Matrix4x4.Scaling(2f);

            AssertVec(new Vector3(2f, 4f, 6f), light.Position, "The position must be scaled by the parent transform");
            Assert.AreEqual(8f, light.Radius, Tolerance, "The radius must be scaled by the parent transform");
            Assert.AreEqual(4f, light.Intensity, Tolerance, "The intensity must be scaled by the parent transform");
        }

        [TestMethod]
        public void Local_ReflectsRadiusAndPosition()
        {
            var light = CreateLight();

            Matrix4x4 local = light.Local;

            Assert.AreEqual(4f, local.M11, Tolerance, "The scale factor must be the radius");
            Assert.AreEqual(4f, local.M22, Tolerance, "The scale factor must be the radius");
            Assert.AreEqual(4f, local.M33, Tolerance, "The scale factor must be the radius");
            AssertVec(new Vector3(1f, 2f, 3f), new Vector3(local.M41, local.M42, local.M43), "The translation must be the light position");
        }

        [TestMethod]
        public void SetShadowParameters_WithIndex_SetsSixCubeMatrices()
        {
            var light = CreateLight();
            Vector3 position = light.Position;

            light.SetShadowParameters(null!, 2);

            Assert.AreEqual(2, light.ShadowMapIndex);
            Assert.AreEqual(1u, light.ShadowMapCount);
            Assert.HasCount(6, light.FromLightVP);

            Matrix4x4 expectedRight = Matrix4x4.LookAtLH(position, position + Vector3.Right, Vector3.Up) * Matrix4x4.PerspectiveFovLH(MathUtils.PiOver2, 1f, 0.1f, light.Radius);
            AssertMatrix(expectedRight, light.FromLightVP[0], "The right cube matrix must aim the light to the right");

            Matrix4x4 expectedForward = Matrix4x4.LookAtLH(position, position + Vector3.ForwardLH, Vector3.Up) * Matrix4x4.PerspectiveFovLH(MathUtils.PiOver2, 1f, 0.1f, light.Radius);
            AssertMatrix(expectedForward, light.FromLightVP[4], "The forward cube matrix must aim the light forward");

            AssertMatrix(Matrix4x4.LookAtLH(position, position - Vector3.Right, Vector3.Up) * Matrix4x4.PerspectiveFovLH(MathUtils.PiOver2, 1f, 0.1f, light.Radius), light.FromLightVP[1], "The left cube matrix must aim the light left");
            AssertMatrix(Matrix4x4.LookAtLH(position, position + Vector3.Up, Vector3.BackwardLH) * Matrix4x4.PerspectiveFovLH(MathUtils.PiOver2, 1f, 0.1f, light.Radius), light.FromLightVP[2], "The up cube matrix must aim the light up");
            AssertMatrix(Matrix4x4.LookAtLH(position, position - Vector3.Up, Vector3.ForwardLH) * Matrix4x4.PerspectiveFovLH(MathUtils.PiOver2, 1f, 0.1f, light.Radius), light.FromLightVP[3], "The down cube matrix must aim the light down");
            AssertMatrix(Matrix4x4.LookAtLH(position, position - Vector3.ForwardLH, Vector3.Up) * Matrix4x4.PerspectiveFovLH(MathUtils.PiOver2, 1f, 0.1f, light.Radius), light.FromLightVP[5], "The backward cube matrix must aim the light backward");

            Assert.AreNotEqual(light.FromLightVP[0], light.FromLightVP[1], "The six cube matrices must differ");
            Assert.AreNotEqual(light.FromLightVP[0], light.FromLightVP[2], "The six cube matrices must differ");
            Assert.AreNotEqual(light.FromLightVP[3], light.FromLightVP[4], "The six cube matrices must differ");
        }

        [TestMethod]
        public void ClearShadowParameters_ResetsIndexCountMatricesAndParameters()
        {
            var light = CreateLight();
            light.SetShadowParameters(null!, 2);

            light.ClearShadowParameters();

            Assert.AreEqual(-1, light.ShadowMapIndex);
            Assert.AreEqual(0u, light.ShadowMapCount);
            Assert.IsEmpty(light.FromLightVP);
        }

        [TestMethod]
        public void GetLightVolume_ReturnsSphereVolume()
        {
            var light = CreateLight();

            var volume = light.GetLightVolume();

            Assert.IsInstanceOfType<IntersectionVolumeSphere>(volume);
            IntersectionVolumeSphere sphere = (IntersectionVolumeSphere)volume;
            AssertVec(new Vector3(1f, 2f, 3f), sphere.Sphere.Center, "The volume center must be the light position");
            Assert.AreEqual(4f, sphere.Sphere.Radius, Tolerance, "The volume radius must be the light radius");
        }

        [TestMethod]
        public void GetVolume_ReturnsLinesWithEndpointsOnTheBoundingSphere()
        {
            var light = CreateLight();

            Line3D[] volume = [.. light.GetVolume(8, 6)];

            Assert.IsGreaterThan(0, volume.Length);
            for (int i = 0; i < volume.Length; i++)
            {
                Assert.AreEqual(light.Radius, Vector3.Distance(light.Position, volume[i].Point1), Tolerance, $"Point {i} must be on the bounding sphere");
                Assert.AreEqual(light.Radius, Vector3.Distance(light.Position, volume[i].Point2), Tolerance, $"Point {i} must be on the bounding sphere");
            }
        }

        [TestMethod]
        public void Clone_CopiesValues()
        {
            var light = CreateLight();

            SceneLightPoint clone = (SceneLightPoint)light.Clone();

            Assert.AreNotSame(light, clone);
            Assert.AreEqual(light.Name, clone.Name);
            Assert.AreEqual(light.CastShadow, clone.CastShadow);
            Assert.AreEqual(light.DiffuseColor, clone.DiffuseColor);
            Assert.AreEqual(light.SpecularColor, clone.SpecularColor);
            Assert.AreEqual(light.Enabled, clone.Enabled);
            AssertVec(light.Position, clone.Position, "The cloned position must match");
            Assert.AreEqual(light.Radius, clone.Radius, Tolerance, "The cloned radius must match");
            Assert.AreEqual(light.Intensity, clone.Intensity, Tolerance, "The cloned intensity must match");
            AssertMatrix(light.Local, clone.Local, "The cloned transform must match");
        }

        [TestMethod]
        public void GetStateAndSetState_RoundTripsValues()
        {
            var light = CreateLight();

            SceneLightPointState state = (SceneLightPointState)light.GetState();

            Assert.AreEqual(light.Name, state.Name);
            Assert.AreEqual(light.CastShadow, state.CastShadow);
            Assert.AreEqual(light.DiffuseColor, state.DiffuseColor);
            Assert.AreEqual(light.SpecularColor, state.SpecularColor);
            Assert.AreEqual(light.Enabled, state.Enabled);
            AssertVec(light.Position, state.Position, "The state position must match");
            Assert.AreEqual(light.Radius, state.Radius, Tolerance, "The state radius must match");
            Assert.AreEqual(light.Intensity, state.Intensity, Tolerance, "The state intensity must match");

            var target = CreateLight();
            target.SetState(state);

            AssertVec(state.Position, target.Position, "The restored position must match the state");
            Assert.AreEqual(state.Radius, target.Radius, Tolerance, "The restored radius must match the state");
            Assert.AreEqual(state.Intensity, target.Intensity, Tolerance, "The restored intensity must match the state");
        }

        [TestMethod]
        public void SetState_WithOtherState_DoesNothing()
        {
            var light = CreateLight();

            light.SetState(new DummyState());

            Assert.AreEqual(Name, light.Name);
            Assert.AreEqual(4f, light.Radius, Tolerance, "The radius must not change with an unrelated state");
            AssertVec(new Vector3(1f, 2f, 3f), light.Position, "The position must not change with an unrelated state");
        }

        [TestMethod]
        public void MarkForShadowCasting_UsesCastShadow()
        {
            GameEnvironment environment = CreateEnvironment();

            var light = CreateLight();
            light.MarkForShadowCasting(environment, light.Position);
            Assert.IsTrue(light.CastShadowsMarked);

            var noShadow = new SceneLightPoint(Name, false, Color3.White, Color3.Black, true, SceneLightPointDescription.Create(new Vector3(1f, 2f, 3f), 4f, 2f));
            noShadow.MarkForShadowCasting(environment, noShadow.Position);
            Assert.IsFalse(noShadow.CastShadowsMarked);
        }

        sealed class DummyState : IGameState
        {
        }
    }
}