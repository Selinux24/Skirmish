using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class SceneLightSpotTests
    {
        const float Tolerance = 1e-3f;
        const string Name = "Spot light";

        static SceneLightSpot CreateLight()
        {
            return new SceneLightSpot(Name, true, Color3.White, Color3.Black, true, SceneLightSpotDescription.Create(new Vector3(0f, 0f, -5f), Vector3.ForwardLH, 45f, 10f, 2f));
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

        static void AssertVecExact(Vector3 expected, Vector3 actual, string message)
        {
            Assert.AreEqual(expected.X, actual.X, message);
            Assert.AreEqual(expected.Y, actual.Y, message);
            Assert.AreEqual(expected.Z, actual.Z, message);
        }

        static void AssertMatrix(Matrix4x4 expected, Matrix4x4 actual, string message)
        {
            Assert.IsTrue(Matrix4x4.NearEqual(expected, actual, Tolerance), $"{message}. Expected {expected}, actual {actual}");
        }

        [TestMethod]
        public void Ctor_WithDescription_SetsValues()
        {
            var light = CreateLight();

            Assert.AreEqual(Name, light.Name);
            Assert.IsTrue(light.CastShadow);
            Assert.AreEqual(Color3.White, light.DiffuseColor);
            Assert.AreEqual(Color3.Black, light.SpecularColor);
            Assert.IsTrue(light.Enabled);
            AssertVecExact(new Vector3(0f, 0f, -5f), light.Position, "Position must come from the description");
            AssertVecExact(Vector3.ForwardLH, light.Direction, "Direction must come from the description");
            Assert.AreEqual(45f, light.FallOffAngle, Tolerance, "FallOffAngle must come from the description");
            Assert.AreEqual(10f, light.Radius, Tolerance, "Radius must come from the description");
            Assert.AreEqual(2f, light.Intensity, Tolerance, "Intensity must come from the description");
        }

        [TestMethod]
        public void FallOffAngleRadians_ConvertsToAndFromDegrees()
        {
            var light = CreateLight();

            Assert.AreEqual(MathUtils.PiOver4, light.FallOffAngleRadians, Tolerance, "45 degrees must convert to PiOver4 radians");

            light.FallOffAngleRadians = MathUtils.PiOver2;
            Assert.AreEqual(90f, light.FallOffAngle, Tolerance, "Setting radians must update degrees");
            Assert.AreEqual(MathUtils.PiOver2, light.FallOffAngleRadians, Tolerance, "Reading radians must reflect the new value");
        }

        [TestMethod]
        public void CreateFromPositionDirection_ForwardDirection_UsesForwardLHAsUp()
        {
            Matrix4x4 trn = SceneLightSpot.CreateFromPositionDirection(new Vector3(0f, 0f, -5f), Vector3.ForwardLH);

            AssertVecExact(new Vector3(0f, 0f, -5f), new Vector3(trn.M41, trn.M42, trn.M43), "The translation must be the position");
            AssertVecExact(new Vector3(-1f, 0f, 0f), new Vector3(trn.M11, trn.M12, trn.M13), "With direction parallel to Up, Right must be the negative X axis");
            AssertVecExact(new Vector3(0f, 0f, -1f), new Vector3(trn.M31, trn.M32, trn.M33), "The third row must be the negative of the direction");
        }

        [TestMethod]
        public void CreateFromPositionDirection_UpDirection_UsesUp()
        {
            Matrix4x4 trn = SceneLightSpot.CreateFromPositionDirection(Vector3.Zero, Vector3.Up);

            AssertVecExact(Vector3.Zero, new Vector3(trn.M41, trn.M42, trn.M43), "The translation must be the position");
            AssertVecExact(new Vector3(1f, 0f, 0f), new Vector3(trn.M11, trn.M12, trn.M13), "With direction Up, Right must be the X axis");
            AssertVecExact(new Vector3(0f, -1f, 0f), new Vector3(trn.M31, trn.M32, trn.M33), "The third row must be the negative of the direction");
        }

        [TestMethod]
        public void BoundingSphere_UsesHalfRadiusAlongDirection()
        {
            var light = CreateLight();

            BoundingSphere sphere = light.BoundingSphere;

            AssertVec(new Vector3(0f, 0f, 0f), sphere.Center, "The center must be the position moved half the radius along the direction");
            Assert.AreEqual(5f, sphere.Radius, Tolerance, "The radius must be half of the light radius");
        }

        [TestMethod]
        public void Local_ReflectsHalfRadiusAndCenter()
        {
            var light = CreateLight();

            Matrix4x4 local = light.Local;

            Assert.AreEqual(5f, local.M11, Tolerance, "The scale factor must be half the radius");
            Assert.AreEqual(5f, local.M22, Tolerance, "The scale factor must be half the radius");
            Assert.AreEqual(5f, local.M33, Tolerance, "The scale factor must be half the radius");
            AssertVec(new Vector3(0f, 0f, 0f), new Vector3(local.M41, local.M42, local.M43), "The translation must be the bounding sphere center");
        }

        [TestMethod]
        public void ParentTransform_Identity_KeepsInitialValues()
        {
            var light = CreateLight();

            light.ParentTransform = Matrix4x4.Identity;

            AssertVec(new Vector3(0f, 0f, -5f), light.Position, "Identity parent transform must not change the position");
            Assert.AreEqual(10f, light.Radius, Tolerance, "Identity parent transform must not change the radius");
            Assert.AreEqual(2f, light.Intensity, Tolerance, "Identity parent transform must not change the intensity");
            AssertVec(Vector3.BackwardLH, light.Direction, "The reflection decomposition flips the direction to the backward axis");
        }

        [TestMethod]
        public void ParentTransform_WithScaling_ScalesRadiusIntensityAndPosition()
        {
            var light = CreateLight();

            light.ParentTransform = Matrix4x4.Scaling(2f);

            AssertVec(new Vector3(0f, 0f, -10f), light.Position, "The position must be scaled by the parent transform");
            Assert.AreEqual(20f, light.Radius, Tolerance, "The radius must be scaled by the parent transform");
            Assert.AreEqual(4f, light.Intensity, Tolerance, "The intensity must be scaled by the parent transform");
            AssertVec(Vector3.BackwardLH, light.Direction, "The reflection decomposition flips the direction to the backward axis");
        }

        [TestMethod]
        public void ParentTransform_WithRotation_MovesPosition()
        {
            var light = CreateLight();

            light.ParentTransform = Matrix4x4.RotationY(MathUtils.PiOver4);

            float s = MathF.Sqrt(2f) / 2f;
            AssertVec(new Vector3(-5f * s, 0f, -5f * s), light.Position, "The position must be rotated by the parent transform");
            Assert.AreEqual(10f, light.Radius, Tolerance, "Rotation must not change the radius");
            AssertVec(new Vector3(-s, 0f, -s), light.Direction, "The direction must follow the parent rotation flipped by the reflection decomposition");
        }

        [TestMethod]
        public void SetShadowParameters_WithIndex_SetsConeMatrix()
        {
            var light = CreateLight();
            Vector3 position = light.Position;

            light.SetShadowParameters(null!, 1);

            Assert.AreEqual(1, light.ShadowMapIndex);
            Assert.AreEqual(1u, light.ShadowMapCount);
            Assert.HasCount(1, light.FromLightVP);

            Matrix4x4 expected = Matrix4x4.LookAtLH(position, position + Vector3.ForwardLH * light.Radius, Vector3.Up)
                * Matrix4x4.PerspectiveFovLH(light.FallOffAngleRadians * 2f, 1f, 1f, light.Radius);
            AssertMatrix(expected, light.FromLightVP[0], "The matrix must aim the cone and use the fall-off angle");
        }

        [TestMethod]
        public void ClearShadowParameters_ResetsIndexCountAndMatrices()
        {
            var light = CreateLight();
            light.SetShadowParameters(null!, 1);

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
            AssertVec(new Vector3(0f, 0f, 0f), sphere.Sphere.Center, "The volume center must be the bounding sphere center");
            Assert.AreEqual(5f, sphere.Sphere.Radius, Tolerance, "The volume radius must be the bounding sphere radius");
        }

        [TestMethod]
        public void GetVolume_ReturnsConeLinesInsideTheCone()
        {
            var light = CreateLight();

            Line3D[] volume = [.. light.GetVolume(8)];

            Assert.IsGreaterThan(0, volume.Length);
            float maxDistance = MathF.Sqrt(light.Radius * light.Radius + light.Radius * light.Radius) + Tolerance;
            bool hasApex = false;
            foreach (Line3D line in volume)
            {
                Assert.IsLessThanOrEqualTo(maxDistance, Vector3.Distance(light.Position, line.Point1));
                Assert.IsLessThanOrEqualTo(maxDistance, Vector3.Distance(light.Position, line.Point2));
                if (Vector3.Distance(light.Position, line.Point1) < Tolerance || Vector3.Distance(light.Position, line.Point2) < Tolerance)
                {
                    hasApex = true;
                }
            }
            Assert.IsTrue(hasApex, "The cone must have an apex at the light position");
        }

        [TestMethod]
        public void Clone_CopiesValues()
        {
            var light = CreateLight();

            SceneLightSpot clone = (SceneLightSpot)light.Clone();

            Assert.AreNotSame(light, clone);
            Assert.AreEqual(light.Name, clone.Name);
            Assert.AreEqual(light.CastShadow, clone.CastShadow);
            Assert.AreEqual(light.DiffuseColor, clone.DiffuseColor);
            Assert.AreEqual(light.SpecularColor, clone.SpecularColor);
            Assert.AreEqual(light.Enabled, clone.Enabled);
            AssertVec(light.Position, clone.Position, "The cloned position must match");
            AssertVec(-light.Direction, clone.Direction, "The clone direction must match the reflection-flipped direction");
            Assert.AreEqual(light.FallOffAngle, clone.FallOffAngle, Tolerance, "The cloned fall-off angle must match");
            Assert.AreEqual(light.Radius, clone.Radius, Tolerance, "The cloned radius must match");
            Assert.AreEqual(light.Intensity, clone.Intensity, Tolerance, "The cloned intensity must match");
        }

        [TestMethod]
        public void GetStateAndSetState_RoundTripsValues()
        {
            var light = CreateLight();

            SceneLightSpotState state = (SceneLightSpotState)light.GetState();

            Assert.AreEqual(light.Name, state.Name);
            Assert.AreEqual(light.CastShadow, state.CastShadow);
            Assert.AreEqual(light.DiffuseColor, state.DiffuseColor);
            Assert.AreEqual(light.SpecularColor, state.SpecularColor);
            Assert.AreEqual(light.Enabled, state.Enabled);
            AssertVec(light.Position, state.Position, "The state position must match");
            AssertVec(light.Direction, state.Direction, "The state direction must match");
            Assert.AreEqual(light.FallOffAngle, state.Angle, Tolerance, "The state angle must match the fall-off angle");
            Assert.AreEqual(light.Radius, state.Radius, Tolerance, "The state radius must match");
            Assert.AreEqual(light.Intensity, state.Intensity, Tolerance, "The state intensity must match");

            var target = CreateLight();
            target.SetState(state);

            AssertVec(state.Position, target.Position, "The restored position must match the state");
            AssertVec(state.Direction, target.Direction, "The restored direction must match the state");
            Assert.AreEqual(state.Angle, target.FallOffAngle, Tolerance, "The restored fall-off angle must match the state");
            Assert.AreEqual(state.Radius, target.Radius, Tolerance, "The restored radius must match the state");
            Assert.AreEqual(state.Intensity, target.Intensity, Tolerance, "The restored intensity must match the state");
        }

        [TestMethod]
        public void SetState_WithOtherState_DoesNothing()
        {
            var light = CreateLight();

            light.SetState(new DummyState());

            Assert.AreEqual(Name, light.Name);
            Assert.AreEqual(10f, light.Radius, Tolerance, "The radius must not change with an unrelated state");
            AssertVec(new Vector3(0f, 0f, -5f), light.Position, "The position must not change with an unrelated state");
            AssertVec(Vector3.ForwardLH, light.Direction, "The direction must not change with an unrelated state");
        }

        [TestMethod]
        public void MarkForShadowCasting_UsesCastShadow()
        {
            GameEnvironment environment = CreateEnvironment();

            var light = CreateLight();
            light.MarkForShadowCasting(environment, light.Position);
            Assert.IsTrue(light.CastShadowsMarked);

            var noShadow = new SceneLightSpot(Name, false, Color3.White, Color3.Black, true, SceneLightSpotDescription.Create(new Vector3(0f, 0f, -5f), Vector3.ForwardLH, 45f, 10f, 2f));
            noShadow.MarkForShadowCasting(environment, noShadow.Position);
            Assert.IsFalse(noShadow.CastShadowsMarked);
        }

        sealed class DummyState : IGameState
        {
        }
    }
}