using Engine;
using Engine.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

namespace EngineTests.Common
{
    /// <summary>
    /// Tests for the scene renderer draw order grouping by layer
    /// </summary>
    /// <remarks>
    /// The scene renderers draw each layer as a group, opaques first and then transparents,
    /// so the grouping helper must keep every component of a layer together and order the
    /// layers ascending, regardless of the blend mode.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class BaseSceneRendererDrawOrderTests
    {
        /// <summary>
        /// The components must be grouped by layer, ordered by layer ascending
        /// </summary>
        [TestMethod()]
        public void GroupComponentsByLayer_ShouldGroupTheComponentsByLayerInAscendingOrder()
        {
            // Arrange
            IDrawable[] components =
            [
                new FakeDrawable("a", 1, BlendModes.Opaque),
                new FakeDrawable("b", 0, BlendModes.Opaque),
                new FakeDrawable("c", 2, BlendModes.Opaque),
                new FakeDrawable("d", 1, BlendModes.Alpha),
                new FakeDrawable("e", 0, BlendModes.Transparent),
            ];

            // Act
            var groups = BaseSceneRenderer.GroupComponentsByLayer(components);

            // Assert
            Assert.HasCount(3, groups, "One group per layer");
            Assert.AreSequenceEqual([0, 1, 2], groups.Select(g => g[0].ProcessingLayer), "The layers must be ordered ascending");
            Assert.AreSequenceEqual(["b", "e"], groups[0].Select(c => c.Id), "Layer 0 must keep both of its components");
            Assert.AreSequenceEqual(["a", "d"], groups[1].Select(c => c.Id), "Layer 1 must keep both of its components");
            Assert.AreSequenceEqual(["c"], groups[2].Select(c => c.Id), "Layer 2 must keep its component");
        }

        /// <summary>
        /// The grouping must not split a layer by blend mode
        /// </summary>
        [TestMethod()]
        public void GroupComponentsByLayer_ShouldKeepOpaqueAndTransparentComponentsInTheSameGroup()
        {
            // Arrange
            IDrawable[] components =
            [
                new FakeDrawable("opaque", 0, BlendModes.Opaque),
                new FakeDrawable("transparent", 0, BlendModes.Transparent),
            ];

            // Act
            var groups = BaseSceneRenderer.GroupComponentsByLayer(components);

            // Assert
            Assert.HasCount(1, groups, "A single layer must produce a single group");
            Assert.HasCount(2, groups[0], "Opaque and transparent components must stay together in the layer group");
        }

        /// <summary>
        /// Null components must be skipped by the grouping
        /// </summary>
        [TestMethod()]
        public void GroupComponentsByLayer_ShouldSkipNullComponents()
        {
            // Arrange
            IDrawable[] components =
            [
                null,
                new FakeDrawable("a", 0, BlendModes.Opaque),
                null,
            ];

            // Act
            var groups = BaseSceneRenderer.GroupComponentsByLayer(components);

            // Assert
            Assert.HasCount(1, groups, "The null components must not produce groups");
            Assert.HasCount(1, groups[0], "Only the real component must be grouped");
            Assert.AreEqual("a", groups[0][0].Id);
        }

        /// <summary>
        /// An empty component list must produce no groups
        /// </summary>
        [TestMethod()]
        public void GroupComponentsByLayer_ShouldReturnNoGroupsWithoutComponents()
        {
            // Act
            var groups = BaseSceneRenderer.GroupComponentsByLayer([]);

            // Assert
            Assert.IsEmpty(groups);
        }
    }
}