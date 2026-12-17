using Engine.Collections;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;

namespace EngineTests.Collections
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class QuadTreeTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod]
        public void TestConstructor()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(1);

            QuadTree q = new(bbox, options);

            Assert.IsNotNull(q);
            Assert.IsNotNull(q.Root);

            var children = q.Root.GetChildren().ToArray();
            Assert.IsNotNull(children);

            Assert.HasCount(4, children);
            Assert.IsNotNull(children[0]);
            Assert.IsNotNull(children[1]);
            Assert.IsNotNull(children[2]);
            Assert.IsNotNull(children[3]);

            Assert.AreSequenceEqual([], children[0].GetChildren());
            Assert.AreSequenceEqual([], children[1].GetChildren());
            Assert.AreSequenceEqual([], children[2].GetChildren());
            Assert.AreSequenceEqual([], children[3].GetChildren());
        }

        [TestMethod]
        public void TestParent()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(2);

            QuadTree q = new(bbox, options);
            Assert.IsNull(q.Root.Parent);

            var children = q.Root.GetChildren();
            Assert.AreEqual(q.Root, children[0].Parent);
            Assert.AreEqual(q.Root, children[1].Parent);
            Assert.AreEqual(q.Root, children[2].Parent);
            Assert.AreEqual(q.Root, children[3].Parent);

            var children0 = children[0].GetChildren();
            Assert.AreEqual(children[0], children0[0].Parent);
            Assert.AreEqual(children[0], children0[1].Parent);
            Assert.AreEqual(children[0], children0[2].Parent);
            Assert.AreEqual(children[0], children0[3].Parent);

            var children1 = children[1].GetChildren();
            Assert.AreEqual(children[1], children1[0].Parent);
            Assert.AreEqual(children[1], children1[1].Parent);
            Assert.AreEqual(children[1], children1[2].Parent);
            Assert.AreEqual(children[1], children1[3].Parent);

            var children2 = children[2].GetChildren();
            Assert.AreEqual(children[2], children2[0].Parent);
            Assert.AreEqual(children[2], children2[1].Parent);
            Assert.AreEqual(children[2], children2[2].Parent);
            Assert.AreEqual(children[2], children2[3].Parent);

            var children3 = children[3].GetChildren();
            Assert.AreEqual(children[3], children3[0].Parent);
            Assert.AreEqual(children[3], children3[1].Parent);
            Assert.AreEqual(children[3], children3[2].Parent);
            Assert.AreEqual(children[3], children3[3].Parent);
        }

        [TestMethod]
        public void TestLeaf()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(2);

            QuadTree q = new(bbox, options);
            Assert.IsFalse(q.Root.IsLeaf);

            var children = q.Root.GetChildren();
            Assert.IsFalse(children[0].IsLeaf);
            Assert.IsFalse(children[1].IsLeaf);
            Assert.IsFalse(children[2].IsLeaf);
            Assert.IsFalse(children[3].IsLeaf);

            var children0 = children[0].GetChildren();
            Assert.IsTrue(children0[0].IsLeaf);
            Assert.IsTrue(children0[1].IsLeaf);
            Assert.IsTrue(children0[2].IsLeaf);
            Assert.IsTrue(children0[3].IsLeaf);

            var children1 = children[1].GetChildren();
            Assert.IsTrue(children1[0].IsLeaf);
            Assert.IsTrue(children1[1].IsLeaf);
            Assert.IsTrue(children1[2].IsLeaf);
            Assert.IsTrue(children1[3].IsLeaf);

            var children2 = children[2].GetChildren();
            Assert.IsTrue(children2[0].IsLeaf);
            Assert.IsTrue(children2[1].IsLeaf);
            Assert.IsTrue(children2[2].IsLeaf);
            Assert.IsTrue(children2[3].IsLeaf);

            var children3 = children[3].GetChildren();
            Assert.IsTrue(children3[0].IsLeaf);
            Assert.IsTrue(children3[1].IsLeaf);
            Assert.IsTrue(children3[2].IsLeaf);
            Assert.IsTrue(children3[3].IsLeaf);
        }

        [TestMethod]
        public void TestIds()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(2);

            QuadTree q = new(bbox, options);
            Assert.AreEqual(-1, q.Root.Id);

            var children = q.Root.GetChildren();
            Assert.AreEqual(-1, children[0].Id);
            Assert.AreEqual(-1, children[1].Id);
            Assert.AreEqual(-1, children[2].Id);
            Assert.AreEqual(-1, children[3].Id);

            var children0 = children[0].GetChildren();
            Assert.AreEqual(0, children0[0].Id);
            Assert.AreEqual(1, children0[1].Id);
            Assert.AreEqual(2, children0[2].Id);
            Assert.AreEqual(3, children0[3].Id);

            var children1 = children[1].GetChildren();
            Assert.AreEqual(4, children1[0].Id);
            Assert.AreEqual(5, children1[1].Id);
            Assert.AreEqual(6, children1[2].Id);
            Assert.AreEqual(7, children1[3].Id);

            var children2 = children[2].GetChildren();
            Assert.AreEqual(8, children2[0].Id);
            Assert.AreEqual(9, children2[1].Id);
            Assert.AreEqual(10, children2[2].Id);
            Assert.AreEqual(11, children2[3].Id);

            var children3 = children[3].GetChildren();
            Assert.AreEqual(12, children3[0].Id);
            Assert.AreEqual(13, children3[1].Id);
            Assert.AreEqual(14, children3[2].Id);
            Assert.AreEqual(15, children3[3].Id);
        }

        [TestMethod]
        public void TestLevels()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(2);

            QuadTree q = new(bbox, options);
            Assert.AreEqual(0, q.Root.Level);

            var children = q.Root.GetChildren();
            Assert.AreEqual(1, children[0].Level);
            Assert.AreEqual(1, children[1].Level);
            Assert.AreEqual(1, children[2].Level);
            Assert.AreEqual(1, children[3].Level);

            var children2 = children[0].GetChildren();
            Assert.AreEqual(2, children2[0].Level);
            Assert.AreEqual(2, children2[1].Level);
            Assert.AreEqual(2, children2[2].Level);
            Assert.AreEqual(2, children2[3].Level);
        }

        [TestMethod]
        public void TestBoundaries()
        {
            Vector3 min = Vector3.One * -10f;
            Vector3 max = Vector3.One * +10f;
            Vector3 topLeft = new(-5, 0, -5);
            Vector3 bottomLeft = new(5, 0, -5);
            Vector3 topRight = new(-5, 0, 5);
            Vector3 bottomRight = new(5, 0, 5);
            BoundingBox bbox = new(min, max);
            QuadTreeOptions options = new(1);

            QuadTree q = new(bbox, options);

            Assert.AreEqual(bbox, q.BoundingBox);
            Assert.AreEqual(q.Root.BoundingBox, q.BoundingBox);
            Assert.AreEqual(Vector3.Zero, q.Root.Center);

            var children = q.Root.GetChildren();

            Assert.AreEqual(ContainmentType.Contains, bbox.Contains(children[0].BoundingBox));
            Assert.AreEqual(ContainmentType.Contains, bbox.Contains(children[1].BoundingBox));
            Assert.AreEqual(ContainmentType.Contains, bbox.Contains(children[2].BoundingBox));
            Assert.AreEqual(ContainmentType.Contains, bbox.Contains(children[3].BoundingBox));

            Assert.AreNotEqual(ContainmentType.Contains, children[0].BoundingBox.Contains(children[1].BoundingBox));
            Assert.AreNotEqual(ContainmentType.Contains, children[0].BoundingBox.Contains(children[2].BoundingBox));
            Assert.AreNotEqual(ContainmentType.Contains, children[0].BoundingBox.Contains(children[3].BoundingBox));

            Assert.AreEqual(topLeft, q.Root.TopLeftChild.BoundingBox.Center);
            Assert.AreEqual(topRight, q.Root.TopRightChild.BoundingBox.Center);
            Assert.AreEqual(bottomLeft, q.Root.BottomLeftChild.BoundingBox.Center);
            Assert.AreEqual(bottomRight, q.Root.BottomRightChild.BoundingBox.Center);
        }

        [TestMethod]
        public void TestNeighbors()
        {
            Vector3 min = Vector3.One * -10f;
            Vector3 max = Vector3.One * +10f;
            BoundingBox bbox = new(min, max);
            QuadTreeOptions options = new(1);

            QuadTree q = new(bbox, options);

            Assert.IsNull(q.Root.TopLeftChild.LeftNeighbor);
            Assert.IsNull(q.Root.TopLeftChild.TopLeftNeighbor);
            Assert.IsNull(q.Root.TopLeftChild.TopNeighbor);
            Assert.IsNull(q.Root.TopLeftChild.TopRightNeighbor);
            Assert.AreEqual(q.Root.TopLeftChild.RightNeighbor, q.Root.TopRightChild);
            Assert.AreEqual(q.Root.TopLeftChild.BottomRightNeighbor, q.Root.BottomRightChild);
            Assert.AreEqual(q.Root.TopLeftChild.BottomNeighbor, q.Root.BottomLeftChild);
            Assert.IsNull(q.Root.TopLeftChild.BottomLeftNeighbor);

            Assert.AreEqual(q.Root.TopRightChild.LeftNeighbor, q.Root.TopLeftChild);
            Assert.IsNull(q.Root.TopRightChild.TopLeftNeighbor);
            Assert.IsNull(q.Root.TopRightChild.TopNeighbor);
            Assert.IsNull(q.Root.TopRightChild.TopRightNeighbor);
            Assert.IsNull(q.Root.TopRightChild.RightNeighbor);
            Assert.IsNull(q.Root.TopRightChild.BottomRightNeighbor);
            Assert.AreEqual(q.Root.TopRightChild.BottomNeighbor, q.Root.BottomRightChild);
            Assert.AreEqual(q.Root.TopRightChild.BottomLeftNeighbor, q.Root.BottomLeftChild);

            Assert.IsNull(q.Root.BottomLeftChild.LeftNeighbor);
            Assert.IsNull(q.Root.BottomLeftChild.TopLeftNeighbor);
            Assert.AreEqual(q.Root.BottomLeftChild.TopNeighbor, q.Root.TopLeftChild);
            Assert.AreEqual(q.Root.BottomLeftChild.TopRightNeighbor, q.Root.TopRightChild);
            Assert.AreEqual(q.Root.BottomLeftChild.RightNeighbor, q.Root.BottomRightChild);
            Assert.IsNull(q.Root.BottomLeftChild.BottomRightNeighbor);
            Assert.IsNull(q.Root.BottomLeftChild.BottomNeighbor);
            Assert.IsNull(q.Root.BottomLeftChild.BottomLeftNeighbor);

            Assert.AreEqual(q.Root.BottomRightChild.LeftNeighbor, q.Root.BottomLeftChild);
            Assert.AreEqual(q.Root.BottomRightChild.TopLeftNeighbor, q.Root.TopLeftChild);
            Assert.AreEqual(q.Root.BottomRightChild.TopNeighbor, q.Root.TopRightChild);
            Assert.IsNull(q.Root.BottomRightChild.TopRightNeighbor);
            Assert.IsNull(q.Root.BottomRightChild.RightNeighbor);
            Assert.IsNull(q.Root.BottomRightChild.BottomRightNeighbor);
            Assert.IsNull(q.Root.BottomRightChild.BottomNeighbor);
            Assert.IsNull(q.Root.BottomRightChild.BottomLeftNeighbor);
        }

        [TestMethod]
        public void TestGetBoundingBoxes()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(2);

            QuadTree q = new(bbox, options);
            var boxes = q.GetBoundingBoxes();
            Assert.HasCount(16, boxes);

            boxes = q.GetBoundingBoxes(1);
            Assert.HasCount(4, boxes);

            boxes = q.GetBoundingBoxes(2);
            Assert.HasCount(16, boxes);

            boxes = q.GetBoundingBoxes(-1);
            Assert.IsEmpty(boxes);
        }

        [TestMethod]
        public void TestLeafNodes()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(2);

            QuadTree q = new(bbox, options);
            var nodes = q.GetLeafNodes().ToArray();
            Assert.HasCount(16, nodes);

            QuadTreeNode[] lNodes =
            [
                .. q.Root.GetChildren()[0].GetChildren(),
                .. q.Root.GetChildren()[1].GetChildren(),
                .. q.Root.GetChildren()[2].GetChildren(),
                .. q.Root.GetChildren()[3].GetChildren()
            ];

            Assert.AreSequenceEqual(lNodes, nodes, SequenceOrder.InAnyOrder);
        }

        [TestMethod]
        public void TestTraversePosition()
        {
            Vector3 min = Vector3.One * -10f;
            Vector3 max = Vector3.One * +10f;
            BoundingBox bbox = new(min, max);
            QuadTreeOptions options = new(1);

            QuadTree q = new(bbox, options);
            var cn = q.FindClosestNode(Vector3.Zero);
            Assert.AreEqual(cn, q.Root.TopLeftChild);
            Assert.IsTrue(cn.IsLeaf);

            cn = q.FindClosestNode(new(-1, 0, -1));
            Assert.AreEqual(cn, q.Root.TopLeftChild);
            Assert.IsTrue(cn.IsLeaf);
            cn = q.FindClosestNode(new(-10, 0, -10));
            Assert.AreEqual(cn, q.Root.TopLeftChild);
            Assert.IsTrue(cn.IsLeaf);
            cn = q.FindClosestNode(new(-100, 0, -100));
            Assert.AreEqual(cn, q.Root.TopLeftChild);
            Assert.IsTrue(cn.IsLeaf);

            cn = q.FindClosestNode(new(-1, 0, 1));
            Assert.AreEqual(cn, q.Root.TopRightChild);
            Assert.IsTrue(cn.IsLeaf);
            cn = q.FindClosestNode(new(-10, 0, 10));
            Assert.AreEqual(cn, q.Root.TopRightChild);
            Assert.IsTrue(cn.IsLeaf);
            cn = q.FindClosestNode(new(-100, 0, 100));
            Assert.AreEqual(cn, q.Root.TopRightChild);
            Assert.IsTrue(cn.IsLeaf);

            cn = q.FindClosestNode(new(1, 0, -1));
            Assert.AreEqual(cn, q.Root.BottomLeftChild);
            Assert.IsTrue(cn.IsLeaf);
            cn = q.FindClosestNode(new(10, 0, -10));
            Assert.AreEqual(cn, q.Root.BottomLeftChild);
            Assert.IsTrue(cn.IsLeaf);
            cn = q.FindClosestNode(new(100, 0, -100));
            Assert.AreEqual(cn, q.Root.BottomLeftChild);
            Assert.IsTrue(cn.IsLeaf);

            cn = q.FindClosestNode(new(1, 0, 1));
            Assert.AreEqual(cn, q.Root.BottomRightChild);
            Assert.IsTrue(cn.IsLeaf);
            cn = q.FindClosestNode(new(10, 0, 10));
            Assert.AreEqual(cn, q.Root.BottomRightChild);
            Assert.IsTrue(cn.IsLeaf);
            cn = q.FindClosestNode(new(100, 0, 100));
            Assert.AreEqual(cn, q.Root.BottomRightChild);
            Assert.IsTrue(cn.IsLeaf);
        }

        [TestMethod]
        public void TestTraverseVolume()
        {
            Vector3 min = Vector3.One * -10f;
            Vector3 max = Vector3.One * +10f;
            BoundingBox bbox = new(min, max);
            QuadTreeOptions options = new(1);

            QuadTree q = new(bbox, options);

            IntersectionVolumeAxisAlignedBox volume = new BoundingBox(Vector3.One * -100, Vector3.One * -90);
            var ln = q.FindNodesInVolume(volume);
            Assert.AreSequenceEqual([], ln.ToArray(), SequenceOrder.InAnyOrder);

            volume = new BoundingBox(new(-5, -5, -5), new(-1, 5, -1));
            ln = q.FindNodesInVolume(volume);
            Assert.AreSequenceEqual([q.Root.TopLeftChild], [.. ln], SequenceOrder.InAnyOrder);

            volume = new BoundingBox(new(1, -5, -5), new(5, 5, -1));
            ln = q.FindNodesInVolume(volume);
            Assert.AreSequenceEqual([q.Root.BottomLeftChild], [.. ln], SequenceOrder.InAnyOrder);

            volume = new BoundingBox(new(-5, -5, 1), new(-1, 5, 5));
            ln = q.FindNodesInVolume(volume);
            Assert.AreSequenceEqual([q.Root.TopRightChild], [.. ln], SequenceOrder.InAnyOrder);

            volume = new BoundingBox(new(1, -5, 1), new(5, 5, 5));
            ln = q.FindNodesInVolume(volume);
            Assert.AreSequenceEqual([q.Root.BottomRightChild], [.. ln], SequenceOrder.InAnyOrder);

            volume = new BoundingBox(new(-5, -5, -5), new(5, 5, 5));
            ln = q.FindNodesInVolume(volume);
            Assert.AreSequenceEqual([.. q.GetLeafNodes()], [.. ln], SequenceOrder.InAnyOrder);
        }

        [TestMethod]
        public void TestToString()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(2);

            QuadTree q = new(bbox, options);

            Assert.AreEqual("QuadTree Levels 3", q.ToString());

            Assert.AreEqual("QuadTreeNode -1; Depth 0; Children 4", q.Root.ToString());
            Assert.AreEqual("QuadTreeNode -1; Depth 1; Children 4", q.Root.TopLeftChild.ToString());
            Assert.AreEqual("QuadTreeNode 0; Depth 2", q.Root.TopLeftChild.TopLeftChild.ToString());
        }

        [TestMethod]
        public void TestToStringEmpty()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(2);

            QuadTree q = new(bbox, options);

            typeof(QuadTree).GetProperty(nameof(QuadTree.Root))!
                .GetSetMethod(true)!
                .Invoke(q, [null]);

            Assert.AreEqual("QuadTree Empty", q.ToString());
        }

        [TestMethod]
        public void TestCreatePartitionsBeyondMaxDepth()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(1);
            int nodeCount = 0;

            QuadTreeNode node = QuadTreeNode.CreatePartitions(null, bbox, options, 2, ref nodeCount);

            Assert.IsNull(node);
            Assert.AreEqual(0, nodeCount);
        }

        [TestMethod]
        public void TestConnectNodesNull()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(1);

            QuadTree q = new(bbox, options);

            MethodInfo connectNodes = typeof(QuadTreeNode)
                .GetMethod("ConnectNodes", BindingFlags.NonPublic | BindingFlags.Static)!;

            connectNodes.Invoke(null, [null]);

            Assert.IsNull(q.Root.TopNeighbor);
            Assert.IsNull(q.Root.BottomNeighbor);
            Assert.IsNull(q.Root.LeftNeighbor);
            Assert.IsNull(q.Root.RightNeighbor);
        }

        [TestMethod]
        public void TestFindClosestNodeInSeparationGap()
        {
            Vector3 min = Vector3.One * -10f;
            Vector3 max = Vector3.One * +10f;
            BoundingBox bbox = new(min, max);
            QuadTreeOptions options = new(1, true, 1.0f);

            QuadTree q = new(bbox, options);

            // Center position falls into the separation gap, so no node contains it
            QuadTreeNode cn = q.FindClosestNode(Vector3.Zero);

            Assert.IsNotNull(cn);
            Assert.IsTrue(cn.IsLeaf);
            Assert.AreEqual(q.Root.TopLeftChild, cn);
        }
    }
}
