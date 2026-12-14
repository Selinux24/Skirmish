using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// IndexedEdge tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class IndexedEdgeTests
    {
        /// <summary>
        /// The constructor stores the edge index and share count.
        /// </summary>
        [TestMethod]
        public void Constructor_StoresEdgeIndexAndShareCount()
        {
            var edge = new IndexedEdge(5, 2);

            Assert.AreEqual(5, edge.EdgeIndex);
            Assert.AreEqual(2, edge.ShareCount);

            edge.ShareCount = 7;
            Assert.AreEqual(7, edge.ShareCount);
        }

        /// <summary>
        /// Exists finds an edge by index and increments its share count.
        /// </summary>
        [TestMethod]
        public void Exists_FindsEdgeAndIncrementsShareCount()
        {
            IndexedEdge[] edges = [new IndexedEdge(5, 0), new IndexedEdge(7, 0)];

            Assert.IsTrue(IndexedEdge.Exists(edges, 2, 7));
            Assert.AreEqual(1, edges[1].ShareCount);

            Assert.IsFalse(IndexedEdge.Exists(edges, 2, 9));
            Assert.AreEqual(1, edges[1].ShareCount);
        }

        /// <summary>
        /// Exists only scans up to the given edge count.
        /// </summary>
        [TestMethod]
        public void Exists_RespectsEdgeCountLimit()
        {
            IndexedEdge[] edges = [new IndexedEdge(5, 0), new IndexedEdge(7, 0)];

            Assert.IsFalse(IndexedEdge.Exists(edges, 1, 7), "Only the first edge must be scanned");
            Assert.AreEqual(0, edges[1].ShareCount);
        }

        /// <summary>
        /// CountOpenEdges counts edges with fewer than two shares.
        /// </summary>
        [TestMethod]
        public void CountOpenEdges_CountsEdgesBelowTwoShares()
        {
            IndexedEdge[] edges = [new IndexedEdge(5, 0), new IndexedEdge(7, 2), new IndexedEdge(9, 1)];

            Assert.AreEqual(2, IndexedEdge.CountOpenEdges(edges, 3));
            Assert.AreEqual(1, IndexedEdge.CountOpenEdges(edges, 2));
            Assert.AreEqual(0, IndexedEdge.CountOpenEdges(edges, 0));
        }
    }
}