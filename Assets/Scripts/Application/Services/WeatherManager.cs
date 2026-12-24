using System;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    public sealed class WeatherManager : IGameTimeListener, IDisposable
    {
        private readonly GameClock _clock;
        public bool IsRaining { get; private set; }

        public WeatherManager(GameClock clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            // Tải ván không phát sự kiện chuyển ngày, nên đọc ngày hiện tại ngay khi tạo.
            OnDayChanged(clock.Day);
            clock.Subscribe(this);
        }

        // Ngày chẵn mưa, ngày lẻ nắng. Thời tiết chỉ phục vụ hiển thị.
        public void OnDayChanged(int day) => IsRaining = day % 2 == 0;
        public void OnHourChanged(int day, int hour) { }
        public void OnTimeElapsed(float elapsedGameHours) { }
        public void Dispose() => _clock.Unsubscribe(this);
    }
}
