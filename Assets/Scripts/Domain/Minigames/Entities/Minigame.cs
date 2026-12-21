using System;

namespace SecondSpring.Domain.Minigames
{
    // Mỗi đối tượng đại diện cho một lượt. Lớp cha quản lý thời hạn, mạng và kết quả.
    public abstract class Minigame
    {
        public const int DurationSeconds = 30;
        public abstract MinigameType Type { get; }
        public abstract int BoardSize { get; }
        public abstract int Goal { get; }
        public int Lives { get; private set; } = 3;
        public int Score { get; private set; }
        public double Elapsed { get; private set; }
        public double Remaining => DurationSeconds - Elapsed;
        public MinigameStatus Status { get; private set; } = MinigameStatus.Running;
        public bool IsRunning => Status == MinigameStatus.Running;

        // Thời gian thực độc lập với tốc độ đồng hồ nông trại.
        // Xử lý mốc thời gian trước thao tác để không tính cú bấm sau hạn.
        public void Step(double realSeconds, MinigameInput? input = null)
        {
            if (!IsRunning) return;
            if (realSeconds < 0 || double.IsNaN(realSeconds) || double.IsInfinity(realSeconds))
                throw new ArgumentOutOfRangeException(nameof(realSeconds));

            double before = Elapsed;
            Elapsed = Math.Min(DurationSeconds, Elapsed + realSeconds);
            AdvanceTime(before, Elapsed);
            if (!IsRunning) return;

            if (Remaining <= 0) Status = MinigameStatus.Lost;
            else if (input.HasValue) HandleInput(input.Value);
        }

        // Chốt kết quả ngay khi đạt mục tiêu, kể cả giữa một đường rê dài.
        protected void AddPoint()
        {
            if (!IsRunning) return;
            Score++;
            if (Score >= Goal) Status = MinigameStatus.Won;
        }

        protected void LoseLife()
        {
            if (!IsRunning) return;
            Lives--;
            if (Lives == 0) Status = MinigameStatus.Lost;
        }

        public void Cancel()
        {
            if (IsRunning) Status = MinigameStatus.Cancelled;
        }

        protected virtual void AdvanceTime(double before, double now) { }
        protected abstract void HandleInput(MinigameInput input);
    }
}
