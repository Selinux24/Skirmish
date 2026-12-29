using Engine.Tween;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests.Tween
{
    /// <summary>
    /// Tests for the tween lifecycle: start, update, pause, resume, stop and restart
    /// </summary>
    /// <remarks>
    /// The tweens are driven manually with an explicit elapsed time, so the tests assert the
    /// interpolated value, the clamping at the end of the duration and the state transitions
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class TweenTests
    {
        const float Tolerance = 1e-5f;

        /// <summary>
        /// Builds a linear tween already started with the given values and duration
        /// </summary>
        static FloatTween StartedTween(float start, float end, long durationMilliseconds)
        {
            var tween = new FloatTween();
            tween.Start(start, end, durationMilliseconds, ScaleFuncs.Linear);

            return tween;
        }

        /// <summary>
        /// A non positive duration must be rejected before the tween starts running
        /// </summary>
        [TestMethod()]
        public void Start_ShouldThrow_WhenTheDurationIsNotPositive()
        {
            // Arrange
            var tween = new FloatTween();

            // Act && Assert
            var exception = Assert.ThrowsExactly<ArgumentException>(() => tween.Start(0f, 1f, 0, ScaleFuncs.Linear));

            Assert.AreEqual("duration", exception.ParamName, "A zero duration must be rejected by name");
        }

        /// <summary>
        /// A null scale function must be rejected since the progress cannot be shaped without one
        /// </summary>
        [TestMethod()]
        public void Start_ShouldThrow_WhenTheScaleFuncIsNull()
        {
            // Arrange
            var tween = new FloatTween();

            // Act && Assert
            var exception = Assert.ThrowsExactly<ArgumentNullException>(() => tween.Start(0f, 1f, 1000, null));

            Assert.AreEqual("scaleFunc", exception.ParamName, "A null scale function must be rejected by name");
        }

        /// <summary>
        /// Starting a tween must reset the elapsed time and begin at the start value
        /// </summary>
        [TestMethod()]
        public void Start_ShouldResetTheTimeAndBeginAtTheStartValue()
        {
            // Arrange && Act
            var tween = StartedTween(4f, 8f, 2000);

            // Assert
            Assert.AreEqual(0f, tween.CurrentTime, Tolerance, "Starting a tween must reset the elapsed time");
            Assert.AreEqual(2000, tween.DurationMilliseconds, "The duration must be kept in milliseconds");
            Assert.AreEqual(2f, tween.Duration, Tolerance, "The duration must be exposed in seconds");
            Assert.AreEqual(TweenState.Running, tween.State, "Starting a tween must run it");
            Assert.AreEqual(4f, tween.StartValue, Tolerance, "The start value must be kept");
            Assert.AreEqual(8f, tween.EndValue, Tolerance, "The end value must be kept");
            Assert.AreEqual(4f, tween.CurrentValue, Tolerance, "A fresh tween must hold its start value");
        }

        /// <summary>
        /// Updating a running tween must move its value towards the end value
        /// </summary>
        [TestMethod()]
        public void Update_ShouldInterpolateTowardsTheEndValue()
        {
            // Arrange
            var tween = StartedTween(0f, 10f, 1000);

            // Act
            tween.Update(0.25f);

            // Assert
            Assert.AreEqual(0.25f, tween.CurrentTime, Tolerance, "The elapsed time must accumulate");
            Assert.AreEqual(2.5f, tween.CurrentValue, Tolerance, "The value must follow the progress of the duration");
            Assert.AreEqual(TweenState.Running, tween.State, "A tween below its duration must keep running");
        }

        /// <summary>
        /// Reaching the duration must stop the tween and clamp both the time and the value
        /// </summary>
        [TestMethod()]
        public void Update_ShouldClampTheTimeAndTheValueAtTheEnd()
        {
            // Arrange
            var tween = StartedTween(0f, 10f, 1000);

            // Act
            tween.Update(3f);

            // Assert
            Assert.AreEqual(1f, tween.CurrentTime, Tolerance, "The elapsed time must be clamped to the duration");
            Assert.AreEqual(10f, tween.CurrentValue, Tolerance, "The value must reach the end value");
            Assert.AreEqual(TweenState.Stopped, tween.State, "Reaching the duration must stop the tween");
        }

        /// <summary>
        /// A tween that is not running must ignore the updates
        /// </summary>
        [TestMethod()]
        public void Update_ShouldBeIgnored_WhenTheTweenIsNotRunning()
        {
            // Arrange
            var tween = StartedTween(0f, 10f, 1000);
            tween.Update(0.5f);
            tween.Pause();

            // Act
            tween.Update(0.25f);

            // Assert
            Assert.AreEqual(0.5f, tween.CurrentTime, Tolerance, "A paused tween must not accumulate time");
            Assert.AreEqual(5f, tween.CurrentValue, Tolerance, "A paused tween must keep its last value");
            Assert.AreEqual(TweenState.Paused, tween.State, "Updating a paused tween must not change its state");
        }

        /// <summary>
        /// Only a running tween can be paused
        /// </summary>
        [TestMethod()]
        public void Pause_ShouldOnlyPauseARunningTween()
        {
            // Arrange
            var tween = StartedTween(0f, 10f, 1000);

            // Act
            tween.Pause();
            tween.Pause();

            // Assert
            Assert.AreEqual(TweenState.Paused, tween.State, "Pausing a running tween must pause it");

            // Act - pausing a stopped tween must be a no operation
            tween.Stop(StopBehavior.AsIs);
            tween.Pause();

            // Assert
            Assert.AreEqual(TweenState.Stopped, tween.State, "Pausing a stopped tween must be a no operation");
        }

        /// <summary>
        /// Only a paused tween can be resumed
        /// </summary>
        [TestMethod()]
        public void Resume_ShouldOnlyResumeAPausedTween()
        {
            // Arrange
            var tween = StartedTween(0f, 10f, 1000);
            tween.Pause();

            // Act
            tween.Resume();
            tween.Resume();

            // Assert
            Assert.AreEqual(TweenState.Running, tween.State, "Resuming a paused tween must run it again");

            // Act - resuming a stopped tween must be a no operation
            tween.Stop(StopBehavior.AsIs);
            tween.Resume();

            // Assert
            Assert.AreEqual(TweenState.Stopped, tween.State, "Resuming a stopped tween must be a no operation");
        }

        /// <summary>
        /// Stopping as is must keep the elapsed time and the interpolated value
        /// </summary>
        [TestMethod()]
        public void Stop_ShouldKeepTheCurrentValueAsIs()
        {
            // Arrange
            var tween = StartedTween(0f, 10f, 1000);
            tween.Update(0.4f);

            // Act
            tween.Stop(StopBehavior.AsIs);

            // Assert
            Assert.AreEqual(TweenState.Stopped, tween.State, "Stopping must stop the tween");
            Assert.AreEqual(0.4f, tween.CurrentTime, Tolerance, "An as is stop must keep the elapsed time");
            Assert.AreEqual(4f, tween.CurrentValue, Tolerance, "An as is stop must keep the interpolated value");
        }

        /// <summary>
        /// Stopping with a forced completion must jump to the end of the tween
        /// </summary>
        [TestMethod()]
        public void Stop_ShouldForceTheEndValue()
        {
            // Arrange
            var tween = StartedTween(0f, 10f, 1000);
            tween.Update(0.4f);

            // Act
            tween.Stop(StopBehavior.ForceComplete);

            // Assert
            Assert.AreEqual(TweenState.Stopped, tween.State, "Stopping must stop the tween");
            Assert.AreEqual(1f, tween.CurrentTime, Tolerance, "A forced stop must jump to the end of the duration");
            Assert.AreEqual(10f, tween.CurrentValue, Tolerance, "A forced stop must reach the end value");
        }

        /// <summary>
        /// Restarting without values must replay the tween from its start value
        /// </summary>
        [TestMethod()]
        public void Restart_ShouldReplayTheSameValues()
        {
            // Arrange
            var tween = StartedTween(2f, 6f, 1000);
            tween.Update(0.5f);

            // Act
            tween.Restart();

            // Assert
            Assert.AreEqual(0f, tween.CurrentTime, Tolerance, "Restarting must reset the elapsed time");
            Assert.AreEqual(TweenState.Running, tween.State, "Restarting must run the tween again");
            Assert.AreEqual(2f, tween.CurrentValue, Tolerance, "Restarting must go back to the start value");
            Assert.AreEqual(2f, tween.StartValue, Tolerance, "The start value must be reused");
            Assert.AreEqual(6f, tween.EndValue, Tolerance, "The end value must be reused");
        }

        /// <summary>
        /// Restarting with new values must replay the tween with them
        /// </summary>
        [TestMethod()]
        public void Restart_ShouldAcceptNewValues()
        {
            // Arrange
            var tween = StartedTween(2f, 6f, 1000);
            tween.Update(0.5f);

            // Act
            tween.Restart(20f, 30f);

            // Assert
            Assert.AreEqual(20f, tween.StartValue, Tolerance, "The given start value must replace the previous one");
            Assert.AreEqual(30f, tween.EndValue, Tolerance, "The given end value must replace the previous one");
            Assert.AreEqual(0f, tween.CurrentTime, Tolerance, "Restarting must reset the elapsed time");
            Assert.AreEqual(20f, tween.CurrentValue, Tolerance, "The tween must begin at the new start value");
        }

        /// <summary>
        /// The float tween must interpolate its values linearly
        /// </summary>
        [TestMethod()]
        public void FloatTween_ShouldInterpolateLinearly()
        {
            // Arrange
            var tween = StartedTween(5f, 15f, 1000);

            // Act
            tween.Update(0.5f);

            // Assert
            Assert.AreEqual(10f, tween.CurrentValue, Tolerance, "The float tween must lerp linearly");
        }

        /// <summary>
        /// A tween of any unmanaged type must use the lerp and the scale functions it is given
        /// </summary>
        [TestMethod()]
        public void Tween_ShouldUseTheProvidedLerpFunction()
        {
            // Arrange
            var tween = new Tween<int>((start, end, progress) => start + (int)((end - start) * progress));

            // Act
            tween.Start(0, 10, 1000, ScaleFuncs.QuadraticEaseOut);
            tween.Update(0.5f);

            // Assert - the quadratic ease out scales the half progress up to 0.75
            Assert.AreEqual(7, tween.CurrentValue, "The tween must combine its lerp function with the scale function");
        }
    }
}