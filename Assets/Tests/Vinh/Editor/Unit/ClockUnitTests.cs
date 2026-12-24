using System;
using NUnit.Framework;
using SecondSpring.Domain.Time;

namespace SecondSpring.Tests.Vinh.Unit
{
    [Category("Vinh"), Category("Unit")]
    public sealed class ClockUnitTests
    {
        [Test]
        public void DaylightFollowsSunsetMidnightAndDawn()
        {
            var clock = new GameClock(TestSettings.Standard);
            double hour = TestSettings.Standard.RealSecondsPerDay / 24;
            Assert.AreEqual(1, clock.Daylight);
            clock.Advance(10 * hour);
            Assert.AreEqual(1, clock.Daylight);
            clock.Advance(hour);
            Assert.AreEqual(.5, clock.Daylight);
            clock.Advance(hour);
            Assert.AreEqual(0, clock.Daylight);
            clock.Advance(5 * hour);
            Assert.AreEqual(2, clock.Day);
            Assert.AreEqual(0, clock.Daylight);
            clock.Advance(5 * hour);
            Assert.AreEqual(0, clock.Daylight);
            clock.Advance(hour * .5);
            Assert.AreEqual(.25, clock.Daylight);
            clock.Advance(hour * 1.5);
            Assert.AreEqual(1, clock.Daylight);
        }

        [Test]
        public void RestoringAtHighSpeedKeepsFractionalLightAndTime()
        {
            var clock = new GameClock(TestSettings.Standard);
            clock.SetSpeed(5);
            clock.Advance(26.125);
            Assert.AreEqual(17, clock.Hour);
            Assert.AreEqual(27, clock.Minute);
            var restored = GameClockSaveData.Capture(clock).Restore(TestSettings.Standard);
            Assert.AreEqual(.775, restored.Daylight, .000001);
            restored.Advance(1.375);
            Assert.AreEqual(.5, restored.Daylight, .000001);
        }

        [Test]
        public void InvalidSaveCannotPartiallyChangeRunningClock()
        {
            var clock = new GameClock(TestSettings.Standard);
            clock.SetSpeed(2);
            clock.Advance(6.25);
            var invalid = clock.CaptureState();
            invalid.CurrentDay = 12;
            invalid.ElapsedSeconds = double.NaN;

            Assert.Throws<ArgumentException>(() => clock.RestoreState(invalid));

            var early = clock.CaptureState();
            early.CurrentHour = 6;
            Assert.Throws<ArgumentException>(() => clock.RestoreState(early));

            var lastDay = clock.CaptureState();
            lastDay.CurrentDay = 365;
            Assert.AreEqual(365, lastDay.Restore(TestSettings.Standard).Day);
            lastDay.CurrentDay = 366;
            Assert.Throws<ArgumentException>(() => clock.RestoreState(lastDay));
            Assert.AreEqual(1, clock.Day);
            Assert.AreEqual(8, clock.Hour);
            Assert.AreEqual(2, clock.SpeedMultiplier);
            Assert.AreEqual(0, clock.ElapsedSeconds);
        }
    }
}
