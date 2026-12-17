using Engine.Collections;
using Engine.Collections.Generic;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;

namespace EngineTests.Collections.Generic
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class PickingQuadTreeTests
    {
        public TestContext TestContext { get; set; }

        static Triangle[] mesh;

        static Triangle t0;
        static PickingRay t0PickingRay;
        static Vector3 t0PickingPoint;
        static float t0PickingDistance;

        static PickingRay t1PickingRay;
        static Triangle t10;
        static Triangle t11;
        static Vector3 t1PickingPoint0;
        static Vector3 t1PickingPoint1;
        static float t1PickingDistance0;
        static float t1PickingDistance1;

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            var geom = GeometryUtil.CreateXZPlane(5, 5, 0);
            var tris = GeometryUtil.ComputeTriangleList(geom.Vertices, geom.Indices).ToArray();
            tris = Triangle.Transform(tris, Matrix4x4.Translation(-7.5f, 0, -7.5f));

            mesh =
            [
                .. Triangle.Transform(tris, Matrix4x4.Translation(0,10,0)),
                .. Triangle.Transform(tris, Matrix4x4.Translation(0,10,5)),
                .. Triangle.Transform(tris, Matrix4x4.Translation(5,10,0)),
                .. Triangle.Transform(tris, Matrix4x4.Translation(5,10,5)),

                .. Triangle.Transform(tris, Matrix4x4.Translation(10,5,0)),
                .. Triangle.Transform(tris, Matrix4x4.Translation(10,5,5)),
                .. Triangle.Transform(tris, Matrix4x4.Translation(15,5,0)),
                .. Triangle.Transform(tris, Matrix4x4.Translation(15,5,5)),

                .. Triangle.Transform(tris, Matrix4x4.Translation(0,-5,10)),
                .. Triangle.Transform(tris, Matrix4x4.Translation(0,-5,15)),
                .. Triangle.Transform(tris, Matrix4x4.Translation(5,-5,10)),
                .. Triangle.Transform(tris, Matrix4x4.Translation(5,-5,15)),

                .. Triangle.Transform(tris, Matrix4x4.Translation(10,-10,10)),
                .. Triangle.Transform(tris, Matrix4x4.Translation(10,-10,15)),
                .. Triangle.Transform(tris, Matrix4x4.Translation(15,-10,10)),
                .. Triangle.Transform(tris, Matrix4x4.Translation(15,-10,15)),
            ];

            t0 = mesh[0];
            t0PickingPoint = t0.GetCenter();
            t0PickingDistance = 10f;
            var r0Start = t0PickingPoint + new Vector3(0, t0PickingDistance, 0);
            t0PickingRay = new PickingRay(r0Start, Vector3.Down);

            t10 = mesh[0];
            t11 = mesh[31];
            t1PickingPoint0 = t10.GetCenter();
            t1PickingPoint1 = t11.GetCenter();
            t1PickingDistance0 = 10f;
            t1PickingDistance1 = t1PickingDistance0 + Vector3.Distance(t1PickingPoint0, t1PickingPoint1);
            var r1Dir = Vector3.Normalize(t1PickingPoint1 - t1PickingPoint0);
            var r1Start = t1PickingPoint0 - (r1Dir * t1PickingDistance0);
            t1PickingRay = new PickingRay(r1Start, r1Dir);
        }

        [TestMethod]
        public void TestConstructor()
        {
            QuadTreeOptions options = new(1);
            PickingQuadTree<Triangle> q = new([], options);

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
            QuadTreeOptions options = new(2);
            PickingQuadTree<Triangle> q = new([], options);
            Assert.IsNull(q.Root.Parent);

            var children = q.Root.GetChildren().ToArray();
            Assert.AreEqual(q.Root, children[0].Parent);
            Assert.AreEqual(q.Root, children[1].Parent);
            Assert.AreEqual(q.Root, children[2].Parent);
            Assert.AreEqual(q.Root, children[3].Parent);

            var children0 = children[0].GetChildren().ToArray();
            Assert.AreEqual(children[0], children0[0].Parent);
            Assert.AreEqual(children[0], children0[1].Parent);
            Assert.AreEqual(children[0], children0[2].Parent);
            Assert.AreEqual(children[0], children0[3].Parent);

            var children1 = children[1].GetChildren().ToArray();
            Assert.AreEqual(children[1], children1[0].Parent);
            Assert.AreEqual(children[1], children1[1].Parent);
            Assert.AreEqual(children[1], children1[2].Parent);
            Assert.AreEqual(children[1], children1[3].Parent);

            var children2 = children[2].GetChildren().ToArray();
            Assert.AreEqual(children[2], children2[0].Parent);
            Assert.AreEqual(children[2], children2[1].Parent);
            Assert.AreEqual(children[2], children2[2].Parent);
            Assert.AreEqual(children[2], children2[3].Parent);

            var children3 = children[3].GetChildren().ToArray();
            Assert.AreEqual(children[3], children3[0].Parent);
            Assert.AreEqual(children[3], children3[1].Parent);
            Assert.AreEqual(children[3], children3[2].Parent);
            Assert.AreEqual(children[3], children3[3].Parent);
        }

        [TestMethod]
        public void TestLeaf()
        {
            QuadTreeOptions options = new(2);
            PickingQuadTree<Triangle> q = new([], options);
            Assert.IsFalse(q.Root.IsLeaf);

            var children = q.Root.GetChildren().ToArray();
            Assert.IsFalse(children[0].IsLeaf);
            Assert.IsFalse(children[1].IsLeaf);
            Assert.IsFalse(children[2].IsLeaf);
            Assert.IsFalse(children[3].IsLeaf);

            var children0 = children[0].GetChildren().ToArray();
            Assert.IsTrue(children0[0].IsLeaf);
            Assert.IsTrue(children0[1].IsLeaf);
            Assert.IsTrue(children0[2].IsLeaf);
            Assert.IsTrue(children0[3].IsLeaf);

            var children1 = children[1].GetChildren().ToArray();
            Assert.IsTrue(children1[0].IsLeaf);
            Assert.IsTrue(children1[1].IsLeaf);
            Assert.IsTrue(children1[2].IsLeaf);
            Assert.IsTrue(children1[3].IsLeaf);

            var children2 = children[2].GetChildren().ToArray();
            Assert.IsTrue(children2[0].IsLeaf);
            Assert.IsTrue(children2[1].IsLeaf);
            Assert.IsTrue(children2[2].IsLeaf);
            Assert.IsTrue(children2[3].IsLeaf);

            var children3 = children[3].GetChildren().ToArray();
            Assert.IsTrue(children3[0].IsLeaf);
            Assert.IsTrue(children3[1].IsLeaf);
            Assert.IsTrue(children3[2].IsLeaf);
            Assert.IsTrue(children3[3].IsLeaf);
        }

        [TestMethod]
        public void TestIds()
        {
            QuadTreeOptions options = new(2);
            PickingQuadTree<Triangle> q = new([], options);
            Assert.AreEqual(-1, q.Root.Id);

            var children = q.Root.GetChildren().ToArray();
            Assert.AreEqual(-1, children[0].Id);
            Assert.AreEqual(-1, children[1].Id);
            Assert.AreEqual(-1, children[2].Id);
            Assert.AreEqual(-1, children[3].Id);

            var children0 = children[0].GetChildren().ToArray();
            Assert.AreEqual(0, children0[0].Id);
            Assert.AreEqual(1, children0[1].Id);
            Assert.AreEqual(2, children0[2].Id);
            Assert.AreEqual(3, children0[3].Id);

            var children1 = children[1].GetChildren().ToArray();
            Assert.AreEqual(4, children1[0].Id);
            Assert.AreEqual(5, children1[1].Id);
            Assert.AreEqual(6, children1[2].Id);
            Assert.AreEqual(7, children1[3].Id);

            var children2 = children[2].GetChildren().ToArray();
            Assert.AreEqual(8, children2[0].Id);
            Assert.AreEqual(9, children2[1].Id);
            Assert.AreEqual(10, children2[2].Id);
            Assert.AreEqual(11, children2[3].Id);

            var children3 = children[3].GetChildren().ToArray();
            Assert.AreEqual(12, children3[0].Id);
            Assert.AreEqual(13, children3[1].Id);
            Assert.AreEqual(14, children3[2].Id);
            Assert.AreEqual(15, children3[3].Id);
        }

        [TestMethod]
        public void TestLevels()
        {
            QuadTreeOptions options = new(2);
            PickingQuadTree<Triangle> q = new([], options);
            Assert.AreEqual(0, q.Root.Level);

            var children = q.Root.GetChildren().ToArray();
            Assert.AreEqual(1, children[0].Level);
            Assert.AreEqual(1, children[1].Level);
            Assert.AreEqual(1, children[2].Level);
            Assert.AreEqual(1, children[3].Level);

            var children2 = children[0].GetChildren().ToArray();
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
            BoundingBox bbox = new(min, max);

            Vector3 topLeft = new(-5, 0, -5);
            Vector3 bottomLeft = new(5, 0, -5);
            Vector3 topRight = new(-5, 0, 5);
            Vector3 bottomRight = new(5, 0, 5);

            QuadTreeOptions options = new(1);
            PickingQuadTree<Triangle> q = new(mesh, options);

            Assert.AreEqual(bbox, q.BoundingBox);
            Assert.AreEqual(q.Root.BoundingBox, q.BoundingBox);
            Assert.AreEqual(Vector3.Zero, q.Root.Center);

            var children = q.Root.GetChildren().ToArray();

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
            QuadTreeOptions options = new(1);
            PickingQuadTree<Triangle> q = new([], options);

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
            QuadTreeOptions options = new(2);
            PickingQuadTree<Triangle> q = new([], options);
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
            QuadTreeOptions options = new(2);
            PickingQuadTree<Triangle> q = new([], options);
            var nodes = q.GetLeafNodes().ToArray();
            Assert.HasCount(16, nodes);

            PickingQuadTreeNode<Triangle>[] lNodes =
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
            QuadTreeOptions options = new(1);
            PickingQuadTree<Triangle> q = new(mesh, options);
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
            QuadTreeOptions options = new(1);
            PickingQuadTree<Triangle> q = new(mesh, options);

            IntersectionVolumeAxisAlignedBox volume = new BoundingBox(Vector3.One * -100, Vector3.One * -90);
            var ln = q.FindNodesInVolume(volume);
            Assert.AreSequenceEqual([], [.. ln], SequenceOrder.InAnyOrder);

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
        public void TestItems()
        {
            QuadTreeOptions options = new(1);
            PickingQuadTree<Triangle> q = new(mesh, options);

            var nodes = q.GetLeafNodes().ToArray();
            Assert.HasCount(4, nodes);

            Assert.HasCount(18, nodes[0].GetItems());
            Assert.HasCount(12, nodes[1].GetItems());
            Assert.HasCount(12, nodes[2].GetItems());
            Assert.HasCount(8, nodes[3].GetItems());

            Triangle[] expected0 =
            [
                ..mesh.Take(8),
                ..mesh.Skip(8).Take(4),
                ..mesh.Skip(16).Take(2),
                ..mesh.Skip(20).Take(2),
                ..mesh.Skip(24).Take(2)
            ];
            Triangle[] expected1 =
            [
                ..mesh.Skip(16).Take(8),
                ..mesh.Skip(24).Take(4)
            ];
            Triangle[] expected2 =
            [
                ..mesh.Skip(8).Take(8),
                ..mesh.Skip(24).Take(2),
                ..mesh.Skip(28).Take(2)
            ];
            Triangle[] expected3 =
            [
                ..mesh.Skip(24).Take(8)
            ];

            Assert.AreSequenceEqual(expected0, [.. nodes[0].GetItems()], SequenceOrder.InAnyOrder);
            Assert.AreSequenceEqual(expected1, [.. nodes[1].GetItems()], SequenceOrder.InAnyOrder);
            Assert.AreSequenceEqual(expected2, [.. nodes[2].GetItems()], SequenceOrder.InAnyOrder);
            Assert.AreSequenceEqual(expected3, [.. nodes[3].GetItems()], SequenceOrder.InAnyOrder);
        }

        [TestMethod]
        public void TestPickNearest()
        {
            QuadTreeOptions options = new(1);
            PickingQuadTree<Triangle> q = new(mesh, options);

            //True pick
            bool picked = q.PickNearest(in t0PickingRay, out PickingResult<Triangle> t);
            Assert.IsTrue(picked);
            Assert.AreEqual(t0PickingDistance, t.Distance);
            Assert.AreEqual(t0, t.Primitive);
            Assert.AreEqual(t0PickingPoint, t.Position);

            //Short pick
            t0PickingRay.Length = t0PickingDistance * 0.5f;
            picked = q.PickNearest(in t0PickingRay, out t);
            Assert.IsFalse(picked);
            Assert.AreEqual(float.MaxValue, t.Distance);
        }

        [TestMethod]
        public void TestPickFirst()
        {
            QuadTreeOptions options = new(1);
            PickingQuadTree<Triangle> q = new(mesh, options);

            bool picked = q.PickFirst(in t1PickingRay, out PickingResult<Triangle> t);

            Assert.IsTrue(picked);
            Assert.AreEqual(t1PickingDistance0, t.Distance, 0.0001f);
            Assert.AreEqual(t10, t.Primitive);
            Assert.AreEqual(t1PickingPoint0, t.Position);

            //Short pick
            t1PickingRay.Length = t1PickingDistance0 * 0.5f;
            picked = q.PickFirst(in t1PickingRay, out t);
            Assert.IsFalse(picked);
            Assert.AreEqual(float.MaxValue, t.Distance);
        }

        [TestMethod]
        public void TestPickAll()
        {
            QuadTreeOptions options = new(1);
            PickingQuadTree<Triangle> q = new(mesh, options);

            bool picked = q.PickAll(in t1PickingRay, out PickingResult<Triangle>[] tlist);
            Assert.IsTrue(picked);
            Assert.HasCount(2, tlist);

            var distances = tlist.Select(t => t.Distance);
            var positions = tlist.Select(t => t.Position);

            float[] expectedDistances = [10.000001f, 40.9120636f];
            Vector3[] expectedPositions =
            [
                new( -8.333333f,  10f,       -8.333333f),
                new(  8.333334f, -10f,        8.333334f),
            ];

            Assert.AreSequenceEqual(expectedDistances, distances);
            Assert.AreSequenceEqual(expectedPositions, positions);

            //Short pick
            t1PickingRay.Length = t1PickingDistance0 * 0.5f;
            picked = q.PickAll(in t1PickingRay, out tlist);
            Assert.IsFalse(picked);
            Assert.AreSequenceEqual([], tlist.ToArray(), SequenceOrder.InAnyOrder);

            //Middle pick
            t1PickingRay.Length = t1PickingDistance1 * 0.5f;
            picked = q.PickAll(in t1PickingRay, out tlist);
            Assert.HasCount(1, tlist);
            Assert.IsTrue(picked);

            distances = tlist.Select(t => t.Distance);
            positions = tlist.Select(t => t.Position);

            expectedDistances = [10.000001f];
            expectedPositions =
            [
                new( -8.333333f,  10f,       -8.333333f),
            ];

            Assert.AreSequenceEqual(expectedDistances, distances);
            Assert.AreSequenceEqual(expectedPositions, positions);
        }

        [TestMethod]
        public void TestToString()
        {
            QuadTreeOptions options = new(2);
            PickingQuadTree<Triangle> q = new(mesh, options);

            Assert.AreEqual("PickingQuadTree Levels 3", q.ToString());

            Assert.AreEqual("PickingQuadTreeNode -1; Depth 0; Children 4", q.Root.ToString());
            Assert.AreEqual("PickingQuadTreeNode -1; Depth 1; Children 4", q.Root.TopLeftChild.ToString());

            var leaf = q.Root.TopLeftChild.TopLeftChild;
            Assert.IsTrue(leaf.IsLeaf);
            Assert.AreEqual(0, leaf.Id);
            Assert.AreEqual(2, leaf.Level);
            Assert.AreEqual($"PickingQuadTreeNode 0; Depth 2; Items {leaf.GetItems().Length}", leaf.ToString());
            Assert.IsNotEmpty(leaf.GetItems());
        }

        [TestMethod]
        public void TestToStringEmpty()
        {
            QuadTreeOptions options = new(2);
            PickingQuadTree<Triangle> q = new([], options);

            typeof(PickingQuadTree<Triangle>).GetProperty(nameof(PickingQuadTree<>.Root))
                .GetSetMethod(true)
                .Invoke(q, [null]);

            Assert.AreEqual("PickingQuadTree Empty", q.ToString());
        }

        [TestMethod]
        public void TestPickSeparationGapRay()
        {
            // A ray through the central separation gap intersects the root box
            // but no child box, exercising the empty-contact paths of the helper
            QuadTreeOptions options = new(1, true, 1.0f);
            PickingQuadTree<Triangle> q = new(mesh, options);

            Vector3 center = q.BoundingBox.Center;
            PickingRay ray = new(center + new Vector3(0, 50, 0), Vector3.Down) { Length = 100 };

            bool picked = q.PickNearest(in ray, out PickingResult<Triangle> nearest);
            Assert.IsFalse(picked);
            Assert.AreEqual(float.MaxValue, nearest.Distance);

            picked = q.PickFirst(in ray, out PickingResult<Triangle> first);
            Assert.IsFalse(picked);
            Assert.AreEqual(float.MaxValue, first.Distance);

            picked = q.PickAll(in ray, out PickingResult<Triangle>[] all);
            Assert.IsFalse(picked);
            Assert.IsEmpty(all);
        }

        [TestMethod]
        public void TestCreatePartitionsBeyondMaxDepth()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(1);
            int nodeCount = 0;

            PickingQuadTreeNode<Triangle> node =
                PickingQuadTreeNode<Triangle>.CreatePartitions(null, bbox, [], options, 2, ref nodeCount);

            Assert.IsNull(node);
            Assert.AreEqual(0, nodeCount);
        }

        [TestMethod]
        public void TestConnectNodesNull()
        {
            QuadTreeOptions options = new(1);
            PickingQuadTree<Triangle> q = new(mesh, options);

            MethodInfo connectNodes = typeof(PickingQuadTreeNode<Triangle>)
                .GetMethod("ConnectNodes", BindingFlags.NonPublic | BindingFlags.Static)!;

            connectNodes.Invoke(null, [null]);

            Assert.IsNull(q.Root.TopNeighbor);
            Assert.IsNull(q.Root.BottomNeighbor);
            Assert.IsNull(q.Root.LeftNeighbor);
            Assert.IsNull(q.Root.RightNeighbor);
        }
    }
}
