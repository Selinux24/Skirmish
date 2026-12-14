using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// BoundsItem tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class BoundsItemTests
    {
        private static readonly Rect SampleBounds = new(1f, 2f, 3f, 4f);

        /// <summary>
        /// A default item has a zero index and an empty rect.
        /// </summary>
        [TestMethod]
        public void Defaults_AreZeroIndexAndEmptyBounds()
        {
            var item = new BoundsItem();

            Assert.AreEqual(0, item.Index);
            Assert.AreEqual(Rect.Empty, item.Bounds);
        }

        /// <summary>
        /// The fields store the item index and its bounds.
        /// </summary>
        [TestMethod]
        public void Fields_StoreIndexAndBounds()
        {
            var item = new BoundsItem { Index = 7, Bounds = SampleBounds };

            Assert.AreEqual(7, item.Index);
            Assert.AreEqual(SampleBounds, item.Bounds);
        }

        /// <summary>
        /// The text representation carries the index and the corner bounds.
        /// </summary>
        [TestMethod]
        public void ToString_CarriesIndexAndCornerBounds()
        {
            var item = new BoundsItem { Index = 7, Bounds = SampleBounds };
            string text = item.ToString();

            Assert.StartsWith("Index 7; Min ", text);
            Assert.Contains("; Max ", text);
            Assert.EndsWith(";", text);
        }

        /// <summary>
        /// Items compare by value.
        /// </summary>
        [TestMethod]
        public void ValueEquality()
        {
            var bounds = new Rect(0f, 0f, 1f, 1f);
            var a = new BoundsItem { Index = 1, Bounds = bounds };
            var b = new BoundsItem { Index = 1, Bounds = bounds };

            Assert.AreEqual(a, b);
            Assert.AreNotEqual(a, new BoundsItem { Index = 2, Bounds = bounds });
        }
    }
}