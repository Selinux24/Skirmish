using Engine;
using Engine.Common;
using Engine.Tween;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests.Tween
{
    /// <summary>
    /// Tween collection that records how the tweener drives it
    /// </summary>
    class RecordingTweenCollection : ITweenCollection
    {
        /// <summary>
        /// Number of updates received
        /// </summary>
        public int UpdateCount { get; private set; }

        /// <summary>
        /// Whether the collection has been cleared
        /// </summary>
        public bool Cleared { get; private set; }

        /// <inheritdoc/>
        public void Update(IGameTime gameTime)
        {
            UpdateCount++;
        }

        /// <inheritdoc/>
        public void Clear()
        {
            Cleared = true;
        }
    }

    /// <summary>
    /// Tests for the tweener that drives the tween collections added to it
    /// </summary>
    /// <remarks>
    /// The tweener only updates its collections on the early update phase, so the tests observe
    /// the collections with a recording fake and check the remaining scene object members
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class TweenerTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();
            game ??= new Game("Tweener unit testing game");
            scene = new Scene(game);
        }

        [TestCleanup()]
        public void Cleanup()
        {
            scene?.Dispose();
            scene = null;
        }

        static UpdateContext Context() => new() { GameTime = new Mock<IGameTime>().Object };

        /// <summary>
        /// The early update must drive every collection added to the tweener
        /// </summary>
        [TestMethod()]
        public void EarlyUpdate_ShouldUpdateEveryAddedCollection()
        {
            // Arrange
            var tweener = new Tweener(scene, "tweener", "Tweener");
            var first = new RecordingTweenCollection();
            var second = new RecordingTweenCollection();

            // Act
            tweener.AddTweenCollection(first);
            tweener.AddTweenCollection(second);
            tweener.EarlyUpdate(Context());

            // Assert
            Assert.AreEqual(1, first.UpdateCount, "Every collection must be updated once per early update");
            Assert.AreEqual(1, second.UpdateCount, "Every collection must be updated once per early update");
        }

        /// <summary>
        /// The early update of a tweener without collections must be a no operation
        /// </summary>
        [TestMethod()]
        public void EarlyUpdate_ShouldDoNothing_WithoutCollections()
        {
            // Arrange
            var tweener = new Tweener(scene, "tweener", "Tweener");

            // Act && Assert
            tweener.EarlyUpdate(Context());

            Assert.IsTrue(tweener.Active, "Updating a tweener without collections must not change its state");
        }

        /// <summary>
        /// Clearing the tweener must clear all its collections and stop updating them
        /// </summary>
        [TestMethod()]
        public void Clear_ShouldClearEveryCollection()
        {
            // Arrange
            var tweener = new Tweener(scene, "tweener", "Tweener");
            var first = new RecordingTweenCollection();
            var second = new RecordingTweenCollection();

            tweener.AddTweenCollection(first);
            tweener.AddTweenCollection(second);

            // Act
            tweener.Clear();

            // Assert
            Assert.IsTrue(first.Cleared, "Clearing the tweener must clear its first collection");
            Assert.IsTrue(second.Cleared, "Clearing the tweener must clear its second collection");

            // Act - the cleared collections must not be updated again
            tweener.EarlyUpdate(Context());

            // Assert
            Assert.AreEqual(0, first.UpdateCount, "A cleared collection must not be updated again");
            Assert.AreEqual(0, second.UpdateCount, "A cleared collection must not be updated again");
        }

        /// <summary>
        /// The regular update phases are not applicable to the tweener
        /// </summary>
        [TestMethod()]
        public void Update_ShouldBeANoOperation()
        {
            // Arrange
            var tweener = new Tweener(scene, "tweener", "Tweener");
            var collection = new RecordingTweenCollection();

            tweener.AddTweenCollection(collection);

            // Act
            tweener.Update(Context());
            tweener.LateUpdate(Context());

            // Assert
            Assert.AreEqual(0, collection.UpdateCount, "The update phases must not drive the collections");
        }

        /// <summary>
        /// The owner of the tweener must drive its has owner flag
        /// </summary>
        [TestMethod()]
        public void Owner_ShouldDriveTheHasOwnerFlag()
        {
            // Arrange
            var tweener = new Tweener(scene, "tweener", "Tweener");

            // Assert
            Assert.IsFalse(tweener.HasOwner, "A tweener without an owner must report it");

            // Act
            tweener.Owner = new Mock<ISceneObject>().Object;

            // Assert
            Assert.IsTrue(tweener.HasOwner, "A tweener with an owner must report it");

            // Act
            tweener.Owner = null;

            // Assert
            Assert.IsFalse(tweener.HasOwner, "Removing the owner must clear the has owner flag");
        }

        /// <summary>
        /// The scene object members of the tweener must keep the values they are given
        /// </summary>
        [TestMethod()]
        public void SceneObjectMembers_ShouldRoundTrip()
        {
            // Arrange
            var tweener = new Tweener(scene, "tweener", "Tweener")
            {
                // Act
                Name = "Renamed tweener",
                Active = false,
                Usage = SceneObjectUsages.UI,
                ProcessingLayer = 3,
                VisionLayers = 7
            };

            // Assert
            Assert.AreEqual("tweener", tweener.Id, "The id must come from the constructor");
            Assert.AreEqual("Renamed tweener", tweener.Name, "The name must be settable");
            Assert.IsFalse(tweener.Active, "The activity must be settable");
            Assert.AreEqual(SceneObjectUsages.UI, tweener.Usage, "The usage must be settable");
            Assert.AreEqual(3, tweener.ProcessingLayer, "The processing layer must be settable");
            Assert.AreEqual(7, tweener.VisionLayers, "The vision layers must be settable");
            Assert.AreSame(scene, tweener.Scene, "The scene must come from the constructor");
        }
    }
}