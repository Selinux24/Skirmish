using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Test class for HeightDataItem unit tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class HeightDataItemTests
    {
        [TestMethod]
        public void DefaultConstructor_UsesDefaults()
        {
            var item = new HeightDataItem();

            Assert.AreEqual(0, item.X);
            Assert.AreEqual(0, item.Y);
            Assert.AreEqual(-1, item.I);
        }

        [TestMethod]
        public void ParameterConstructor_StoresValues()
        {
            var item = new HeightDataItem(3, 4, 5);

            Assert.AreEqual(3, item.X);
            Assert.AreEqual(4, item.Y);
            Assert.AreEqual(5, item.I);
        }

        [TestMethod]
        public void ToString_FormatsValues()
        {
            var item = new HeightDataItem(3, 4, 5);

            Assert.AreEqual("X: 3; Y: 4; Index: 5;", item.ToString());
        }
    }
}