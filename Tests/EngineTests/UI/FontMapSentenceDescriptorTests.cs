using Engine.BuiltIn.Format;
using Engine.Mathematics;
using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.UI
{
    /// <summary>
    /// Tests for the atomic Add behavior of the sentence descriptor
    /// </summary>
    /// <remarks>
    /// Items are added atomically (all or nothing): a partial addition would leave the index
    /// buffer out of sync with the vertex buffer, drawing some characters with missing triangles
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FontMapSentenceDescriptorTests
    {
        /// <summary>
        /// Adding an empty item set must succeed without changes
        /// </summary>
        [TestMethod()]
        public void AddEmptyItemSet_ShouldSucceedWithoutChanges()
        {
            var desc = FontMapSentenceDescriptor<VertexFont>.Create(4);

            Assert.IsTrue(desc.Add([], [], [], Color.White));
            Assert.AreEqual(0u, desc.VertexCount);
            Assert.AreEqual(0u, desc.IndexCount);
        }
        /// <summary>
        /// When the index buffer cannot hold all the item indices, the whole addition must be
        /// rolled back to keep vertices and indices in sync
        /// </summary>
        [TestMethod()]
        public void AddWithInsufficientIndexSpace_ShouldRollBackCompletely()
        {
            var desc = FontMapSentenceDescriptor<VertexFont>.Create(4);

            //Vertices fit (2 of 16) but the index buffer only holds 7 of the 10 requested indices
            desc.Indices = new uint[7];

            var vertices = new Vector3[2];
            var uvs = new Vector2[2];
            var indices = new uint[10];

            Assert.IsFalse(desc.Add(indices, vertices, uvs, Color.White));
            Assert.AreEqual(0u, desc.IndexCount, "The index count must be rolled back to its previous value");
            Assert.AreEqual(0u, desc.VertexCount, "The vertex count must stay intact, because the item vertices were never written");
        }
        /// <summary>
        /// Vertices and uvs with different lengths must be rejected
        /// </summary>
        [TestMethod()]
        public void AddWithMismatchedVerticesAndUvs_ShouldThrow()
        {
            var desc = FontMapSentenceDescriptor<VertexFont>.Create(4);

            Assert.Throws<ArgumentException>(() =>
                desc.Add([0, 1], [Vector3.Zero], [Vector2.Zero, Vector2.Zero], Color.White));
        }
    }
}
