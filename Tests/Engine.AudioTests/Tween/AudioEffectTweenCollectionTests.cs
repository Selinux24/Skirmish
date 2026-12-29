using Engine.Audio.Tween;
using Engine.Common;
using Engine.Tween;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Engine.AudioTests.Tween
{
    /// <summary>
    /// Tests for the audio effect tween collection driven by the tweener
    /// </summary>
    /// <remarks>
    /// The collection is internal, so its behavior is observed through the tweener that owns it
    /// and the volumes applied to the tracked effects
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class AudioEffectTweenCollectionTests
    {
        /// <summary>
        /// Builds an update context with a controlled elapsed time
        /// </summary>
        /// <param name="elapsedSeconds">Elapsed seconds reported by the game time</param>
        static UpdateContext Context(float elapsedSeconds)
        {
            var gameTime = new Mock<IGameTime>();
            gameTime.Setup(t => t.ElapsedSeconds).Returns(elapsedSeconds);

            return new UpdateContext { GameTime = gameTime.Object };
        }

        /// <summary>
        /// Updating a collection without tweens must be a no operation
        /// </summary>
        [TestMethod()]
        public void Update_WithoutTweens_ShouldDoNothing()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");

            // Act && Assert
            tweener.EarlyUpdate(Context(1f));

            Assert.IsTrue(tweener.Active, "Updating a collection without tweens must not change the tweener state");
        }

        /// <summary>
        /// Every registered effect must be driven by the collection
        /// </summary>
        [TestMethod()]
        public void Update_ShouldDriveEveryRegisteredEffect()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var first = new VolumeTrackingEffect();
            var second = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);

            // Act
            audioTweener.TweenVolume(first.Effect, 0f, 0.5f, 1000, ScaleFuncs.Linear);
            audioTweener.TweenVolume(second.Effect, 1f, 0.5f, 1000, ScaleFuncs.Linear);
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(2, first.Volumes, "Every effect must have its volume updated");
            Assert.AreEqual(0.5f, first.Volumes[1], 0.0001f, "Every effect must reach its end value");
            Assert.HasCount(2, second.Volumes, "Every effect must have its volume updated");
            Assert.AreEqual(0.5f, second.Volumes[1], 0.0001f, "Every effect must reach its end value");
        }

        /// <summary>
        /// Effects that are not playing must be skipped until they are playing again
        /// </summary>
        [TestMethod()]
        public void Update_WithNotPlayingEffects_ShouldSkipTheTweens()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var paused = new VolumeTrackingEffect(Engine.Audio.GameAudioState.Paused);
            var stopped = new VolumeTrackingEffect(Engine.Audio.GameAudioState.Stopped);
            var audioTweener = new AudioEffectTweener(tweener);

            audioTweener.TweenVolumeUp(paused.Effect, 1000, ScaleFuncs.Linear);
            audioTweener.TweenVolumeUp(stopped.Effect, 1000, ScaleFuncs.Linear);

            // Act
            tweener.EarlyUpdate(Context(1f));
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(1, paused.Volumes, "A paused effect must not be driven by its tweens");
            Assert.HasCount(1, stopped.Volumes, "A stopped effect must not be driven by its tweens");

            // Act - the effects start playing again
            paused.State = Engine.Audio.GameAudioState.Playing;
            stopped.State = Engine.Audio.GameAudioState.Playing;
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(2, paused.Volumes, "A playing effect must be driven by its tweens");
            Assert.AreEqual(1f, paused.Volumes[1], 0.0001f, "The skipped tween must resume from the elapsed time");
            Assert.HasCount(2, stopped.Volumes, "A playing effect must be driven by its tweens");
            Assert.AreEqual(1f, stopped.Volumes[1], 0.0001f, "The skipped tween must resume from the elapsed time");
        }

        /// <summary>
        /// Completed tweens must be removed from the collection
        /// </summary>
        [TestMethod()]
        public void Update_ShouldRemoveTheCompletedTweens()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var effect = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);

            audioTweener.TweenVolumeUp(effect.Effect, 1000, ScaleFuncs.Linear);

            // Act
            tweener.EarlyUpdate(Context(1f));
            tweener.EarlyUpdate(Context(1f));
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(2, effect.Volumes, "A complete tween must be removed and must not be updated again");
            Assert.AreEqual(1f, effect.Volumes[1], 0.0001f, "The volume must keep the end value of the complete tween");
        }

        /// <summary>
        /// Clearing the tweens of an effect must remove them from the collection
        /// </summary>
        [TestMethod()]
        public void ClearTween_ShouldRemoveTheEffectTweens()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var first = new VolumeTrackingEffect();
            var second = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);

            audioTweener.TweenVolumeUp(first.Effect, 1000, ScaleFuncs.Linear);
            audioTweener.TweenVolumeUp(second.Effect, 1000, ScaleFuncs.Linear);

            // Act
            audioTweener.ClearTween(first.Effect);
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(1, first.Volumes, "The cleared effect must not be driven by its tweens");
            Assert.HasCount(2, second.Volumes, "The tweens of the other effects must be kept");
            Assert.AreEqual(1f, second.Volumes[1], 0.0001f, "The other effects must reach their end value");
        }

        /// <summary>
        /// Clearing the tweener must remove every tween of the collection
        /// </summary>
        [TestMethod()]
        public void Clear_ShouldRemoveEveryTween()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var first = new VolumeTrackingEffect();
            var second = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);

            audioTweener.TweenVolumeUp(first.Effect, 1000, ScaleFuncs.Linear);
            audioTweener.TweenVolumeUp(second.Effect, 1000, ScaleFuncs.Linear);

            // Act
            tweener.Clear();
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(1, first.Volumes, "A cleared collection must not drive its effects");
            Assert.HasCount(1, second.Volumes, "A cleared collection must not drive its effects");
            Assert.AreEqual(0f, first.Volumes[0], 0.0001f, "Only the start value must be applied to cleared tweens");
        }
    }
}