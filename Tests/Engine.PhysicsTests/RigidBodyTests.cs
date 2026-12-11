using Engine.Mathematics;
using Engine.Physics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PhysicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class RigidBodyTests
    {
        [TestMethod()]
        public void RigidBodyAddForceAtPointAtCenterTest()
        {
            var time = 1f / 60f;
            var body = new RigidBody(new RigidBodyState { Mass = 1f, InitialTransform = Matrix4x4.Identity });

            // Force applied at the center of mass: linear motion only, no torque
            body.AddForceAtPoint(new Vector3(6f, 0f, 0f), Vector3.Zero);
            body.Integrate(time);

            Assert.IsGreaterThan(0f, body.LinearVelocity.X);
            Assert.AreEqual(0f, body.AngularVelocity.X, 1e-4f);
            Assert.AreEqual(0f, body.AngularVelocity.Y, 1e-4f);
            Assert.AreEqual(0f, body.AngularVelocity.Z, 1e-4f);
        }

        [TestMethod()]
        public void RigidBodyAddForceAtPointOffsetTest()
        {
            var time = 1f / 60f;
            var body = new RigidBody(new RigidBodyState { Mass = 1f, InitialTransform = Matrix4x4.Identity });

            // Force applied at an offset: both linear and angular effects must be present.
            // The force overcomes the body gravity so the net linear velocity stays positive
            body.AddForceAtPoint(new Vector3(0f, 60f, 0f), new Vector3(1f, 0f, 0f));
            body.Integrate(time);

            Assert.IsGreaterThan(0f, body.LinearVelocity.Y);
            Assert.IsGreaterThan(0f, body.AngularVelocity.Z);
        }

        [TestMethod()]
        public void RigidBody_Constructor_SetsStateFromBodyState()
        {
            var body = new RigidBody(new RigidBodyState
            {
                Mass = 2f,
                Friction = 0.5f,
                Restitution = 0.25f,
                InitialTransform = Matrix4x4.Translation(1, 2, 3)
            });

            Assert.AreEqual(2f, body.Mass);
            Assert.AreEqual(0.5f, body.InverseMass);
            Assert.AreEqual(0.5f, body.Friction);
            Assert.AreEqual(0.25f, body.Restitution);
            Assert.IsTrue(Vector3.NearEqual(new Vector3(1, 2, 3), body.Position));
            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.LinearVelocity));
            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.AngularVelocity));
            Assert.IsTrue(Vector3.NearEqual(Constants.GravityForce, body.Acceleration));
            Assert.IsTrue(body.IsAwake, "A new dynamic body starts awake");
            Assert.IsTrue(body.CanSleep, "A new dynamic body can sleep");
            Assert.IsFalse(body.IsStatic);
        }

        [TestMethod()]
        public void RigidBody_Constructor_StaticBody_MarksAsStatic()
        {
            var body = new RigidBody(new RigidBodyState { IsStatic = true });

            Assert.IsTrue(body.IsStatic);
            Assert.IsFalse(body.IsAwake, "Static bodies are never awake");
            Assert.IsFalse(body.CanSleep, "Static bodies can never sleep");
        }

        [TestMethod()]
        public void RigidBody_SetInitialState_ScaledTransform_Throws()
        {
            var body = new RigidBody(new RigidBodyState());

            Assert.Throws<ArgumentException>(() =>
                body.SetInitialState(Matrix4x4.Scaling(2f, 2f, 2f)));
        }

        [TestMethod()]
        public void RigidBody_SetInitialState_ResetsMotion()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 1f });
            body.AddLinearVelocity(new Vector3(5, 0, 0));
            body.AddAngularVelocity(new Vector3(0, 5, 0));
            body.Integrate(0.1f);

            body.SetInitialState(Matrix4x4.Translation(5, 0, 0));

            Assert.IsTrue(Vector3.NearEqual(new Vector3(5, 0, 0), body.Position));
            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.LinearVelocity));
            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.AngularVelocity));
            Assert.IsTrue(body.IsAwake, "Resetting the state wakes the body up");
        }

        [TestMethod()]
        public void RigidBody_SetState_UpdatesPositionAndTransform()
        {
            var body = new RigidBody(new RigidBodyState());
            var rotation = Quaternion.RotationAxis(Vector3.Up, MathF.PI / 2);

            body.SetState(new Vector3(1, 2, 3), rotation);

            Assert.IsTrue(Vector3.NearEqual(new Vector3(1, 2, 3), body.Position));
            Assert.IsTrue(Matrix4x4.NearEqual(
                Matrix4x4.RotationQuaternion(rotation) * Matrix4x4.Translation(new Vector3(1, 2, 3)),
                body.Transform));
        }

        [TestMethod()]
        public void RigidBody_SetState_ScaledTransform_Throws()
        {
            var body = new RigidBody(new RigidBodyState());

            Assert.Throws<ArgumentException>(() =>
                body.SetState(Matrix4x4.Scaling(2f, 2f, 2f)));
        }

        [TestMethod()]
        public void RigidBody_SetMass_ZeroMass_SetsInfiniteInverseMass()
        {
            var body = new RigidBody(new RigidBodyState());

            body.SetMass(0f);

            Assert.AreEqual(0f, body.Mass);
            Assert.IsTrue(float.IsPositiveInfinity(body.InverseMass), "Zero mass leads to infinite inverse mass");
        }

        [TestMethod()]
        public void RigidBody_HasFiniteMass_ReflectsMassAndStaticState()
        {
            var dynamic = new RigidBody(new RigidBodyState { Mass = 1f });
            Assert.IsTrue(dynamic.HasFiniteMass());

            var massless = new RigidBody(new RigidBodyState { Mass = float.PositiveInfinity });
            Assert.IsFalse(massless.HasFiniteMass());

            var body = new RigidBody(new RigidBodyState { Mass = 1f, IsStatic = true });
            Assert.IsFalse(body.HasFiniteMass(), "Static bodies do not have finite mass");
        }

        [TestMethod()]
        public void RigidBody_SetIntertiaCoefficients_ScalesTensorByMass()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 2f });

            body.SetIntertiaCoefficients(1f, 2f, 3f);

            Assert.AreEqual(2f, body.InertiaTensor.M11, 1e-4f);
            Assert.AreEqual(4f, body.InertiaTensor.M22, 1e-4f);
            Assert.AreEqual(6f, body.InertiaTensor.M33, 1e-4f);
            Assert.AreEqual(0.5f, body.InverseInertiaTensor.M11, 1e-4f);
            Assert.AreEqual(0.25f, body.InverseInertiaTensor.M22, 1e-4f);
            Assert.AreEqual(1f / 6f, body.InverseInertiaTensor.M33, 1e-4f);
        }

        [TestMethod()]
        public void RigidBody_SetIntertiaCoefficients_Static_Ignored()
        {
            var body = new RigidBody(new RigidBodyState { IsStatic = true });

            body.SetIntertiaCoefficients(1f, 1f, 1f);

            Assert.IsTrue(Matrix3x3.NearEqual(Matrix3x3.Identity, body.InertiaTensor), "Static bodies keep the identity inertia tensor");
        }

        [TestMethod()]
        public void RigidBody_SetAwakeState_Sleeping_ZeroesVelocities()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 1f });
            body.AddLinearVelocity(new Vector3(5, 0, 0));
            body.AddAngularVelocity(new Vector3(0, 5, 0));

            body.SetAwakeState(false);

            Assert.IsFalse(body.IsAwake);
            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.LinearVelocity));
            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.AngularVelocity));
        }

        [TestMethod()]
        public void RigidBody_SetAwakeState_Static_NeverAwake()
        {
            var body = new RigidBody(new RigidBodyState { IsStatic = true });

            body.SetAwakeState(true);

            Assert.IsFalse(body.IsAwake, "Static bodies cannot be woken up");
        }

        [TestMethod()]
        public void RigidBody_SetCanSleepState_DisallowingSleep_WakesSleepingBody()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 1f });
            body.Integrate(1000f);
            Assert.IsFalse(body.IsAwake, "A motionless body falls asleep");

            body.SetCanSleepState(false);

            Assert.IsFalse(body.CanSleep);
            Assert.IsTrue(body.IsAwake, "Disabling sleep wakes the body up");
        }

        [TestMethod()]
        public void RigidBody_SetCanSleepState_Static_ForcedFalse()
        {
            var body = new RigidBody(new RigidBodyState { IsStatic = true });

            body.SetCanSleepState(true);

            Assert.IsFalse(body.CanSleep, "Static bodies can never sleep");
        }

        [TestMethod()]
        public void RigidBody_Integrate_GravityUpdatesVelocityAndPosition()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 1f });
            var time = 0.1f;
            var damping = MathF.Pow(Constants.LinearDamping, time);

            body.Integrate(time);

            Assert.IsTrue(Vector3.NearEqual(Constants.GravityForce, body.LastFrameAcceleration), "Without forces, acceleration is just gravity");
            // Velocity: gravity over time, damped once before the position update and once more at the end
            Assert.IsTrue(Vector3.NearEqual(new Vector3(0, -20f * time * damping * damping, 0), body.LinearVelocity));
            // Position uses the velocity after the first damping application only
            Assert.IsTrue(Vector3.NearEqual(new Vector3(0, -20f * time * damping * time, 0), body.Position));
        }

        [TestMethod()]
        public void RigidBody_Integrate_TorqueChangesAngularVelocity()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 1f });
            body.SetIntertiaCoefficients(1f, 1f, 1f);
            var time = 0.1f;
            var damping = MathF.Pow(Constants.AngularDamping, time);

            body.AddTorque(new Vector3(0, 10, 0));
            body.Integrate(time);

            Assert.IsTrue(Vector3.NearEqual(new Vector3(0, 10f * time * damping * damping, 0), body.AngularVelocity));
        }

        [TestMethod()]
        public void RigidBody_SetDamping_ZeroDamping_ErasesVelocity()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 1f });
            body.SetDamping(0f, 0f);
            body.AddLinearVelocity(new Vector3(1, 0, 0));

            body.Integrate(0.1f);

            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.LinearVelocity), "Zero damping erases all linear velocity");
            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.Position), "No motion is applied");
        }

        [TestMethod()]
        public void RigidBody_SetDamping_NoDamping_PreservesAccelerationOnlyVelocity()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 1f });
            body.SetDamping(1f, 1f);

            body.Integrate(0.5f);

            Assert.IsTrue(Vector3.NearEqual(new Vector3(0, -10f, 0), body.LinearVelocity), "With unit damping, only gravity acts");
            Assert.IsTrue(Vector3.NearEqual(new Vector3(0, -5f, 0), body.Position));
        }

        [TestMethod()]
        public void RigidBody_Integrate_SleepingBody_DoesNothing()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 1f });
            body.Integrate(1000f);
            Assert.IsFalse(body.IsAwake, "A motionless body falls asleep");

            var position = body.Position;
            var linearVelocity = body.LinearVelocity;

            body.Integrate(0.1f);

            Assert.IsTrue(Vector3.NearEqual(position, body.Position), "Sleeping bodies do not move");
            Assert.IsTrue(Vector3.NearEqual(linearVelocity, body.LinearVelocity));
        }

        [TestMethod()]
        public void RigidBody_Integrate_MovingBodyStaysAwake()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 1f });

            body.Integrate(1f / 60f);

            Assert.IsTrue(body.IsAwake, "A falling body keeps its kinetic energy and stays awake");
        }

        [TestMethod()]
        public void RigidBody_Integrate_StaticBody_DoesNothing()
        {
            var body = new RigidBody(new RigidBodyState { IsStatic = true });

            body.AddForce(new Vector3(0, 100, 0));
            body.Integrate(0.1f);

            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.Position));
            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.LinearVelocity));
            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.LastFrameAcceleration));
        }

        [TestMethod()]
        public void RigidBody_AddForce_IgnoresZeroAndWakesSleepingBody()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 1f });
            body.Integrate(1000f);
            Assert.IsFalse(body.IsAwake);

            body.AddForce(Vector3.Zero);
            Assert.IsFalse(body.IsAwake, "A zero force does not wake the body up");

            body.AddForce(new Vector3(0, 100, 0));
            Assert.IsTrue(body.IsAwake, "A real force wakes the body up");
        }

        [TestMethod()]
        public void RigidBody_AddForceAtBodyPoint_TransformsLocalPointToWorld()
        {
            var time = 1f / 60f;
            var body = new RigidBody(new RigidBodyState { Mass = 1f });

            // Local point (1,0,0) of an identity-transformed body maps to the same world point,
            // so an upward force must produce the same positive Z torque as AddForceAtPoint
            body.AddForceAtBodyPoint(new Vector3(0f, 60f, 0f), new Vector3(1f, 0f, 0f));
            body.Integrate(time);

            Assert.IsGreaterThan(0f, body.LinearVelocity.Y);
            Assert.IsGreaterThan(0f, body.AngularVelocity.Z);
        }

        [TestMethod()]
        public void RigidBody_ImpulseMethods_AccumulateChangesAndIgnoreZero()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 1f });
            var rotation = body.Rotation;

            body.AddLinearVelocity(new Vector3(1, 0, 0));
            body.AddLinearVelocity(Vector3.Zero);
            Assert.IsTrue(Vector3.NearEqual(new Vector3(1, 0, 0), body.LinearVelocity));

            body.AddAngularVelocity(new Vector3(0, 1, 0));
            body.AddAngularVelocity(Vector3.Zero);
            Assert.IsTrue(Vector3.NearEqual(new Vector3(0, 1, 0), body.AngularVelocity));

            body.AddPosition(new Vector3(0, 2, 0));
            body.AddPosition(Vector3.Zero);
            Assert.IsTrue(Vector3.NearEqual(new Vector3(0, 2, 0), body.Position));

            body.AddOrientation(Quaternion.Zero);
            Assert.IsTrue(Quaternion.NearEqual(rotation, body.Rotation), "A zero orientation change is ignored");

            body.AddOrientation(new Quaternion(0f, 0f, 0f, 1f));
            Assert.IsLessThan(MathUtils.ZeroTolerance, MathF.Abs(body.Rotation.X * body.Rotation.X + body.Rotation.Y * body.Rotation.Y
                + body.Rotation.Z * body.Rotation.Z + body.Rotation.W * body.Rotation.W - 1f),
                "The orientation stays normalized after being changed");
        }

        [TestMethod()]
        public void RigidBody_ImpulseMethods_Static_Ignored()
        {
            var body = new RigidBody(new RigidBodyState { IsStatic = true });

            body.AddLinearVelocity(new Vector3(1, 0, 0));
            body.AddAngularVelocity(new Vector3(0, 1, 0));
            body.AddPosition(new Vector3(0, 1, 0));
            body.AddOrientation(new Quaternion(0f, 0f, 0f, 1f));
            body.SetDamping(0f, 0f);

            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.LinearVelocity));
            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.AngularVelocity));
            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, body.Position));
        }

        [TestMethod()]
        public void RigidBody_SpaceConversions_RoundTripUnderRotationAndTranslation()
        {
            var rotation = Quaternion.RotationAxis(Vector3.Up, MathF.PI / 3);
            var body = new RigidBody(new RigidBodyState
            {
                InitialTransform = Matrix4x4.Translation(1, 2, 3) * Matrix4x4.RotationQuaternion(rotation)
            });

            var point = new Vector3(1, 0.5f, -2);
            var direction = new Vector3(0, 0, 1);

            var worldPoint = body.GetPointInWorldSpace(point);
            var localPoint = body.GetPointInLocalSpace(worldPoint);
            Assert.IsTrue(Vector3.NearEqual(point, localPoint), "World to local point conversion round-trips");

            var worldDirection = body.GetDirectionInWorldSpace(direction);
            var localDirection = body.GetDirectionInLocalSpace(worldDirection);
            Assert.IsTrue(Vector3.NearEqual(direction, localDirection), "World to local direction conversion round-trips");

            // The rotation around Y preserves the Y component of directions
            Assert.AreEqual(direction.Y, worldDirection.Y, MathUtils.ZeroTolerance);
        }
    }
}