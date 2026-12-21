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
        public MinigameStatus Status { get; private set; } = MinigameStatus.Ready;
        public bool IsRunning => Status == MinigameStatus.Running;

        public float RemainingSeconds => (float)Remaining;
        public MinigameResult Result { get; private set; }
        protected const int RewardQuantity = 3;

        // Mỗi đối tượng chỉ có một lượt. Gọi lại không được đặt lại mạng hoặc thưởng.
        public void StartGame()
        {
            if (Status != MinigameStatus.Ready) return;
            Setup();
            Status = MinigameStatus.Running;
        }

        // Đồng hồ nông trại có thể chạy nhanh, nhưng mỗi lượt luôn dùng giây thực.
        public void Tick(float realDeltaSeconds)
        {
            if (!IsRunning) return;
            if (float.IsNaN(realDeltaSeconds) || float.IsInfinity(realDeltaSeconds) || realDeltaSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds));

            PlayCore(Math.Min(realDeltaSeconds, RemainingSeconds));
            Elapsed = Math.Min(DurationSeconds, Elapsed + realDeltaSeconds);
            FinishGame(EvaluateResult());
        }

        public void HandleInput(MinigameInput input)
        {
            if (!IsRunning) return;
            ApplyInput(input);
            FinishGame(EvaluateResult());
        }

        // Trong cùng một khung hình phải xét hết giờ trước khi nhận thao tác.
        public void Step(double realSeconds, MinigameInput? input = null)
        {
            Tick((float)realSeconds);
            if (input.HasValue) HandleInput(input.Value);
        }

        private void FinishGame(MinigameStatus status)
        {
            if (!IsRunning || status == MinigameStatus.Running) return;
            Status = status;
            Result = status == MinigameStatus.Won ? BuildReward() : new MinigameResult(this, null);
        }

        // Dừng ngay giữa đường rê khi cắt đủ cỏ hoặc mất mạng cuối.
        protected void AddPoint()
        {
            if (!IsRunning) return;
            Score++;
            if (Score >= Goal) FinishGame(EvaluateResult());
        }

        protected void LoseLife()
        {
            if (!IsRunning) return;
            Lives--;
            if (Lives == 0) FinishGame(EvaluateResult());
        }

        public void Cancel()
        {
            if (IsRunning) Status = MinigameStatus.Cancelled;
        }

        protected abstract void Setup();
        protected abstract void PlayCore(float realDeltaSeconds);
        protected abstract void ApplyInput(MinigameInput input);
        protected abstract MinigameStatus EvaluateResult();
        protected abstract MinigameResult BuildReward();
    }
}
