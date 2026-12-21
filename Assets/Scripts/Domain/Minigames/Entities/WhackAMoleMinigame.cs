using System.Collections.Generic;
using System;

namespace SecondSpring.Domain.Minigames
{
    public sealed class WhackAMoleMinigame : Minigame
    {
        private readonly Random _random;
        public override MinigameType Type => MinigameType.WhackAMole;
        public override int BoardSize => 3;
        public override int Goal => 20;

        // -1 khi chuột đã bị đập hoặc đang ẩn.
        public int Hits => Score;
        public int TargetHits => Goal;
        public int Target { get; private set; } = -1;
        public IReadOnlyCollection<int> ActiveTargets => Target < 0 ? Array.Empty<int>() : new[] { Target };

        public WhackAMoleMinigame(Random random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        protected override void Setup() => Target = _random.Next(BoardSize * BoardSize);

        protected override MinigameStatus EvaluateResult() =>
            Hits >= TargetHits ? MinigameStatus.Won :
            Lives == 0 || Remaining <= 0 ? MinigameStatus.Lost : MinigameStatus.Running;

        protected override MinigameResult BuildReward()
        {
            var item = _random.Next(2) == 0 ? MinigameReward.FertilizerYield : MinigameReward.FertilizerSpeed;
            return new MinigameResult(this, item, RewardQuantity);
        }

        protected override void PlayCore(float realDeltaSeconds)
        {
            double before = Elapsed;
            double now = before + realDeltaSeconds;
            // Chuột xuất hiện ở mỗi giây nguyên và biến mất sau nửa giây.
            // Duyệt hết các mốc đã qua để không bỏ sót lượt khi khung hình bị chậm.
            for (int tick = (int)(before * 2) + 1; tick <= now * 2 && IsRunning; tick++)
            {
                if (tick >= DurationSeconds * 2) break;
                if (tick % 2 == 0)
                    Target = _random.Next(BoardSize * BoardSize);
                else if (Target >= 0)
                {
                    Target = -1;
                    LoseLife();
                }
            }
        }

        protected override void ApplyInput(MinigameInput input)
        {
            // Bấm ô trống không mất mạng. Chỉ trừ mạng nếu hết hạn mà chuột vẫn còn.
            if (!input.IsClick || Target < 0 || input.CellIndex != Target) return;

            Target = -1;
            AddPoint();
        }
    }
}
