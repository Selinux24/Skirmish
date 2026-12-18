using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Collections;
using Engine.Collections.Generic;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the terrain grid node
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class TerrainGridNodeTests
    {
        /// <summary>
        /// Builds a quad tree deep enough to expose nodes with neighbors in every direction
        /// </summary>
        static QuadTree<VertexData> CreateTree()
        {
            var bbox = new BoundingBox(new Vector3(-10f, -10f, -10f), new Vector3(10f, 10f, 10f));
            var boxes = bbox.SubdivideQuadtree().ToArray();

            var items = boxes
                .Select((box, index) => (box, new VertexData { Position = box.Center + new Vector3(index, 0f, 0f) }))
                .ToArray();

            return new QuadTree<VertexData>(bbox, items, new QuadTreeOptions(2, false, 0f));
        }

        /// <summary>
        /// Collects every node of the tree, including the root
        /// </summary>
        static IEnumerable<QuadTreeNode<VertexData>> Traverse(QuadTreeNode<VertexData> node)
        {
            yield return node;

            foreach (var child in node.GetChildren())
            {
                foreach (var descendant in Traverse(child))
                {
                    yield return descendant;
                }
            }
        }

        /// <summary>
        /// Finds the first node exposing a non-null neighbor for the given selector
        /// </summary>
        static (QuadTreeNode<VertexData> Source, QuadTreeNode<VertexData> Neighbor) FindNodeWithNeighbor(
            QuadTree<VertexData> tree,
            string direction,
            Func<QuadTreeNode<VertexData>, QuadTreeNode<VertexData>> selector)
        {
            foreach (var node in Traverse(tree.Root))
            {
                var neighbor = selector(node);
                if (neighbor != null)
                {
                    return (node, neighbor);
                }
            }

            Assert.Fail($"The tree must contain a node with a '{direction}' neighbor");

            return (null, null);
        }

        /// <summary>
        /// Creates the vertex buffer descriptor dictionary for every node of the tree
        /// </summary>
        static Dictionary<int, BufferDescriptor> CreateVertexBuffers(QuadTree<VertexData> tree)
        {
            var result = new Dictionary<int, BufferDescriptor>();

            foreach (var node in Traverse(tree.Root))
            {
                // Interior nodes share the same identifier, so the indexer replaces a linear insert
                result[node.Id] = new BufferDescriptor { Id = $"vb-{node.Id}" };
            }

            return result;
        }

        /// <summary>
        /// Creates the index buffer descriptor dictionary for the given level of detail and shape
        /// </summary>
        static Dictionary<TerrainGridShapeId, BufferDescriptor> CreateIndexBuffer(LevelOfDetail lod, IndexBufferShapes shape, string id)
        {
            return new Dictionary<TerrainGridShapeId, BufferDescriptor>
            {
                [new TerrainGridShapeId() { LevelOfDetail = lod, Shape = shape }] = new BufferDescriptor { Id = id },
            };
        }

        /// <summary>
        /// A fresh node must start without any assigned buffer
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldStartEmpty()
        {
            // Act
            var node = new TerrainGridNode();

            // Assert
            Assert.AreEqual(LevelOfDetail.None, node.LevelOfDetail, "The level of detail must default to none");
            Assert.AreEqual(IndexBufferShapes.Full, node.Shape, "The shape must default to the full shape");
            Assert.IsNull(node.Node, "The quad tree node must default to null");
            Assert.IsNull(node.VBDesc, "The vertex buffer descriptor must default to null");
            Assert.IsNull(node.IBDesc, "The index buffer descriptor must default to null");
        }

        /// <summary>
        /// Setting the full direction must keep the node itself and assign both buffers
        /// </summary>
        [TestMethod()]
        public void Set_ShouldAssignNodeAndBuffers_WhenDirectionIsFull()
        {
            // Arrange
            var tree = CreateTree();
            var vertexBuffers = CreateVertexBuffers(tree);
            var indexBuffers = CreateIndexBuffer(LevelOfDetail.High, IndexBufferShapes.Full, "ib-high-full");
            var target = tree.Root.TopLeftChild;
            var node = new TerrainGridNode();

            // Act
            node.Set(LevelOfDetail.High, IndexBufferShapes.Full, IndexBufferShapes.Full, target, vertexBuffers, indexBuffers);

            // Assert
            Assert.AreEqual(target, node.Node, "The full direction must resolve to the node itself");
            Assert.AreEqual(LevelOfDetail.High, node.LevelOfDetail, "The level of detail must be stored");
            Assert.AreEqual(IndexBufferShapes.Full, node.Shape, "The shape must be stored");
            Assert.AreEqual(vertexBuffers[target.Id], node.VBDesc, "The vertex buffer must be taken from the node identifier");
            Assert.AreEqual(indexBuffers[new TerrainGridShapeId() { LevelOfDetail = LevelOfDetail.High, Shape = IndexBufferShapes.Full }], node.IBDesc,
                "The index buffer must be taken from the level of detail and the shape");
        }

        /// <summary>
        /// Every direction must resolve to the matching neighbor of the source node
        /// </summary>
        [TestMethod()]
        public void Set_ShouldResolveNeighbor_ForEachDirection()
        {
            // Arrange
            var tree = CreateTree();
            var vertexBuffers = CreateVertexBuffers(tree);
            var indexBuffers = CreateIndexBuffer(LevelOfDetail.Medium, IndexBufferShapes.SideTop, "ib-medium-side-top");

            var directions = new (IndexBufferShapes Direction, Func<QuadTreeNode<VertexData>, QuadTreeNode<VertexData>> Selector)[]
            {
                (IndexBufferShapes.SideTop, n => n.TopNeighbor),
                (IndexBufferShapes.SideBottom, n => n.BottomNeighbor),
                (IndexBufferShapes.SideLeft, n => n.LeftNeighbor),
                (IndexBufferShapes.SideRight, n => n.RightNeighbor),
                (IndexBufferShapes.CornerTopLeft, n => n.TopLeftNeighbor),
                (IndexBufferShapes.CornerTopRight, n => n.TopRightNeighbor),
                (IndexBufferShapes.CornerBottomLeft, n => n.BottomLeftNeighbor),
                (IndexBufferShapes.CornerBottomRight, n => n.BottomRightNeighbor),
            };

            foreach (var (direction, selector) in directions)
            {
                var (source, expected) = FindNodeWithNeighbor(tree, direction.ToString(), selector);

                // Act
                var node = new TerrainGridNode();
                node.Set(LevelOfDetail.Medium, IndexBufferShapes.SideTop, direction, source, vertexBuffers, indexBuffers);

                // Assert
                Assert.AreEqual(expected, node.Node, $"The {direction} direction must resolve to its neighbor");
                Assert.AreEqual(vertexBuffers[expected.Id], node.VBDesc, $"The {direction} direction must use the neighbor vertex buffer");
            }
        }

        /// <summary>
        /// A direction without a matching neighbor must leave the node untouched
        /// </summary>
        [TestMethod()]
        public void Set_ShouldKeepNodeNull_WhenNeighborIsMissing()
        {
            // Arrange
            var tree = CreateTree();
            var vertexBuffers = CreateVertexBuffers(tree);
            var indexBuffers = CreateIndexBuffer(LevelOfDetail.Low, IndexBufferShapes.Full, "ib-low-full");
            var node = new TerrainGridNode();

            // The root has no neighbor above it
            Assert.IsNull(tree.Root.TopNeighbor, "The root must have no top neighbor");

            // Act
            node.Set(LevelOfDetail.Low, IndexBufferShapes.Full, IndexBufferShapes.SideTop, tree.Root, vertexBuffers, indexBuffers);

            // Assert
            Assert.IsNull(node.Node, "A missing neighbor must leave the node null");
            Assert.IsNull(node.VBDesc, "A missing neighbor must not assign a vertex buffer");
            Assert.AreEqual(LevelOfDetail.Low, node.LevelOfDetail, "The level of detail must still be stored");
            Assert.IsNotNull(node.IBDesc, "The index buffer must still be assigned");
        }

        /// <summary>
        /// An unknown direction must be treated as a missing neighbor
        /// </summary>
        [TestMethod()]
        public void Set_ShouldKeepNodeNull_WhenDirectionIsUnknown()
        {
            // Arrange
            var tree = CreateTree();
            var vertexBuffers = CreateVertexBuffers(tree);
            var indexBuffers = CreateIndexBuffer(LevelOfDetail.Minimum, IndexBufferShapes.None, "ib-minimum-none");
            var node = new TerrainGridNode();

            // Act
            node.Set(LevelOfDetail.Minimum, IndexBufferShapes.None, IndexBufferShapes.None, tree.Root, vertexBuffers, indexBuffers);

            // Assert
            Assert.IsNull(node.Node, "An unknown direction must not resolve to any node");
            Assert.IsNull(node.VBDesc, "An unknown direction must not assign a vertex buffer");
            Assert.AreEqual(LevelOfDetail.Minimum, node.LevelOfDetail, "The level of detail must be stored");
            Assert.AreEqual(IndexBufferShapes.None, node.Shape, "The requested shape must be stored");
            Assert.AreEqual(indexBuffers[new TerrainGridShapeId() { LevelOfDetail = LevelOfDetail.Minimum, Shape = IndexBufferShapes.None }], node.IBDesc,
                "The index buffer must match the requested level of detail and shape");
        }

        /// <summary>
        /// Changing the level of detail or the shape must refresh the index buffer only
        /// </summary>
        [TestMethod()]
        public void Set_ShouldRefreshIndexBuffer_WhenLevelOfDetailOrShapeChanges()
        {
            // Arrange
            var tree = CreateTree();
            var vertexBuffers = CreateVertexBuffers(tree);
            var target = tree.Root.TopLeftChild;
            var node = new TerrainGridNode();

            node.Set(LevelOfDetail.High, IndexBufferShapes.Full, IndexBufferShapes.Full, target, vertexBuffers,
                CreateIndexBuffer(LevelOfDetail.High, IndexBufferShapes.Full, "ib-high-full"));

            var vertexBefore = node.VBDesc;

            // Act: change the level of detail only
            node.Set(LevelOfDetail.Medium, IndexBufferShapes.Full, IndexBufferShapes.Full, target, vertexBuffers,
                CreateIndexBuffer(LevelOfDetail.Medium, IndexBufferShapes.Full, "ib-medium-full"));

            var indexAfterLevelChange = node.IBDesc;

            // Act: change the shape only
            node.Set(LevelOfDetail.Medium, IndexBufferShapes.CornerBottomRight, IndexBufferShapes.Full, target, vertexBuffers,
                CreateIndexBuffer(LevelOfDetail.Medium, IndexBufferShapes.CornerBottomRight, "ib-medium-corner"));

            // Assert
            Assert.AreEqual(LevelOfDetail.Medium, node.LevelOfDetail, "The new level of detail must be stored");
            Assert.AreEqual(IndexBufferShapes.CornerBottomRight, node.Shape, "The new shape must be stored");
            Assert.AreEqual("ib-medium-full", indexAfterLevelChange.Id, "The level of detail change must resolve to its own index buffer");
            Assert.AreEqual("ib-medium-corner", node.IBDesc.Id, "The shape change must resolve to its own index buffer");
            Assert.AreEqual(vertexBefore, node.VBDesc, "The vertex buffer must not change while the node stays the same");
            Assert.AreEqual(target, node.Node, "The node must stay the same");
        }

        /// <summary>
        /// Repeating the same assignment must not replace the already assigned buffers
        /// </summary>
        [TestMethod()]
        public void Set_ShouldKeepBuffers_WhenNothingChanges()
        {
            // Arrange
            var tree = CreateTree();
            var vertexBuffers = CreateVertexBuffers(tree);
            var target = tree.Root.TopLeftChild;
            var node = new TerrainGridNode();

            node.Set(LevelOfDetail.High, IndexBufferShapes.Full, IndexBufferShapes.Full, target, vertexBuffers,
                CreateIndexBuffer(LevelOfDetail.High, IndexBufferShapes.Full, "ib-high-full"));

            var vertexBefore = node.VBDesc;
            var indexBefore = node.IBDesc;

            // Dictionaries holding different descriptors must be ignored
            var otherVertexBuffers = new Dictionary<int, BufferDescriptor> { [target.Id] = new BufferDescriptor { Id = "vb-other" } };
            var otherIndexBuffers = CreateIndexBuffer(LevelOfDetail.High, IndexBufferShapes.Full, "ib-other");

            // Act
            node.Set(LevelOfDetail.High, IndexBufferShapes.Full, IndexBufferShapes.Full, target, otherVertexBuffers, otherIndexBuffers);

            // Assert
            Assert.AreEqual(vertexBefore, node.VBDesc, "The vertex buffer must not be reassigned");
            Assert.AreEqual(indexBefore, node.IBDesc, "The index buffer must not be reassigned");
            Assert.AreNotEqual("vb-other", node.VBDesc.Id, "The original vertex buffer must be kept");
            Assert.AreNotEqual("ib-other", node.IBDesc.Id, "The original index buffer must be kept");
        }
    }
}