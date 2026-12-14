using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// Test class for ChunkyTriMesh.BoundsItemComparerY unit tests
    /// </summary>
    [TestClass]
    public sealed class BoundsItemComparerYTests
    {
        private static BoundsItem Item(float top, float bottom, int index) =>
            new() { Index = index, Bounds = new Rect(0f, top, 1f, bottom - top) };

        private readonly ChunkyTriMesh.BoundsItemComparerY _comparer = new();

        /// <summary>
        /// A smaller top bound sorts before the other.
        /// </summary>
        [TestMethod]
        public void Compare_LessOnTop_ReturnsNegative()
        {
            Assert.AreEqual(-1, _comparer.Compare(Item(0, 1, 0), Item(5, 6, 0)));
        }

        /// <summary>
        /// A greater top bound sorts after the other.
        /// </summary>
        [TestMethod]
        public void Compare_GreaterOnTop_ReturnsPositive()
        {
            Assert.AreEqual(1, _comparer.Compare(Item(5, 6, 0), Item(0, 1, 0)));
        }

        /// <summary>
        /// With equal top, a smaller bottom bound sorts first.
        /// </summary>
        [TestMethod]
        public void Compare_LessOnBottom_ReturnsNegative()
        {
            Assert.AreEqual(-1, _comparer.Compare(Item(0, 1, 0), Item(0, 5, 0)));
        }

        /// <summary>
        /// With equal top, a greater bottom bound sorts after.
        /// </summary>
        [TestMethod]
        public void Compare_GreaterOnBottom_ReturnsPositive()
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