using System.Collections.Generic;
using System;

namespace SecondSpring.Domain.Time
{
    public sealed class GameClock
    {
        public GameSettings Settings { get; }

        public GameClock(GameSettings settings)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Hour = settings.StartHour;
        }

        private const int SecondsPerHour = 3600;
        private const int HoursPerDay = 24;

        private readonly List<IGameTimeListener> _listeners = new List<IGameTimeListener>();
        private IGameTimeListener[] _snapshot = Array.Empty<IGameTimeListener>();

        public int Day { get; private set; } = 1;
        public int Hour { get; private set; }
        public int Minute => (int)(ElapsedSeconds / 60);
        public double MinuteOfDay => Hour * 60 + ElapsedSeconds / 60;
        // Độ sáng từ 0 đến 1. Dùng cả phần phút lẻ để màu không nhảy theo từng giờ.
        public double Daylight
        {
            get
            {
                if (Hour < 5 || Hour >= 19) return 0;
                if (Hour < 7) return (MinuteOfDay - 5 * 60) / 120;
                if (Hour < 17) return 1;
                return (19 * 60 - MinuteOfDay) / 120;
            }
        }

        public int SpeedMultiplier { get; private set; } = 1;
        public bool IsStopped { get; private set; }

        // Số giây trong game đã trôi qua kể từ đầu giờ hiện tại.
        public double ElapsedSeconds { get; private set; }

        // Đồng hồ đi qua nửa đêm để báo hết hạn, nhưng không thể tiếp tục chơi từ ngày đó.
        public bool IsPlayableDay(int day) => day >= 1 && day <= Settings.LastPlayableDay;

        public int GetCurrentDay() => Day;
        public int GetCurrentHour() => Hour;
        public GameClockSaveData CaptureState() => GameClockSaveData.Capture(this);

        // Khôi phục im lặng để không kết toán lại ngày đã qua.
        public void RestoreState(GameClockSaveData data)
        {
            var restored = data?.Restore(Settings) ?? throw new ArgumentException("Đồng hồ không hợp lệ.");
            Day = restored.Day;
            Hour = restored.Hour;
            ElapsedSeconds = restored.ElapsedSeconds;
            SpeedMultiplier = restored.SpeedMultiplier;
            IsStopped = false;
        }

        public bool SetSpeed(int multiplier)
        {
            if (multiplier != 1 && multiplier != 2 && multiplier != 5)
                return false;

            SpeedMultiplier = multiplier;
            return true;
        }

        public void Stop()
        {
            IsStopped = true;
        }

        // Dựng đồng hồ riêng khi tải. Không phát thông báo giờ hay kết toán ngày.
        internal static GameClock FromState(GameSettings settings, int day, int hour, double seconds, int speed)
        {
            var clock = new GameClock(settings);
            if (!clock.IsPlayableDay(day) || hour < 0 || hour >= HoursPerDay || (day == 1 && hour < settings.StartHour)
                || double.IsNaN(seconds) || seconds < 0 || seconds >= SecondsPerHour) return null;

            clock.Day = day;
            clock.Hour = hour;
            clock.ElapsedSeconds = seconds;
            return clock.SetSpeed(speed) ? clock : null;
        }

        // Chỉ sao chép danh sách khi có thay đổi để tránh cấp phát mỗi khung hình.
        public void Subscribe(IGameTimeListener listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));
            if (_listeners.Contains(listener)) return;

            _listeners.Add(listener);
            _snapshot = _listeners.ToArray();
        }

        public void Unsubscribe(IGameTimeListener listener)
        {
            if (_listeners.Remove(listener))
                _snapshot = _listeners.ToArray();
        }

        public void Update(float realDeltaSeconds) => Advance(realDeltaSeconds);

        public void Advance(double realSeconds)
        {
            if (double.IsNaN(realSeconds) || double.IsInfinity(realSeconds) || realSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(realSeconds));

            if (IsStopped || realSeconds == 0) return;

            double remaining = realSeconds * (HoursPerDay * SecondsPerHour / Settings.RealSecondsPerDay) * SpeedMultiplier;
            double hoursLeft = (int.MaxValue - (double)Day + 1) * HoursPerDay - Hour;
            if (remaining >= hoursLeft * SecondsPerHour - ElapsedSeconds)
                throw new ArgumentOutOfRangeException(nameof(realSeconds));

            // Chia nhỏ theo từng giờ để không bỏ sót mốc khi chạy nhanh.
            while (remaining > 0 && !IsStopped)
            {
                double step = Math.Min(remaining, SecondsPerHour - ElapsedSeconds);
                remaining -= step;
                ElapsedSeconds += step;

                bool hourChanged = ElapsedSeconds >= SecondsPerHour;
                if (hourChanged)
                {
                    ElapsedSeconds = 0;
                    Hour = (Hour + 1) % HoursPerDay;
                    if (Hour == 0) Day++;
                }

                NotifyTimeElapsed((float)(step / SecondsPerHour));
                if (!hourChanged || IsStopped) continue;

                // Báo ngày trước giờ để chặn các nghiệp vụ khi đã hết hạn ván.
                if (Hour == 0) NotifyDayChanged(Day);
                if (!IsStopped) NotifyHourChanged(Day, Hour);
            }
        }

        private void NotifyTimeElapsed(float elapsedGameHours)
        {
            foreach (var listener in _snapshot)
            {
                if (IsStopped) return;
                listener.OnTimeElapsed(elapsedGameHours);
            }
        }

        private void NotifyDayChanged(int day)
        {
            foreach (var listener in _snapshot)
            {
                if (IsStopped) return;
                listener.OnDayChanged(day);
            }
        }

        private void NotifyHourChanged(int day, int hour)
        {
            foreach (var listener in _snapshot)
            {
                if (IsStopped) return;
                listener.OnHourChanged(day, hour);
            }
        }
    }
}
