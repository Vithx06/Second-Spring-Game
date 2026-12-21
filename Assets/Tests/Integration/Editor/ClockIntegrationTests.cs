using NUnit.Framework;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure.Persistence;

namespace SecondSpring.Tests
{
    public sealed class ClockIntegrationTests
    {
        [Test]
        public void DaylightFollowsSunsetMidnightAndDawn()
        {
            var clock = new GameClock();
            const double hour = GameClock.RealSecondsPerDay / 24;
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
            var clock = new GameClock();
            clock.SetSpeed(5);
            clock.Advance(26.125);
            Assert.AreEqual(17, clock.Hour);
            Assert.AreEqual(27, clock.Minute);
            var restored = GameClockSaveData.Capture(clock).Restore();
            Assert.AreEqual(.775, restored.Daylight, .000001);
            restored.Advance(1.375);
            Assert.AreEqual(.5, restored.Daylight, .000001);
        }
    }
}
