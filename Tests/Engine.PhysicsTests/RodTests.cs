using Engine.Mathematics;
using Engine.Physics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PhysicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class RodTests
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
        public void Rod_BothFixedEndPoints_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
            {
                _ = new Rod(new FixedEndPoint(Vector3.Zero), new FixedEndPoint(Vector3.One), 2f);
            });
        }

        [TestMethod()]
        public void Rod_AtLength_GeneratesNoContact()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(2f, 0f, 0f));
            var rod = new Rod(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f, 0.0001f);

            var resolver = CreateResolver();
            bool added = rod.AddContact(resolver, 1);

            Assert.IsFalse(added);
            Assert.AreEqual(0, resolver.ContactCount);
        }

        [TestMethod()]
        public void Rod_WithinTolerance_GeneratesNoContact()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(2.05f, 0f, 0f));
            var rod = new Rod(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f, 0.1f);

            var resolver = CreateResolver();
            bool added = rod.AddContact(resolver, 1);

            Assert.IsFalse(added);
            Assert.AreEqual(0, resolver.ContactCount);
        }

        [TestMethod()]
        public void Rod_Stretched_GeneratesContactPullingBodiesTogether()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(3f, 0f, 0f));
            var rod = new Rod(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f, 0.0001f);

            var resolver = CreateResolver();
            bool added = rod.AddContact(resolver, 1);

            Assert.IsTrue(added);

            var contact = resolver.GetContact(0);
            Assert.IsNotNull(contact);
            Assert.IsTrue(Vector3.NearEqual(new Vector3(1f, 0f, 0f), contact.Normal));
            Assert.AreEqual(1f, contact.Penetration, 1e-4f);
        }

        [TestMethod()]
        public void Rod_Compressed_GeneratesContactPushingBodiesApart()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(1f, 0f, 0f));
            var rod = new Rod(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f, 0.0001f);

            var resolver = CreateResolver();
            bool added = rod.AddContact(resolver, 1);

            Assert.IsTrue(added);

            var contact = resolver.GetContact(0);
            Assert.IsNotNull(contact);
            // Flipped axis (from Two to One) with positive penetration pushes the bodies apart
            Assert.IsTrue(Vector3.NearEqual(new Vector3(-1f, 0f, 0f), contact.Normal));
            Assert.AreEqual(1f, contact.Penetration, 1e-4f);
        }

        [TestMethod()]
        public void Rod_Compressed_ResolvePushesBodiesApart()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(1f, 0f, 0f));
            var rod = new Rod(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f, 0.0001f);

            var resolver = CreateResolver();
            rod.AddContact(resolver, 1);
            resolver.Resolve(1f / 60f);

            Assert.IsLessThan(0, r1.Position.X);
            Assert.IsGreaterThan(1, r2.Position.X);
        }

        [TestMethod()]
        public void Rod_Stretched_ResolvePullsBodiesCloser()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(3f, 0f, 0f));
            var rod = new Rod(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f, 0.0001f);

            var resolver = CreateResolver();
            rod.AddContact(resolver, 1);
            resolver.Resolve(1f / 60f);

            Assert.IsGreaterThan(0, r1.Position.X);
            Assert.IsLessThan(3, r2.Position.X);
        }

        [TestMethod()]
        public void Rod_UsesEndPointAxisNotBodyCenters()
        {
            // Offset end-points so the endpoint axis differs from the body-center axis
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(3f, 0f, 0f));
            var rod = new Rod(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, new Vector3(0f, -1f, 0f)), 2f, 0.0001f);

            var resolver = CreateResolver();
            rod.AddContact(resolver, 1);

            var contact = resolver.GetContact(0);
            Assert.IsNotNull(contact);

            var expectedAxis = Vector3.Normalize(new Vector3(3f, -1f, 0f));
            Assert.IsTrue(Vector3.NearEqual(expectedAxis, contact.Normal));
            Assert.IsFalse(Vector3.NearEqual(new Vector3(1f, 0f, 0f), contact.Normal));
        }

        [TestMethod()]
        public void Rod_DefaultToleranceConstructor_Works()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(3f, 0f, 0f));
            var rod = new Rod(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f);

            var resolver = CreateResolver();
            Assert.IsTrue(rod.AddContact(resolver, 1));
            Assert.AreEqual(0f, rod.Damping);
        }

        [TestMethod()]
        public void Rod_Inactive_GeneratesNoContact()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(5f, 0f, 0f));
            var rod = new Rod(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f)
            {
                IsActive = false,
            };

            var resolver = CreateResolver();
            Assert.IsFalse(rod.AddContact(resolver, 1));
            Assert.AreEqual(0, resolver.ContactCount);
        }

        [TestMethod()]
        public void Rod_Damping_IsForwardedToContact()
        {
            var r1 = CreateBody(1f, Vector3.Zero);
            var r2 = CreateBody(1f, new Vector3(3f, 0f, 0f));
            var rod = new Rod(new BodyEndPoint(r1, Vector3.Zero), new BodyEndPoint(r2, Vector3.Zero), 2f, 0.0001f)
            {
                Damping = 0.25f,
            };

            var resolver = CreateResolver();
            rod.AddContact(resolver, 1);

            var contact = resolver.GetContact(0);
            Assert.IsNotNull(contact);
            Assert.AreEqual(0.25f, contact.Damping);
        }
    }
}