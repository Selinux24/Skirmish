using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public class PolyRefsTests
    {
        [TestMethod]
        public void NewInstance_HasNoResults()
        {
            var refs = new PolyRefs(4);

            Assert.AreEqual(0, refs.Count);
        }

        [TestMethod]
        public void Append_BeforeCapacity_StoresReferenceAndReturnsTrue()
        {
            var refs = new PolyRefs(4);

            Assert.IsTrue(refs.Append(11, 7, 2.5f));
            Assert.AreEqual(1, refs.Count);
            Assert.AreEqual(11, refs.GetReference(0));
        }

        [TestMethod]
        public void Append_KeepsInsertionOrder()
        {
            var refs = new PolyRefs(3);

            Assert.IsTrue(refs.Append(1, 0, 1f));
            Assert.IsTrue(refs.Append(2, 1, 2f));
            Assert.IsTrue(refs.Append(3, 2, 3f));

            Assert.AreEqual(3, refs.Count);
            Assert.AreEqual(1, refs.GetReference(0));
            Assert.AreEqual(2, refs.GetReference(1));
            Assert.AreEqual(3, refs.GetReference(2));
        }

        [TestMethod]
        public void Append_WhenFull_ReturnsFalseAndKeepsCount()
        {
            var refs = new PolyRefs(2);

            Assert.IsTrue(refs.Append(1, 0, 1f));
            Assert.IsTrue(refs.Append(2, 1, 2f));
            Assert.IsFalse(refs.Append(3, 2, 3f));

            Assert.AreEqual(2, refs.Count);
            Assert.AreEqual(2, refs.GetReference(1));
        }

        [TestMethod]
        public void GetReference_BeforeAnyAppend_ReturnsDefault()
        {
            var refs = new PolyRefs(4);

            Assert.AreEqual(0, refs.GetReference(0));
        }
    }
}