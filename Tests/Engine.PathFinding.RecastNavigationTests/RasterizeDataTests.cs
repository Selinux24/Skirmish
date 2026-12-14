using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// RasterizeData tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class RasterizeDataTests
    {
        /// <summary>
        /// The constructor stores all fields.
        /// </summary>
        [TestMethod]
        public void Constructor_StoresAllFields()
        {
            var data = new RasterizeData(4, 5, 2, 9, AreaTypes.RC_WALKABLE_AREA, 7);

            Assert.AreEqual(4, data.X);
            Assert.AreEqual(5, data.Y);
            Assert.AreEqual(2, data.SMin);
            Assert.AreEqual(9, data.SMax);
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, data.Area);
            Assert.AreEqual(7, data.FlagMergeThr);
        }

        /// <summary>
        /// ToString reports every field.
        /// </summary>
        [TestMethod]
        public void ToString_ReportsAllFields()
        {
            var data = new RasterizeData(4, 5, 2, 9, AreaTypes.RC_WALKABLE_AREA, 7);

            string text = data.ToString();

            Assert.Contains("X: 4", text);
            Assert.Contains("Y: 5", text);
            Assert.Contains("SMin: 2", text);
            Assert.Contains("SMax: 9", text);
            Assert.Contains("Area: RC_WALKABLE_AREA", text);
            Assert.Contains("FlagMergeThr: 7", text);
        }
    }
}