using SecondSpring.Domain;
using SecondSpring.Domain.Time;
using UnityEngine;

namespace SecondSpring.UnityGame
{
    // Cập nhật đồng hồ trước khi FarmHud và các giao diện đọc thời gian.
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public sealed class GameClockController : MonoBehaviour
    {
        public GameClock Clock { get; private set; }
        internal void Initialize(GameSettings settings) => Clock = new GameClock(settings);
        public float DeltaHours { get; private set; }

        // Chờ người chơi bắt đầu ván từ màn hình chính.
        public bool Paused { get; set; } = true;

        public bool SetSpeed(int multiplier)
        {
            return Clock.SetSpeed(multiplier);
        }

        private bool _skipFrame;

        public void ResumeAfterStorage(GameClock clock)
        {
            Clock = clock;
            DeltaHours = 0;
            // Khung hình kế tiếp có thể tính cả thời gian đọc hoặc ghi tệp.
            _skipFrame = true;
        }

        private void Update()
        {
            DeltaHours = 0;
            if (_skipFrame)
            {
                _skipFrame = false;
                return;
            }
            if (Paused || Clock.IsStopped) return;

            int previousDay = Clock.Day;
            double previousMinute = Clock.MinuteOfDay;
            Clock.Advance(Time.unscaledDeltaTime);

            // Tính cả phần thời gian qua nửa đêm nếu đổi ngày trong khung hình này.
            DeltaHours = (float)((Clock.Day - previousDay) * 24.0 + (Clock.MinuteOfDay - previousMinute) / 60.0);
        }

        private void OnDisable()
        {
            DeltaHours = 0;
        }
    }
}
