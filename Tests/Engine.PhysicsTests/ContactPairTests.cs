using Engine.Mathematics;
using Engine.Physics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PhysicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class ContactPairTests
    {
        private static IPhysicsObject CreateObject()
        {
            var body = new RigidBody(new RigidBodyState { Mass = 1f });
            var mock = new Mock<IPhysicsObject>();
            mock.Setup(o => o.RigidBody).Returns(body);
            mock.Setup(o => o.GetBroadPhaseBounds())
                .Returns(new IntersectionVolumeSphere(new BoundingSphere(body.Position, 0.5f)));
            return mock.Object;
        }

        [TestMethod()]
        public void ContactPair_Default_IsEmpty()
        {
            var pair = default(ContactPair);

            Assert.IsNull(pair.Obj1);
            Assert.IsNull(pair.Obj2);
        }

        [TestMethod()]
        public void ContactPair_Setters_StoresObjects()
        {
            var obj1 = CreateObject();
            var obj2 = CreateObject();

            var pair = new ContactPair { Obj1 = obj1, Obj2 = obj2 };

            Assert.AreEqual(obj1, pair.Obj1);
            Assert.AreEqual(obj2, pair.Obj2);
        }

        [TestMethod()]
        public void ContactPair_SameObjectsInSameOrder_AreEqual()
        {
            var obj1 = CreateObject();
            var obj2 = CreateObject();

            var left = new ContactPair { Obj1 = obj1, Obj2 = obj2 };
            var right = new ContactPair { Obj1 = obj1, Obj2 = obj2 };

            Assert.IsTrue(left.Equals(right));
            Assert.IsTrue(left == right);
            Assert.IsFalse(left != right);
        }

        [TestMethod()]
        public void ContactPair_ReversedOrder_IsNotEqual()
        {
            var obj1 = CreateObject();
            var obj2 = CreateObject();

            var left = new ContactPair { Obj1 = obj1, Obj2 = obj2 };
            var right = new ContactPair { Obj1 = obj2, Obj2 = obj1 };

            // Equality is ordered; reverse pairs must be checked explicitly by the simulator
            Assert.IsFalse(left.Equals(right));
            Assert.IsFalse(left == right);
            Assert.IsTrue(left != right);
        }

        [TestMethod()]
        public void ContactPair_DifferentObjects_AreNotEqual()
        {
            var obj1 = CreateObject();
            var obj2 = CreateObject();
            var obj3 = CreateObject();

            var left = new ContactPair { Obj1 = obj1, Obj2 = obj2 };
            var right = new ContactPair { Obj1 = obj1, Obj2 = obj3 };

            Assert.IsFalse(left.Equals(right));
        }

        [TestMethod()]
        public void ContactPair_EmptyPair_AreEqual()
        {
            var left = default(ContactPair);
            var right = new ContactPair();

            Assert.IsTrue(left.Equals(right));
            Assert.IsTrue(left == right);
        }

        [TestMethod()]
        public void ContactPair_NullObject_IsNotEqualToNonEmpty()
        {
            var left = new ContactPair { Obj1 = CreateObject() };
            var right = new ContactPair();

            Assert.IsFalse(left.Equals(right));
            Assert.IsTrue(left != right);
        }

        [TestMethod()]
        public void ContactPair_EqualsObject_UsesInterfaceEquality()
        {
            var obj1 = CreateObject();
            var obj2 = CreateObject();

            var left = new ContactPair { Obj1 = obj1, Obj2 = obj2 };
            var right = new ContactPair { Obj1 = obj1, Obj2 = obj2 };

            Assert.IsTrue(((object)left).Equals(right));
            Assert.IsFalse(left.Equals(null));
            Assert.IsFalse(left.Equals("not a pair"));
        }

        [TestMethod()]
        public void ContactPair_GetHashCode_IsConsistentAndOrderDependent()
        {
            var obj1 = CreateObject();
            var obj2 = CreateObject();

            var left = new ContactPair { Obj1 = obj1, Obj2 = obj2 };
            var right = new ContactPair { Obj1 = obj1, Obj2 = obj2 };
            var reversed = new ContactPair { Obj1 = obj2, Obj2 = obj1 };

            // Equal pairs must share hash code
            Assert.AreEqual(left.GetHashCode(), right.GetHashCode());
            // Different order should produce a different hash code (not guaranteed, but expected
            // from HashCode.Combine); it allows dictionary lookups to distinguish the order
            Assert.AreNotEqual(left.GetHashCode(), reversed.GetHashCode());
        }

        [TestMethod()]
        public void ContactPair_Dictionary_KeepsPairsDistinct()
        {
            var obj1 = CreateObject();
            var obj2 = CreateObject();

            var left = new ContactPair { Obj1 = obj1, Obj2 = obj2 };
            var reversed = new ContactPair { Obj1 = obj2, Obj2 = obj1 };
            var duplicate = new ContactPair { Obj1 = obj1, Obj2 = obj2 };

            var dictionary = new Dictionary<ContactPair, int>
            {
                { left, 1 },
                { reversed, 2 }
            };

            // The reversed pair is a distinct key and the duplicate is retrievable
            Assert.HasCount(2, dictionary);
            Assert.AreEqual(1, dictionary[duplicate]);
            Assert.IsTrue(dictionary.ContainsKey(reversed));
        }

        [TestMethod()]
        public void ContactPair_SetToNull_ClearsObjects()
        {
            var pair = new ContactPair { Obj1 = CreateObject(), Obj2 = CreateObject() };

            pair.Obj1 = null;
            pair.Obj2 = null;

            Assert.IsNull(pair.Obj1);
            Assert.IsNull(pair.Obj2);
            Assert.IsTrue(pair == default);
        }
    }
}