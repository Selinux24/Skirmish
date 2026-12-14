using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// IndexedRegionEdge tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class IndexedRegionEdgeTests
    {
        /// <summary>
        /// The constructor stores both edge indices, the region and the area.
        /// </summary>
        [TestMethod]
        public void Constructor_StoresIndicesRegionAndArea()
        {
            var edge = new IndexedRegionEdge(1, 2, 3, 4);

            Assert.AreEqual(1, edge.EdgeIndexA);
            Assert.AreEqual(2, edge.EdgeIndexB);
            Assert.AreEqual(3, edge.Region);
            Assert.AreEqual(4, edge.Area);

            edge.EdgeIndexA = 9;
            Assert.AreEqual(9, edge.EdgeIndexA);
        }
    }
}