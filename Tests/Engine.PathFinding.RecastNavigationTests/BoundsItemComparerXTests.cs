using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// Test class for ChunkyTriMesh.BoundsItemComparerX unit tests
    /// </summary>
    [TestClass]
    public sealed class BoundsItemComparerXTests
    {
        private static BoundsItem Item(float left, float right, int index) =>
            new() { Index = index, Bounds = new Rect(left, 0f, right - left, 1f) };

        private readonly ChunkyTriMesh.BoundsItemComparerX _comparer = new();

        /// <summary>
        /// A smaller left bound sorts before the other.
        /// </summary>
        [TestMethod]
        public void Compare_LessOnLeft_ReturnsNegative()
        {
            Assert.AreEqual(-1, _comparer.Compare(Item(0, 1, 0), Item(5, 6, 0)));
        }

        /// <summary>
        /// A greater left bound sorts after the other.
        /// </summary>
        [TestMethod]
        public void Compare_GreaterOnLeft_ReturnsPositive()
        {
            Assert.AreEqual(1, _comparer.Compare(Item(5, 6, 0), Item(0, 1, 0)));
        }

        /// <summary>
        /// With equal left, a smaller right bound sorts first.
        /// </summary>
        [TestMethod]
        public void Compare_LessOnRight_ReturnsNegative()
        {
            Assert.AreEqual(-1, _comparer.Compare(Item(0, 1, 0), Item(0, 5, 0)));
        }

        /// <summary>
        /// With equal left, a greater right bound sorts after.
        /// </summary>
        [TestMethod]
        public void Compare_GreaterOnRight_ReturnsPositive()
        {
            Assert.AreEqual(1, _comparer.Compare(Item(0, 5, 0), Item(0, 1, 0)));
        }

        /// <summary>
        /// With equal bounds, a lower index sorts first.
        /// </summary>
        [TestMethod]
        public void Compare_LessOnIndex_ReturnsNegative()
        {
            Assert.AreEqual(-1, _comparer.Compare(Item(0, 1, 1), Item(0, 1, 2)));
        }

        /// <summary>
        /// With equal bounds, a higher index sorts after.
        /// </summary>
        [TestMethod]
        public void Compare_GreaterOnIndex_ReturnsPositive()
        {
            Assert.AreEqual(1, _comparer.Compare(Item(0, 1, 2), Item(0, 1, 1)));
        }

        /// <summary>
        /// Identical bounds and index compare equal.
        /// </summary>
        [TestMethod]
        public void Compare_Equal_ReturnsZero()
        {
            Assert.AreEqual(0, _comparer.Compare(Item(2, 4, 3), Item(2, 4, 3)));
        }
    }
}