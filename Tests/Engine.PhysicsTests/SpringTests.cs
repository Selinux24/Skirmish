using Engine.Mathematics;
using Engine.Physics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PhysicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class SpringTests
    {
        private static RigidBody CreateBody(float mass, Vector3 position)
        {
            return new RigidBody(new RigidBodyState
            {
                Mass = mass,
                InitialTransform = Matrix4x4.Translation(position),
            });
        }

        [TestMethod()]
        public void Spring_DampingDefault_IsZero()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(3f, 0f, 0f));
            var spring = new Spring(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 10f, 2f);

            Assert.AreEqual(0f, spring.Damping);
        }

        [TestMethod()]
        public void Spring_Damping_IsClamped()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(3f, 0f, 0f));
            var spring = new Spring(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 10f, 2f, 5f);

            Assert.AreEqual(1f, spring.Damping);

            spring.Damping = -2f;
            Assert.AreEqual(0f, spring.Damping);
        }

        [TestMethod()]
        public void Spring_Stretched_PullsBodiesTogether()
        {
            var time = 1f / 60f;
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(3f, 0f, 0f));
            var spring = new Spring(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 10f, 2f);

            spring.UpdateForce(time);
            r1.Integrate(time);
            r2.Integrate(time);

            Assert.IsGreaterThan(0, r1.Position.X);
            Assert.IsLessThan(3, r2.Position.X);
        }

        [TestMethod()]
        public void Spring_Stretched_ConservesMomentum()
        {
            var time = 1f / 60f;
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(3f, 0f, 0f));
            var spring = new Spring(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 10f, 2f);

            spring.UpdateForce(time);
            r1.Integrate(time);
            r2.Integrate(time);

            // Forces are equal and opposite: the net linear momentum along the spring axis must be zero
            float momentum = r1.LinearVelocity.X + r2.LinearVelocity.X;
            Assert.AreEqual(0f, momentum, 1e-3f);
        }

        [TestMethod()]
        public void Spring_Compressed_PushesBodiesApart()
        {
            var time = 1f / 60f;
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(1f, 0f, 0f));
            var spring = new Spring(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 10f, 2f);

            spring.UpdateForce(time);
            r1.Integrate(time);
            r2.Integrate(time);

            Assert.IsLessThan(0, r1.Position.X);
            Assert.IsGreaterThan(1, r2.Position.X);
        }

        [TestMethod()]
        public void Spring_AtRestLength_GeneratesNoAxialForce()
        {
            var time = 1f / 60f;
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(2f, 0f, 0f));
            var spring = new Spring(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 10f, 2f);

            spring.UpdateForce(time);
            r1.Integrate(time);
            r2.Integrate(time);

            Assert.AreEqual(0f, r1.LinearVelocity.X, 1e-4f);
            Assert.AreEqual(0f, r2.LinearVelocity.X, 1e-4f);
        }

        [TestMethod()]
        public void Spring_FixedSource_PullsTargetTowardsIt()
        {
            var time = 1f / 60f;
            var r1 = CreateBody(1f, Vector3.Zero);
            var source = new FixedEndPoint(new Vector3(3f, 0f, 0f));
            var spring = new Spring(source, new BodyEndPoint(r1, Vector3.Zero), 10f, 2f);

            // Must not throw even though the fixed end-point has no body to receive the reaction
            spring.UpdateForce(time);
            r1.Integrate(time);

            Assert.IsGreaterThan(0, r1.Position.X);
            Assert.AreEqual(new Vector3(3f, 0f, 0f), source.PositionWorld);
        }

        [TestMethod()]
        public void Spring_CoincidentEndPoints_DoesNotThrow()
        {
            var time = 1f / 60f;
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, Vector3.Zero);
            var spring = new Spring(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 10f, 2f);

            spring.UpdateForce(time);

            Assert.AreEqual(0f, r1.LinearVelocity.X, 1e-4f);
            Assert.AreEqual(0f, r2.LinearVelocity.X, 1e-4f);
        }

        [TestMethod()]
        public void Spring_Damping_ReducesApproachVelocity()
        {
            var time = 1f / 60f;

            // Both springs are stretched and the target approaches the source along the axis
            var rigid1 = CreateBody(1f, Vector3.Zero);
            var rigid2 = CreateBody(1f, new Vector3(2f, 0f, 0f));
            rigid2.AddLinearVelocity(new Vector3(-2f, 0f, 0f));

            var damped1 = CreateBody(1f, Vector3.Zero);
            var damped2 = CreateBody(1f, new Vector3(2f, 0f, 0f));
            damped2.AddLinearVelocity(new Vector3(-2f, 0f, 0f));

            var rigidSpring = new Spring(new BodyEndPoint(rigid1, Vector3.Zero), new BodyEndPoint(rigid2, Vector3.Zero), 10f, 1f);
            var dampedSpring = new Spring(new BodyEndPoint(damped1, Vector3.Zero), new BodyEndPoint(damped2, Vector3.Zero), 10f, 1f)
            {
                Damping = 1f,
            };

            rigidSpring.UpdateForce(time);
            dampedSpring.UpdateForce(time);
            rigid2.Integrate(time);
            damped2.Integrate(time);

            // The damped target keeps more axial velocity: less negative X
            Assert.IsGreaterThan(rigid2.LinearVelocity.X, damped2.LinearVelocity.X);
        }
    }
}