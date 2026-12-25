using NUnit.Framework;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Time;
using SecondSpring.UnityGame;
using UnityEngine;

namespace SecondSpring.Tests.Extensions
{
    [Category("Observer")]
    public sealed class WeatherObserverTests
    {
        [Test]
        public void WeatherChangesAtMidnightAndStopsAfterDisposal()
        {
            var clock = new GameClock(TestSettings.Standard);
            var weather = new WeatherManager(clock);
            double hour = clock.Settings.RealSecondsPerDay / 24;
            clock.Advance((23 - clock.Hour) * hour);
            Assert.IsFalse(weather.IsRaining);
            clock.Advance(hour);
            Assert.AreEqual(2, clock.Day);
            Assert.IsTrue(weather.IsRaining);
            weather.Dispose();
            clock.Advance(24 * hour);
            Assert.AreEqual(3, clock.Day);
            Assert.IsTrue(weather.IsRaining);
        }

        [Test]
        public void RestoredDayDeterminesWeatherBeforeNextTick()
        {
            var clock = new GameClock(TestSettings.Standard);
            clock.Advance(clock.Settings.RealSecondsPerDay);
            var restored = new GameClock(TestSettings.Standard);
            restored.RestoreState(clock.CaptureState());
            using var weather = new WeatherManager(restored);
            Assert.IsTrue(weather.IsRaining);
            restored.Advance(restored.Settings.RealSecondsPerDay);
            Assert.IsFalse(weather.IsRaining);
        }

        [Test]
        public void RainSceneAppearsOnlyOnRainyDays()
        {
            var clock = new GameClock(TestSettings.Standard);
            using var weather = new WeatherManager(clock);
            var parent = new GameObject("Kiểm thử mưa");
            try
            {
                var camera = new GameObject("Camera");
                camera.transform.SetParent(parent.transform);
                var rain = camera.AddComponent<RainView>();
                rain.Bind(weather);
                Assert.IsFalse(rain.IsVisible);
                foreach (var layer in parent.GetComponentsInChildren<SpriteRenderer>(true))
                    Assert.IsNotNull(layer.sprite, layer.name);
                clock.Advance(clock.Settings.RealSecondsPerDay);
                rain.Refresh();
                Assert.IsTrue(rain.IsVisible);
            }
            finally { Object.DestroyImmediate(parent); }
        }
    }
}
