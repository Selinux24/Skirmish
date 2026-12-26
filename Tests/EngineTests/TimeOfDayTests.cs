using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class TimeOfDayTests
    {
        const float Tolerance = 1e-3f;

        static Mock<IGameTime> MockTime(float totalSeconds)
        {
            var time = new Mock<IGameTime>();
            time.SetupAllProperties();
            time.Setup(x => x.TotalSeconds).Returns(totalSeconds);
            return time;
        }

        [TestMethod]
        public void CalcElevation_AtEquatorZenith()
        {
            float elevation = TimeOfDay.CalcElevation(0f, 0f, 0f);
            Assert.AreEqual(MathUtils.Pi / 2f, elevation, Tolerance);
        }

        [TestMethod]
        public void CalcAzimuth_NoonReturnsPi()
        {
            float azimuth = TimeOfDay.CalcAzimuth(0f, 0f, 0f);
            Assert.AreEqual(MathUtils.Pi, azimuth, Tolerance);
        }

        [TestMethod]
        public void CalcLightDirection_IsUnitVector()
        {
            Vector3 direction = TimeOfDay.CalcLightDirection(MathUtils.Pi / 4f, MathUtils.Pi / 3f);
            Assert.AreEqual(1f, direction.Length(), Tolerance);
        }

        [TestMethod]
        public void DegreeProperties_RoundTrip()
        {
            var timeOfDay = new TimeOfDay
            {
                AzimuthDegrees = 90f
            };
            Assert.AreEqual(90f, timeOfDay.AzimuthDegrees, Tolerance);

            timeOfDay.ElevationDegrees = 45f;
            Assert.AreEqual(45f, timeOfDay.ElevationDegrees, Tolerance);

            timeOfDay.SunDeclineDegrees = 23.44f;
            Assert.AreEqual(23.44f, timeOfDay.SunDeclineDegrees, Tolerance);
        }

        [TestMethod]
        public void MeridianAngleDegrees_ReflectsTimeOfDayValue()
        {
            var timeOfDay = new ProbeTimeOfDay();
            timeOfDay.SetTimeOfDayValue(0.25f);

            Assert.AreEqual(90f, timeOfDay.MeridianAngleDegrees, Tolerance);
            Assert.AreEqual(MathUtils.TwoPi * 0.25f, timeOfDay.MeridianAngle, Tolerance);
        }

        [TestMethod]
        public void HourOfDay_ReflectsTimeOfDayValue()
        {
            var timeOfDay = new ProbeTimeOfDay();
            timeOfDay.SetTimeOfDayValue(0.5f);

            Assert.AreEqual(12, timeOfDay.HourOfDay.Hours);
            Assert.AreEqual(0, timeOfDay.HourOfDay.Minutes);
        }

        [TestMethod]
        public void SetTimeOfDay_FromTimespanTicksAndComponents()
        {
            var timeOfDay = new ProbeTimeOfDay();

            timeOfDay.SetTimeOfDay(TimeSpan.FromHours(6), true);
            Assert.AreEqual(0.25f, timeOfDay.StartTimeOfDay, Tolerance);

            timeOfDay.SetTimeOfDay(new TimeSpan(3, 0, 0).Ticks, true);
            Assert.AreEqual(0.125f, timeOfDay.StartTimeOfDay, Tolerance);

            timeOfDay.SetTimeOfDay(1, 2, 3, true);
            Assert.AreEqual(3723f / 86400f, timeOfDay.StartTimeOfDay, Tolerance);

            timeOfDay.SetTimeOfDay(0, 4, 5, 6, true);
            Assert.AreEqual(14706f / 86400f, timeOfDay.StartTimeOfDay, Tolerance);

            timeOfDay.SetTimeOfDay(0, 7, 8, 9, 10, true);
            Assert.AreEqual(25689.01f / 86400f, timeOfDay.StartTimeOfDay, Tolerance);
        }

        [TestMethod]
        public void Update_WithAnimate_AdvancesTimeOfDay()
        {
            var timeOfDay = new TimeOfDay();
            timeOfDay.BeginAnimation(0f, 1f);

            timeOfDay.Update(MockTime(500f).Object);

            Assert.AreEqual(180f, timeOfDay.MeridianAngleDegrees, Tolerance);
            Assert.IsTrue(timeOfDay.Updated);
        }

        [TestMethod]
        public void PauseResume_FreezesAndContinuesAnimation()
        {
            var timeOfDay = new TimeOfDay();
            Assert.IsFalse(timeOfDay.Paused);

            timeOfDay.BeginAnimation(0f, 1f);
            timeOfDay.Update(MockTime(500f).Object);
            Assert.AreEqual(180f, timeOfDay.MeridianAngleDegrees, Tolerance);

            timeOfDay.Pause();
            Assert.IsTrue(timeOfDay.Paused);

            timeOfDay.Update(MockTime(600f).Object);
            Assert.AreEqual(180f, timeOfDay.MeridianAngleDegrees, Tolerance);

            timeOfDay.Resume();
            Assert.IsFalse(timeOfDay.Paused);

            //Resuming must continue from the frozen value, not jump
            timeOfDay.Update(MockTime(600f).Object);
            Assert.AreEqual(180f, timeOfDay.MeridianAngleDegrees, Tolerance);

            timeOfDay.Update(MockTime(610f).Object);
            Assert.AreEqual(183.6f, timeOfDay.MeridianAngleDegrees, Tolerance);
        }

        [TestMethod]
        public void OffsetTimeOfDay_MovesForwardAndBackward()
        {
            var timeOfDay = new TimeOfDay();
            timeOfDay.BeginAnimation(0f, 1f);
            timeOfDay.Update(MockTime(500f).Object);

            timeOfDay.OffsetTimeOfDay(TimeSpan.FromHours(6));
            Assert.AreEqual(18, timeOfDay.HourOfDay.Hours);

            timeOfDay.OffsetTimeOfDay(TimeSpan.FromHours(-18));
            Assert.AreEqual(0, timeOfDay.HourOfDay.Hours);

            //The animation must continue from the offset value without jumping
            timeOfDay.Update(MockTime(500f).Object);
            Assert.AreEqual(0f, timeOfDay.MeridianAngleDegrees, Tolerance);
        }

        [TestMethod]
        public void OffsetTimeOfDay_WhilePaused_UpdatesImmediatelyAndStaysFrozen()
        {
            var timeOfDay = new TimeOfDay();
            timeOfDay.BeginAnimation(0f, 1f);
            timeOfDay.Update(MockTime(0f).Object);

            timeOfDay.Pause();
            timeOfDay.OffsetTimeOfDay(TimeSpan.FromHours(12));
            Assert.AreEqual(12, timeOfDay.HourOfDay.Hours);

            timeOfDay.Update(MockTime(200f).Object);
            Assert.AreEqual(12, timeOfDay.HourOfDay.Hours);
        }

        [TestMethod]
        public void OffsetTimeOfDay_WhilePaused_FlagsUpdateForConsumers()
        {
            var timeOfDay = new TimeOfDay();
            timeOfDay.BeginAnimation(0f, 1f);
            timeOfDay.Update(MockTime(0f).Object);

            timeOfDay.Pause();
            timeOfDay.OffsetTimeOfDay(TimeSpan.FromHours(12));

            //The next update must detect the offset so consumers gated by Updated (scene lights) pick it up
            timeOfDay.Update(MockTime(10f).Object);
            Assert.IsTrue(timeOfDay.Updated);
            Assert.AreEqual(12, timeOfDay.HourOfDay.Hours);
        }

        [TestMethod]
        public void UpdatePosition_SimplifiedAzimuthAbovePi()
        {
            var timeOfDay = new ProbeTimeOfDay();
            timeOfDay.SetTimeOfDay(0f, true);

            Assert.IsTrue(timeOfDay.Updated);
            Assert.AreEqual(1f, timeOfDay.LightDirection.Length(), Tolerance);
        }

        [TestMethod]
        public void UpdatePosition_SimplifiedElevationBelowZero()
        {
            var timeOfDay = new ProbeTimeOfDay();
            timeOfDay.SetTimeOfDayValue(0.625f);
            timeOfDay.SetTimeOfDay(0f, true);

            Assert.IsTrue(timeOfDay.Updated);
            Assert.AreEqual(1f, timeOfDay.LightDirection.Length(), Tolerance);
        }

        [TestMethod]
        public void BeginAnimation_AllOverloadsSetAnimate()
        {
            var timeOfDay = new ProbeTimeOfDay();

            timeOfDay.BeginAnimation(TimeSpan.FromHours(1), 2f);
            Assert.AreEqual(1f / 24f, timeOfDay.StartTimeOfDay, Tolerance);

            timeOfDay.BeginAnimation(new TimeSpan(1, 0, 0).Ticks, 2f);
            Assert.AreEqual(1f / 24f, timeOfDay.StartTimeOfDay, Tolerance);

            timeOfDay.BeginAnimation(2, 3, 4, 2f);
            Assert.AreEqual(7384f / 86400f, timeOfDay.StartTimeOfDay, Tolerance);

            timeOfDay.BeginAnimation(0, 5, 6, 7, 2f);
            Assert.AreEqual(18367f / 86400f, timeOfDay.StartTimeOfDay, Tolerance);

            timeOfDay.BeginAnimation(0, 8, 9, 10, 11, 2f);
            Assert.AreEqual(29350.011f / 86400f, timeOfDay.StartTimeOfDay, Tolerance);
        }

        [TestMethod]
        public void ToString_ContainsAzimuth()
        {
            var timeOfDay = new TimeOfDay();
            string text = timeOfDay.ToString();

            Assert.IsNotNull(text);
            Assert.StartsWith("Azimuth:", text);
        }
    }

    /// <summary>
    /// Exposes the simplified elevation/azimuth path (azimuth override cleared) and
    /// provides access to the protected time-of-day state for assertions.
    /// </summary>
    public sealed class ProbeTimeOfDay : TimeOfDay
    {
        public ProbeTimeOfDay()
        {
            AzimuthOverride = 0f;
        }

        public float StartTimeOfDay => StartTimeOfDayValue;

        public void SetTimeOfDayValue(float value)
        {
            TimeOfDayValue = value;
        }
    }
}