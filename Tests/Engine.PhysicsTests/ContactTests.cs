using Engine.Mathematics;
using Engine.Physics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PhysicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class ContactTests
    {
        private static RigidBody CreateBody(float mass, bool isStatic = false)
        {
            return new RigidBody(new RigidBodyState
            {
                Mass = mass,
                IsStatic = isStatic,
                InitialTransform = Matrix4x4.Identity,
            });
        }

        [TestMethod()]
        public void ContactPositionSecondSharedPositionOverloadTest()
        {
            var contact = new Contact();
            IRigidBody b1 = CreateBody(1f);
            IRigidBody b2 = CreateBody(1f);
            var pos = new Vector3(1f, 2f, 3f);

            bool result = contact.SetContactData(b1, b2, in pos, new Vector3(0f, 1f, 0f), 0.5f, 0f, 0f);

            Assert.IsTrue(result);
            // The shared-position overload stores the same position for both bodies
            Assert.AreEqual(pos, contact.PositionFirst);
            Assert.AreEqual(pos, contact.PositionSecond);
        }

        [TestMethod()]
        public void ContactPositionSecondDistinctPositionsTest()
        {
            var contact = new Contact();
            IRigidBody b1 = CreateBody(1f);
            IRigidBody b2 = CreateBody(1f);
            var p1 = new Vector3(1f, 2f, 3f);
            var p2 = new Vector3(4f, 5f, 6f);

            bool result = contact.SetContactData(b1, b2, in p1, in p2, new Vector3(0f, 1f, 0f), 0.5f, 0f, 0f);

            Assert.IsTrue(result);
            Assert.AreEqual(p1, contact.PositionFirst);
            Assert.AreEqual(p2, contact.PositionSecond);
        }

        [TestMethod()]
        public void ContactPositionSecondDampingOverloadTest()
        {
            var contact = new Contact();
            IRigidBody b1 = CreateBody(1f);
            IRigidBody b2 = CreateBody(1f);
            var p1 = new Vector3(1f, 2f, 3f);
            var p2 = new Vector3(4f, 5f, 6f);

            bool result = contact.SetContactData(b1, b2, in p1, in p2, new Vector3(0f, 1f, 0f), 0.5f, 0f, 0f, 0.25f);

            Assert.IsTrue(result);
            Assert.AreEqual(p1, contact.PositionFirst);
            Assert.AreEqual(p2, contact.PositionSecond);
            Assert.AreEqual(0.25f, contact.Damping);
        }

        [TestMethod()]
        public void ContactPositionSecondSwappedWhenBody1HasNoMassTest()
        {
            var contact = new Contact();
            IRigidBody staticBody = CreateBody(float.PositiveInfinity, isStatic: true);
            IRigidBody dynamicBody = CreateBody(5f);
            var p1 = new Vector3(1f, 2f, 3f);
            var p2 = new Vector3(4f, 5f, 6f);

            bool result = contact.SetContactData(staticBody, dynamicBody, in p1, in p2, new Vector3(0f, 1f, 0f), 0.5f, 0f, 0f);

            Assert.IsTrue(result);

            // Body1 without finite mass is swapped with body2, and both positions swap with it
            Assert.AreSame(dynamicBody, contact.GetBody(0));
            Assert.AreEqual(p2, contact.PositionFirst);
            Assert.AreEqual(p1, contact.PositionSecond);
            // The normal is flipped so the resolution direction stays consistent
            Assert.IsTrue(Vector3.NearEqual(new Vector3(0f, -1f, 0f), contact.Normal));
        }

        [TestMethod()]
        public void ContactPositionSecondKeptWhenBody2HasNoMassTest()
        {
            var contact = new Contact();
            IRigidBody dynamicBody = CreateBody(5f);
            IRigidBody staticBody = CreateBody(float.PositiveInfinity, isStatic: true);
            var p1 = new Vector3(1f, 2f, 3f);
            var p2 = new Vector3(4f, 5f, 6f);

            bool result = contact.SetContactData(dynamicBody, staticBody, in p1, in p2, new Vector3(0f, 1f, 0f), 0.5f, 0f, 0f);

            Assert.IsTrue(result);

            // No swap is needed: body1 keeps its finite mass, so the positions stay as passed
            Assert.AreSame(dynamicBody, contact.GetBody(0));
            Assert.AreEqual(p1, contact.PositionFirst);
            Assert.AreEqual(p2, contact.PositionSecond);
        }

        [TestMethod()]
        public void ContactPositionSecondNotSetWhenBothBodiesHaveNoMassTest()
        {
            var contact = new Contact();
            IRigidBody b1 = CreateBody(float.PositiveInfinity, isStatic: true);
            IRigidBody b2 = CreateBody(float.PositiveInfinity, isStatic: true);
            var p1 = new Vector3(1f, 2f, 3f);
            var p2 = new Vector3(4f, 5f, 6f);

            bool result = contact.SetContactData(b1, b2, in p1, in p2, new Vector3(0f, 1f, 0f), 0.5f, 0f, 0f);

            // The contact is rejected and the stored positions keep their default value
            Assert.IsFalse(result);
            Assert.AreEqual(Vector3.Zero, contact.PositionFirst);
            Assert.AreEqual(Vector3.Zero, contact.PositionSecond);
        }
    }
}