using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// ChunkyTriMeshNode tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class ChunkyTriMeshNodeTests
    {
        /// <summary>
        /// The empty sentinel marks a non-leaf escape node.
        /// </summary>
        [TestMethod]
        public void Empty_IsSentinel()
        {
            Assert.AreEqual(-1, ChunkyTriMeshNode.Empty.Index);
            Assert.AreEqual(0, ChunkyTriMeshNode.Empty.Count);
            Assert.AreEqual(Rect.Empty, ChunkyTriMeshNode.Empty.Bounds);
        }

        /// <summary>
        /// The constructor stores the index, triangle count and bounds.
        /// </summary>
        [TestMethod]
        public void Constructor_StoresValues()
        {
            var node = new ChunkyTriMeshNode(3, 7, new Rect(1f, 2f, 3f, 4f));

            Assert.AreEqual(3, node.Index);
            Assert.AreEqual(7, node.Count);
            Assert.AreEqual(1f, node.Bounds.Left);
            Assert.AreEqual(2f, node.Bounds.Top);
            Assert.AreEqual(4f, node.Bounds.Right);
            Assert.AreEqual(6f, node.Bounds.Bottom);
        }

        /// <summary>
        /// The text representation carries the index, count and corner bounds.
        /// </summary>
        [TestMethod]
        public void ToString_ContainsIndexCountAndBounds()
        {
            var node = new ChunkyTriMeshNode(5, 3, new Rect(1f, 2f, 3f, 4f));
            string text = node.ToString();

            Assert.StartsWith("Index 5; Count 3; Min ", text);
            Assert.Contains("Max ", text);
        }

        /// <summary>
        /// Nodes compare by value.
        /// </summary>
        [TestMethod]
        public void ValueEquality()
        {
            var bounds = new Rect(0f, 0f, 1f, 1f);
            var a = new ChunkyTriMeshNode(1, 2, bounds);
            var b = new ChunkyTriMeshNode(1, 2, bounds);

            Assert.AreEqual(a, b);
            Assert.AreNotEqual(a, new ChunkyTriMeshNode(2, 2, bounds));
        }
    }
}