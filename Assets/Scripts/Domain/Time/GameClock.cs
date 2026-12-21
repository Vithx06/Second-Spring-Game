using System;
using System.Collections.Generic;

namespace SecondSpring.Domain.Time
{
    public sealed class GameClock
    {
        // Ở tốc độ ×1, một ngày trong game kéo dài 5 phút thực.
        public const double RealSecondsPerDay = 300;
        private const int SecondsPerHour = 3600;
        private const int HoursPerDay = 24;

        private readonly List<IGameTimeListener> _listeners = new List<IGameTimeListener>();
        private IGameTimeListener[] _snapshot = Array.Empty<IGameTimeListener>();

        public int Day { get; private set; } = 1;
        public int Hour { get; private set; } = 7;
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
        internal static GameClock FromState(int day, int hour, double seconds, int speed)
        {
            if (day < 1 || hour < 0 || hour >= HoursPerDay || double.IsNaN(seconds)
                || seconds < 0 || seconds >= SecondsPerHour) return null;

            var clock = new GameClock { Day = day, Hour = hour, ElapsedSeconds = seconds };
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

        public void Advance(double realSeconds)
        {
            if (double.IsNaN(realSeconds) || double.IsInfinity(realSeconds) || realSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(realSeconds));

            if (IsStopped || realSeconds == 0) return;

            double remaining = realSeconds * (HoursPerDay * SecondsPerHour / RealSecondsPerDay) * SpeedMultiplier;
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

                foreach (var listener in _snapshot)
                {
                    if (IsStopped) return;
                    listener.OnTimeElapsed((float)(step / SecondsPerHour));
                }

                if (hourChanged) NotifyHourChanged();
            }
        }

        private void NotifyHourChanged()
        {
            // Báo ngày mới trước mốc 0 giờ để có thể dừng ván khi hết hạn.
            if (Hour == 0)
            {
                foreach (var listener in _snapshot)
                {
                    if (IsStopped) return;
                    listener.OnDayChanged(Day);
                }
            }

            foreach (var listener in _snapshot)
            {
                if (IsStopped) return;
                listener.OnHourChanged(Day, Hour);
            }
        }
    }
}
