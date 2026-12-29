using Engine.Audio;
using Engine.Audio.Tween;
using Engine.Common;
using Engine.Tween;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;

namespace Engine.AudioTests.Tween
{
    /// <summary>
    /// Mock audio effect that records every volume change applied to it
    /// </summary>
    /// <remarks>
    /// The state is settable so the tests can check how the volume tweens behave when the
    /// effect is not playing
    /// </remarks>
    sealed class VolumeTrackingEffect
    {
        /// <summary>
        /// Volumes applied to the effect, in order
        /// </summary>
        public List<float> Volumes { get; } = [];

        /// <summary>
        /// Current state of the effect
        /// </summary>
        public GameAudioState State { get; set; } = GameAudioState.Playing;

        /// <summary>
        /// Audio effect instance driven by the tweens
        /// </summary>
        public IGameAudioEffect Effect { get; }

        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="state">Initial state of the effect</param>
        public VolumeTrackingEffect(GameAudioState state = GameAudioState.Playing)
        {
            State = state;

            var mock = new Mock<IGameAudioEffect>();
            mock.SetupGet(e => e.State).Returns(() => State);
            mock.Setup(e => e.SetVolume(It.IsAny<float>())).Callback<float>(v => Volumes.Add(v));

            Effect = mock.Object;
        }
    }

    /// <summary>
    /// Tests for the audio effect tween extensions
    /// </summary>
    /// <remarks>
    /// The tweens are driven by the tweener the extensions register into, so the tests update
    /// that tweener with a controlled game time and observe the volumes applied to the effects
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class AudioEffectTweenerTests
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
        /// The extensions must register their collection into the given tweener
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldRegisterTheCollectionIntoTheTweener()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var effect = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);

            // Act
            audioTweener.TweenVolume(effect.Effect, 0f, 1f, 1000, ScaleFuncs.Linear);
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(2, effect.Volumes, "The tween registered by the extensions must be driven by the tweener");
            Assert.AreEqual(1f, effect.Volumes[1], 0.0001f, "The volume must reach the end value when the tween is complete");
        }

        /// <summary>
        /// Volume up tweens must move the effect volume from zero to one
        /// </summary>
        [TestMethod()]
        public void TweenVolumeUp_ShouldRaiseTheVolumeToUnity()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var effect = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);

            // Act
            audioTweener.TweenVolumeUp(effect.Effect, 1000, ScaleFuncs.Linear);

            // Assert
            Assert.HasCount(1, effect.Volumes, "The start value must be applied when the tween is created");
            Assert.AreEqual(0f, effect.Volumes[0], 0.0001f, "A volume up tween must start at zero");

            tweener.EarlyUpdate(Context(1f));

            Assert.HasCount(2, effect.Volumes, "The volume must be updated once per update");
            Assert.AreEqual(1f, effect.Volumes[1], 0.0001f, "A volume up tween must end at one");
        }

        /// <summary>
        /// Volume down tweens must move the effect volume from one to zero
        /// </summary>
        [TestMethod()]
        public void TweenVolumeDown_ShouldLowerTheVolumeToZero()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var effect = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);

            // Act
            audioTweener.TweenVolumeDown(effect.Effect, 1000, ScaleFuncs.Linear);

            // Assert
            Assert.HasCount(1, effect.Volumes, "The start value must be applied when the tween is created");
            Assert.AreEqual(1f, effect.Volumes[0], 0.0001f, "A volume down tween must start at one");

            tweener.EarlyUpdate(Context(1f));

            Assert.HasCount(2, effect.Volumes, "The volume must be updated once per update");
            Assert.AreEqual(0f, effect.Volumes[1], 0.0001f, "A volume down tween must end at zero");
        }

        /// <summary>
        /// Volume tweens must interpolate the volume over the requested duration
        /// </summary>
        [TestMethod()]
        public void TweenVolume_ShouldInterpolateTheVolumeOverTime()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var effect = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);

            // Act
            audioTweener.TweenVolume(effect.Effect, 0.2f, 0.8f, 2000, ScaleFuncs.Linear);
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(2, effect.Volumes, "The volume must be updated once per update");
            Assert.AreEqual(0.5f, effect.Volumes[1], 0.0001f, "Half of the duration must interpolate half of the volume range");

            // Act - the remaining half of the duration
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(3, effect.Volumes, "The tween must still be running after the first update");
            Assert.AreEqual(0.8f, effect.Volumes[2], 0.0001f, "The volume must reach the end value at the end of the duration");
        }

        /// <summary>
        /// A missing effect must be ignored by every volume tween
        /// </summary>
        [TestMethod()]
        public void VolumeTweens_WithNullEffect_ShouldBeIgnored()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var effect = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);

            // Act && Assert
            audioTweener.TweenVolumeUp(null, 1000, ScaleFuncs.Linear);
            audioTweener.TweenVolumeDown(null, 1000, ScaleFuncs.Linear);
            audioTweener.TweenVolume(null, 0f, 1f, 1000, ScaleFuncs.Linear);
            audioTweener.TweenVolumeBounce(null, 0f, 1f, 1000, ScaleFuncs.Linear);

            tweener.EarlyUpdate(Context(1f));

            Assert.IsEmpty(effect.Volumes, "A null effect must not register any volume tween");
        }

        /// <summary>
        /// Bouncing volume tweens must reverse the direction each time the end value is reached
        /// </summary>
        [TestMethod()]
        public void TweenVolumeBounce_ShouldReverseTheVolumeDirection()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var effect = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);

            // Act
            audioTweener.TweenVolumeBounce(effect.Effect, 0f, 1f, 1000, ScaleFuncs.Linear);

            tweener.EarlyUpdate(Context(1f));
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(3, effect.Volumes, "A bouncing tween must never complete");
            Assert.AreEqual(0f, effect.Volumes[0], 0.0001f, "A bouncing tween must start at the given start value");
            Assert.AreEqual(1f, effect.Volumes[1], 0.0001f, "The first bounce must reach the end value");
            Assert.AreEqual(0f, effect.Volumes[2], 0.0001f, "The second bounce must return to the original start value");

            // Act - the bounce keeps alternating
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(4, effect.Volumes, "The bouncing tween must keep running");
            Assert.AreEqual(1f, effect.Volumes[3], 0.0001f, "The third bounce must reach the end value again");
        }

        /// <summary>
        /// Adding a volume tween must apply the start value and stop at the end value
        /// </summary>
        [TestMethod()]
        public void AddVolumeTween_ShouldApplyTheStartAndEndValues()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var effect = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);
            var ftVolume = new FloatTween();

            ftVolume.Start(0.25f, 0.75f, 1000, ScaleFuncs.Linear);

            // Act
            audioTweener.AddVolumeTween(effect.Effect, ftVolume);

            // Assert
            Assert.HasCount(1, effect.Volumes, "The start value must be applied when the tween is added");
            Assert.AreEqual(0.25f, effect.Volumes[0], 0.0001f, "The start value of the given tween must be applied");

            tweener.EarlyUpdate(Context(1f));

            Assert.HasCount(2, effect.Volumes, "The volume must be updated once per update");
            Assert.AreEqual(0.75f, effect.Volumes[1], 0.0001f, "The end value must be applied when the tween is complete");

            // Act - the complete tween must be removed from the collection
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(2, effect.Volumes, "A complete volume tween must be removed from the collection");
        }

        /// <summary>
        /// Adding a bouncing volume tween must reverse its values on every bounce
        /// </summary>
        [TestMethod()]
        public void AddVolumeBounce_ShouldReverseTheTweenValues()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var effect = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);
            var ftVolume = new FloatTween();

            ftVolume.Start(0f, 1f, 2000, ScaleFuncs.Linear);

            // Act - the first update does not reach the end value, so the tween must not bounce yet
            audioTweener.AddVolumeBounce(effect.Effect, ftVolume);
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(2, effect.Volumes, "A bouncing tween must never complete");
            Assert.AreEqual(0.5f, effect.Volumes[1], 0.0001f, "The volume must be interpolated until the end value is reached");

            // Act - the end value is reached, so the tween must bounce back
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(3, effect.Volumes, "A bouncing tween must never complete");
            Assert.AreEqual(1f, effect.Volumes[2], 0.0001f, "The first bounce must reach the end value");

            // Act
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(4, effect.Volumes, "The bouncing tween must keep running");
            Assert.AreEqual(0.5f, effect.Volumes[3], 0.0001f, "The tween must keep bouncing with the reversed values");
        }

        /// <summary>
        /// Clearing the tween of an effect must stop updating its volume
        /// </summary>
        [TestMethod()]
        public void ClearTween_ShouldStopTheVolumeUpdates()
        {
            // Arrange
            var tweener = new Tweener(null, "tweener", "Tweener");
            var effect = new VolumeTrackingEffect();
            var audioTweener = new AudioEffectTweener(tweener);

            audioTweener.TweenVolume(effect.Effect, 0f, 1f, 1000, ScaleFuncs.Linear);

            // Act
            audioTweener.ClearTween(effect.Effect);
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.HasCount(1, effect.Volumes, "A cleared tween must not update the volume");
            Assert.AreEqual(0f, effect.Volumes[0], 0.0001f, "Only the start value must be applied to a cleared tween");
        }

        /// <summary>
        /// The scene extension must use the tweener component of the scene
        /// </summary>
        /// <remarks>
        /// The scene is created without a game, so it must not be disposed: disposing it requires the game graphics
        /// </remarks>
        [TestMethod()]
        public void AddAudioEffectTweener_ShouldUseTheSceneTweener()
        {
            // Arrange
            var scene = new Scene(null);
            var tweener = new Tweener(scene, "tweener", "Tweener");
            scene.Components.AddComponent(tweener, SceneObjectUsages.Object, 0);
            var effect = new VolumeTrackingEffect();

            // Act
            var audioTweener = scene.AddAudioEffectTweener();
            audioTweener.TweenVolumeUp(effect.Effect, 1000, ScaleFuncs.Linear);
            tweener.EarlyUpdate(Context(1f));

            // Assert
            Assert.IsNotNull(audioTweener, "The tweener of the scene must be used to create the audio tweener");
            Assert.HasCount(2, effect.Volumes, "The tweener of the scene must drive the volume tweens");
            Assert.AreEqual(1f, effect.Volumes[1], 0.0001f, "The volume must reach the end value when the tween is complete");
        }

        /// <summary>
        /// A scene without a tweener component must be rejected
        /// </summary>
        [TestMethod()]
        public void AddAudioEffectTweener_WithoutTweener_ShouldThrow()
        {
            // Arrange
            var scene = new Scene(null);

            // Act && Assert
            Assert.ThrowsExactly<EngineException>(() => scene.AddAudioEffectTweener(), "A scene without a tweener component must be reported");
        }
    }
}