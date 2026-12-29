using Engine;
using Engine.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

namespace EngineTests.Common
{
    /// <summary>
    /// Tests for the cached layer grouping used by the scene renderers each frame
    /// </summary>
    /// <remarks>
    /// The cache must return the same grouped result while the stream keeps the same components
    /// and no component requests a reordering, and rebuild as soon as either changes
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class LayerGroupCacheTests
    {
        /// <summary>
        /// Repeated calls with unchanged components must reuse the cached groups
        /// </summary>
        [TestMethod()]
        public void Get_ShouldReuseTheCachedGroupsWhenNothingChanges()
        {
            // Arrange
            var cache = new LayerGroupCache();
            IDrawable[] components =
            [
                new FakeDrawable("a", 0, BlendModes.Opaque),
                new FakeDrawable("b", 1, BlendModes.Opaque),
            ];

            // Act
            var first = cache.Get(components);
            var second = cache.Get(components);

            // Assert
            Assert.IsNotNull(first);
            Assert.AreSame(first, second, "The cached groups must be reused while nothing changes");
        }

        /// <summary>
        /// A reordering request must rebuild the groups and clear the request
        /// </summary>
        [TestMethod()]
        public void Get_ShouldRebuildWhenAReorderIsRequested()
        {
            // Arrange
            var cache = new LayerGroupCache();
            var moved = new FakeDrawable("a", 0, BlendModes.Opaque);
            var kept = new FakeDrawable("b", 1, BlendModes.Opaque);
            IDrawable[] components = [moved, kept];
            cache.Get(components);

            // Act
            moved.ReorderRequested = true;
            var rebuilt = cache.Get(components);

            // Assert
            Assert.IsFalse(moved.ReorderRequested, "The engine must clear the request after rebuilding");
            Assert.AreSame(rebuilt, cache.Get(components), "Once rebuilt, the cache must reuse the new groups");
            Assert.AreSequenceEqual([0, 1], rebuilt.Select(g => g[0].ProcessingLayer), "The layers must be ordered ascending");
            Assert.AreEqual("a", rebuilt[0][0].Id);
            Assert.AreEqual("b", rebuilt[1][0].Id);
        }

        /// <summary>
        /// Adding or removing components must rebuild the groups
        /// </summary>
        [TestMethod()]
        public void Get_ShouldRebuildWhenTheComponentSetChanges()
        {
            // Arrange
            var cache = new LayerGroupCache();
            IDrawable[] components = [new FakeDrawable("a", 0, BlendModes.Opaque)];
            var first = cache.Get(components);

            // Act
            components = [new FakeDrawable("a", 0, BlendModes.Opaque), new FakeDrawable("b", 0, BlendModes.Opaque)];
            var rebuilt = cache.Get(components);

            // Assert
            Assert.AreNotSame(first, rebuilt, "A new component must rebuild the groups");
            Assert.HasCount(2, rebuilt[0]);

            components = [new FakeDrawable("a", 0, BlendModes.Opaque)];
            var rebuiltAgain = cache.Get(components);
            Assert.HasCount(1, rebuiltAgain[0], "A removed component must rebuild the groups");
        }

        /// <summary>
        /// An empty component list must produce no groups and rebuild the cache
        /// </summary>
        [TestMethod()]
        public void Get_ShouldRebuildWithNoGroupsWithoutComponents()
        {
            // Arrange
            var cache = new LayerGroupCache();
            IDrawable[] components = [new FakeDrawable("a", 0, BlendModes.Opaque)];
            cache.Get(components);

            // Act
            var groups = cache.Get([]);

            // Assert
            Assert.IsEmpty(groups);
        }

        /// <summary>
        /// Replacing a component while keeping the count must rebuild the groups
        /// </summary>
        [TestMethod()]
        public void Get_ShouldRebuildWhenAComponentIsReplacedKeepingTheCount()
        {
            // Arrange
            var cache = new LayerGroupCache();
            IDrawable[] components = [new FakeDrawable("a", 0, BlendModes.Opaque)];
            cache.Get(components);

            // Act: same count, different component
            components = [new FakeDrawable("b", 1, BlendModes.Opaque)];
            var rebuilt = cache.Get(components);

            // Assert
            Assert.AreEqual("b", rebuilt[0][0].Id, "A swapped component must rebuild the groups");
        }
    }
}