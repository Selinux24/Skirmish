using Engine;
using Engine.BuiltIn.Components.Foliage;
using Engine.Collections;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests.BuiltIn.Components.Foliage
{
    /// <summary>
    /// Tests for the foliage patch
    /// </summary>
    /// <remarks>
    /// The patch population needs terrain picking, so these tests cover the construction, the
    /// empty data accessors, the buffer attachment and the summary string.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FoliagePatchTests
    {
        static Game game;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the buffer manager used by the foliage buffer, so it is built once per class and reused
            game ??= new Game("Foliage patch unit testing game");
        }

        /// <summary>
        /// A new patch must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange
            var node = new QuadTreeNode(null);

            // Act
            var patch = new FoliagePatch(node);

            // Assert
            Assert.IsGreaterThan(0, patch.Id, "The patch id must be positive");
            Assert.AreSame(node, patch.Node, "The node must be the one given to the constructor");
            Assert.AreEqual(-1, patch.Channel, "The channel must default to minus one");
            Assert.IsFalse(patch.Planted, "A new patch is not planted");
            Assert.IsFalse(patch.Planting, "A new patch is not planting");
            Assert.IsFalse(patch.HasData, "A new patch has no data");
            Assert.IsNull(patch.Buffer, "A new patch has no buffer");
            Assert.IsFalse(patch.ReadyForDrawing, "A new patch is not ready for drawing");
        }

        /// <summary>
        /// Every patch must receive a unique id
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldAssignUniqueIds()
        {
            // Act
            var first = new FoliagePatch(new QuadTreeNode(null));
            var second = new FoliagePatch(new QuadTreeNode(null));

            // Assert
            Assert.AreNotEqual(first.Id, second.Id, "Each patch must own a unique id");
        }

        /// <summary>
        /// A missing node must be rejected
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldThrowWithoutNode()
        {
            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new FoliagePatch(null), "A missing node must be rejected");
        }

        /// <summary>
        /// The data accessor must return an empty array without planted data
        /// </summary>
        [TestMethod()]
        public void GetData_ShouldBeEmptyWithoutData()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));

            // Act
            var data = patch.GetData();

            // Assert
            Assert.IsEmpty(data, "A patch without planting must return no data");
        }

        /// <summary>
        /// Sorting must be safe without planted data
        /// </summary>
        [TestMethod()]
        public void SortData_ShouldBeSafeWithoutData()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));

            // Act && Assert
            patch.SortData(Vector3.Zero, false);
            patch.SortData(Vector3.Zero, true);
            Assert.IsFalse(patch.HasData, "Sorting must not invent data");
        }

        /// <summary>
        /// Writing without a buffer must report success
        /// </summary>
        [TestMethod()]
        public void WriteData_ShouldSucceedWithoutBuffer()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));

            // Act
            var written = patch.WriteData(game.Graphics.ImmediateContext);

            // Assert
            Assert.IsTrue(written, "A patch without buffer reports success");
        }

        /// <summary>
        /// Attaching a buffer must clear it and skip the empty writes
        /// </summary>
        [TestMethod()]
        public void SetBuffer_ShouldClearAndSkipEmptyWrites()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));
            var buffer = new FoliageBuffer(game, "FoliagePatchTests buffer");

            try
            {
                // Act
                patch.SetBuffer(buffer);
                var written = patch.WriteData(game.Graphics.ImmediateContext);

                // Assert
                Assert.AreSame(buffer, patch.Buffer, "The buffer must round trip");
                Assert.IsFalse(buffer.Ready, "A fresh buffer is not ready until the data is written");
                Assert.IsTrue(written, "An empty write must report success");
                Assert.IsFalse(patch.ReadyForDrawing, "An unplanted patch is not ready for drawing");
            }
            finally
            {
                buffer.Dispose();
            }
        }

        /// <summary>
        /// The summary string must expose the patch state
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldSummarizeTheState()
        {
            // Arrange
            var patch = new FoliagePatch(new QuadTreeNode(null));

            // Act
            var summary = patch.ToString();

            // Assert
            Assert.Contains("Channel_-1", summary, "The summary must expose the channel");
            Assert.Contains("Planted: False", summary, "The summary must expose the planted flag");
            Assert.Contains("HasData: False", summary, "The summary must expose the data flag");
        }
    }
}