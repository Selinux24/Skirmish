using Engine.Mathematics;
using Engine.Physics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PhysicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class JointTests
    {
        private static RigidBody CreateBody(float mass, Vector3 position)
        {
            return new RigidBody(new RigidBodyState
            {
                Mass = mass,
                InitialTransform = Matrix4x4.Translation(position),
            });
        }

        private static ContactResolver CreateResolver()
        {
            return new ContactResolver(ContactResolverSettings.Default);
        }

        [TestMethod()]
        public void Joint_BothFixedEndPoints_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
            {
                _ = new Joint(new FixedEndPoint(Vector3.Zero), new FixedEndPoint(Vector3.One), 2f);
            });
        }

        [TestMethod()]
        public void Joint_WithinLength_GeneratesNoContact()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(1f, 0f, 0f));
            var joint = new Joint(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f);

            var resolver = CreateResolver();
            bool added = joint.AddContact(resolver, 1);

            Assert.IsFalse(added);
            Assert.AreEqual(0, resolver.ContactCount);
        }

        [TestMethod()]
        public void Joint_Stretched_GeneratesContactPullingBodiesTogether()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(3f, 0f, 0f));
            var joint = new Joint(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f);

            var resolver = CreateResolver();
            bool added = joint.AddContact(resolver, 1);

            Assert.IsTrue(added);
            Assert.AreEqual(1, resolver.ContactCount);

            var contact = resolver.GetContact(0);
            Assert.IsNotNull(contact);
            // Normal points from One to Two and penetration is positive: bodies are pulled together
            Assert.IsTrue(Vector3.NearEqual(new Vector3(1f, 0f, 0f), contact.Normal));
            Assert.AreEqual(1f, contact.Penetration, 1e-4f);
            Assert.AreEqual(0f, contact.Damping);
        }

        [TestMethod()]
        public void Joint_Stretched_ResolvePullsBodiesCloser()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(3f, 0f, 0f));
            var joint = new Joint(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 0.5f);

            var resolver = CreateResolver();
            joint.AddContact(resolver, 1);
            resolver.Resolve(1f / 60f);

            Assert.IsGreaterThan(0, r1.Position.X);
            Assert.IsLessThan(3, r2.Position.X);
        }

        [TestMethod()]
        public void Joint_NoMinLength_CompressedGeneratesNoContact()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(0.5f, 0f, 0f));
            var joint = new Joint(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f);

            var resolver = CreateResolver();
            bool added = joint.AddContact(resolver, 1);

            Assert.IsFalse(added);
            Assert.AreEqual(0, resolver.ContactCount);
        }

        [TestMethod()]
        public void Joint_MinLength_CompressedPushesBodiesApart()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(1f, 0f, 0f));
            var joint = new Joint(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f)
            {
                MinLength = 1.5f,
            };

            var resolver = CreateResolver();
            bool added = joint.AddContact(resolver, 1);

            Assert.IsTrue(added);

            var contact = resolver.GetContact(0);
            Assert.IsNotNull(contact);
            // Flipped normal with positive penetration pushes the bodies apart
            Assert.IsTrue(Vector3.NearEqual(new Vector3(-1f, 0f, 0f), contact.Normal));
            Assert.AreEqual(0.5f, contact.Penetration, 1e-4f);
        }

        [TestMethod()]
        public void Joint_MinLength_Compressed_ResolvePushesBodiesApart()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(1f, 0f, 0f));
            var joint = new Joint(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f)
            {
                MinLength = 1.5f,
            };

            var resolver = CreateResolver();
            joint.AddContact(resolver, 1);
            resolver.Resolve(1f / 60f);

            Assert.IsLessThan(0, r1.Position.X);
            Assert.IsGreaterThan(1, r2.Position.X);
        }

        [TestMethod()]
        public void Joint_Inactive_GeneratesNoContact()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(5f, 0f, 0f));
            var joint = new Joint(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f)
            {
                IsActive = false,
            };

            var resolver = CreateResolver();
            Assert.IsFalse(joint.AddContact(resolver, 1));
            Assert.AreEqual(0, resolver.ContactCount);
        }

        [TestMethod()]
        public void Joint_Damping_IsForwardedToContact()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(3f, 0f, 0f));
            var joint = new Joint(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f)
            {
                Damping = 0.5f,
            };

            var resolver = CreateResolver();
            joint.AddContact(resolver, 1);

            var contact = resolver.GetContact(0);
            Assert.IsNotNull(contact);
            Assert.AreEqual(0.5f, contact.Damping);
        }
    }
}