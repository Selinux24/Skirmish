using Engine.Collections;
using Engine.Collections.Helpers;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.Collections
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class QuadTreeNodeHelperTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod]
        public void TestNullNodeGuards()
        {
            Assert.IsEmpty(QuadTreeNodeHelper<QuadTreeNode>.GetBoundingBoxes(null, 0));
            Assert.IsEmpty(QuadTreeNodeHelper<QuadTreeNode>.GetLeafNodes(null));
            Assert.IsNull(QuadTreeNodeHelper<QuadTreeNode>.GetNodeAtPosition(null, Vector3.Zero));
            Assert.IsNull(QuadTreeNodeHelper<QuadTreeNode>.GetClosestNodeAtPosition(null, Vector3.Zero));
            Assert.AreEqual(-1, QuadTreeNodeHelper<QuadTreeNode>.GetMaxLevel(null));
        }

        [TestMethod]
        public void TestGetMaxLevelOnTree()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(2);

            QuadTree q = new(bbox, options);

            Assert.AreEqual(2, QuadTreeNodeHelper<QuadTreeNode>.GetMaxLevel(q.Root));
            Assert.AreEqual(2, QuadTreeNodeHelper<QuadTreeNode>.GetMaxLevel(q.Root.TopLeftChild));
            Assert.AreEqual(2, QuadTreeNodeHelper<QuadTreeNode>.GetMaxLevel(q.Root.TopLeftChild.TopLeftChild));
        }
    }
}