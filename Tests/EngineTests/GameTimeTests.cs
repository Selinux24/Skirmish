using Engine;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class GameTimeTests
    {
        const float Tolerance = 1e-3f;

        [TestMethod]
        public void Constructor_StartsAtZero()
        {
            var gameTime = new GameTime();

            Assert.AreEqual(TimeSpan.Zero, gameTime.TotalTime);
            Assert.AreEqual(TimeSpan.Zero, gameTime.ElapsedTime);
            Assert.AreEqual(0L, gameTime.Ticks);
            Assert.IsFalse(gameTime.Paused);
        }

        [TestMethod]
        public void Reset_WithTicks_SetsTotalTime()
        {
            var gameTime = new GameTime();

            gameTime.Reset(1234L);

            Assert.AreEqual(TimeSpan.FromTicks(1234L), gameTime.TotalTime);
            Assert.AreEqual(1234L, gameTime.Ticks);
        }

        [TestMethod]
        public void Reset_WithoutTicks_ClearsTotalTime()
        {
            var gameTime = new GameTime();
            gameTime.Reset(5000L);

            gameTime.Reset();

            Assert.AreEqual(TimeSpan.Zero, gameTime.TotalTime);
            Assert.AreEqual(0L, gameTime.Ticks);
        }

        [TestMethod]
        public void Update_AdvancesElapsedAndTotalTime()
        {
            var gameTime = new GameTime();

            // Inject a known elapsed offset instead of sleeping so the tick has measurable time to account for.
            gameTime.Reset(5 * TimeSpan.TicksPerSecond);
            gameTime.Update();

            Assert.IsGreaterThan(TimeSpan.Zero, gameTime.ElapsedTime, "Time must advance after a tick");
            Assert.IsGreaterThan(TimeSpan.Zero, gameTime.TotalTime, "Total time must advance after a tick");
        }

        [TestMethod]
        public void Start_RestartsTheClock()
        {
            var gameTime = new GameTime();

            // Build up a non-zero clock, then confirm Start() clears it.
            gameTime.Reset(5 * TimeSpan.TicksPerSecond);
            gameTime.Update();

            gameTime.Start();

            Assert.AreEqual(TimeSpan.Zero, gameTime.TotalTime);
            Assert.AreEqual(0L, gameTime.Ticks);
        }

        [TestMethod]
        public void Pause_FreezesTheTimeOnTick()
        {
            var gameTime = new GameTime();

            // Establish a running clock with a known offset instead of sleeping.
            gameTime.Reset(5 * TimeSpan.TicksPerSecond);
            gameTime.Update();
            TimeSpan totalBeforePause = gameTime.TotalTime;

            gameTime.Pause();
            Assert.IsTrue(gameTime.Paused);

            gameTime.Update();

            Assert.AreEqual(TimeSpan.Zero, gameTime.ElapsedTime, "A paused clock reports no elapsed time");
            Assert.AreEqual(totalBeforePause, gameTime.TotalTime, "A paused clock must not advance its total time");
        }

        [TestMethod]
        public void Pause_CalledTwice_StillReportsPaused()
        {
            var gameTime = new GameTime();

            gameTime.Pause();
            gameTime.Pause();

            Assert.IsTrue(gameTime.Paused, "The second pause must keep the clock paused");
        }

        [TestMethod]
        public void Resume_RestartsTicking()
        {
            var gameTime = new GameTime();
            gameTime.Pause();
            gameTime.Resume();

            Assert.IsFalse(gameTime.Paused);

            // Inject a known elapsed offset instead of sleeping so the resumed tick has measurable time.
            gameTime.Reset(5 * TimeSpan.TicksPerSecond);
            gameTime.Update();

            Assert.IsGreaterThan(TimeSpan.Zero, gameTime.ElapsedTime, "A resumed clock must tick again");
        }

        [TestMethod]
        public void Resume_WithoutPause_KeepsRunning()
        {
            var gameTime = new GameTime();

            gameTime.Resume();

            Assert.IsFalse(gameTime.Paused);
        }

        [TestMethod]
        public void TimeProperties_MirrorTheUnderlyingTimeSpan()
        {
            var gameTime = new GameTime();
            gameTime.Reset(1000L * TimeSpan.TicksPerSecond);
            gameTime.Update();

            Assert.AreEqual((float)gameTime.ElapsedTime.TotalSeconds, gameTime.ElapsedSeconds, Tolerance);
            Assert.AreEqual((float)gameTime.ElapsedTime.TotalMilliseconds, gameTime.ElapsedMilliseconds, Tolerance);
            Assert.AreEqual((float)gameTime.TotalTime.TotalSeconds, gameTime.TotalSeconds, Tolerance);
            Assert.AreEqual((float)gameTime.TotalTime.TotalMilliseconds, gameTime.TotalMilliseconds, Tolerance);
            Assert.AreEqual(gameTime.TotalTime.Ticks, gameTime.Ticks);
            Assert.IsGreaterThan(1f, gameTime.TotalSeconds, "The reset ticks plus the elapsed time must be accounted");
        }
    }
}