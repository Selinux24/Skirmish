using Engine.Mathematics;
using Engine.Physics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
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
    }
}