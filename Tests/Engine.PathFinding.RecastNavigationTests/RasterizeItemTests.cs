using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// RasterizeItem tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class RasterizeItemTests
    {
        /// <summary>
        /// The constructor stores the triangle and area type.
        /// </summary>
        [TestMethod]
        public void Constructor_StoresTriangleAndAreaType()
        {
            var tri = new Triangle(Vector3.Zero, new Vector3(1, 0, 0), new Vector3(0, 1, 0));
            var item = new RasterizeItem(tri, AreaTypes.RC_WALKABLE_AREA);

            Assert.AreEqual(tri, item.Triangle);
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, item.AreaType);
        }

        /// <summary>
        /// ToString reports the area type followed by the triangle.
        /// </summary>
        [TestMethod]
        public void ToString_ReportsAreaTypeAndTriangle()
        {
            var tri = new Triangle(Vector3.Zero, new Vector3(1, 0, 0), new Vector3(0, 1, 0));
            var item = new RasterizeItem(tri, AreaTypes.RC_WALKABLE_AREA);

            Assert.StartsWith("RC_WALKABLE_AREA => ", item.ToString());
        }
    }
}