using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// PolyMeshTriangleIndices tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class PolyMeshTriangleIndicesTests
    {
        /// <summary>
        /// The constructor stores the three point indices and the flags.
        /// </summary>
        [TestMethod]
        public void Constructor_StoresPointsAndFlags()
        {
            var tri = new PolyMeshTriangleIndices(1, 2, 3, 0x65);

            Assert.AreEqual(1, tri.Point1);
            Assert.AreEqual(2, tri.Point2);
            Assert.AreEqual(3, tri.Point3);
            Assert.AreEqual(0x65, tri.Flags);
        }

        /// <summary>
        /// The indexer returns each point by position.
        /// </summary>
        [TestMethod]
        public void Indexer_ReturnsPointsByIndex()
        {
            var tri = new PolyMeshTriangleIndices(10, 20, 30, 0);

            Assert.AreEqual(10, tri[0]);
            Assert.AreEqual(20, tri[1]);
            Assert.AreEqual(30, tri[2]);
        }

        /// <summary>
        /// An out-of-range indexer throws ArgumentOutOfRangeException.
        /// </summary>
        [TestMethod]
        public void Indexer_OutOfRange_ThrowsArgumentOutOfRange()
        {
            var tri = new PolyMeshTriangleIndices(1, 2, 3, 0);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => { _ = tri[3]; });
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => { _ = tri[-1]; });
        }

        /// <summary>
        /// GetDetailTriEdgeFlags extracts the two-bit flag for each edge.
        /// </summary>
        [TestMethod]
        public void GetDetailTriEdgeFlags_ExtractsPerEdgeFlags()
        {
            // 0x39 = 0b11_10_01 -> edge0=1 (Boundary), edge1=2, edge2=3
            var tri = new PolyMeshTriangleIndices(0, 0, 0, 0x39);

            Assert.AreEqual((int)DetailTriEdgeFlagTypes.Boundary, (int)tri.GetDetailTriEdgeFlags(0));
            Assert.AreEqual(2, (int)tri.GetDetailTriEdgeFlags(1));
            Assert.AreEqual(3, (int)tri.GetDetailTriEdgeFlags(2));
        }

        /// <summary>
        /// Zero flags yield zero for every edge.
        /// </summary>
        [TestMethod]
        public void GetDetailTriEdgeFlags_ZeroFlags_ReturnsZero()
        {
            var tri = new PolyMeshTriangleIndices(0, 0, 0, 0);

            Assert.AreEqual(0, (int)tri.GetDetailTriEdgeFlags(0));
            Assert.AreEqual(0, (int)tri.GetDetailTriEdgeFlags(1));
            Assert.AreEqual(0, (int)tri.GetDetailTriEdgeFlags(2));
        }
    }
}