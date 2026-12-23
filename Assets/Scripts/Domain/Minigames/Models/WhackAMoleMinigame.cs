using SecondSpring.Domain.Inventory;
using System.Collections.Generic;
using System;

namespace SecondSpring.Domain.Minigames
{
    public sealed class WhackAMoleMinigame : Minigame
    {
        public enum Outcome { Hit, Miss, Escaped }
        public event Action<int, Outcome> CellResolved;

        private static readonly ItemType[] FertilizerRewards =
        {
            ItemType.FertilizerYield, ItemType.FertilizerSpeed
        };

        public static bool CanReward(ItemType item) => Array.IndexOf(FertilizerRewards, item) >= 0;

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
            var item = FertilizerRewards[_random.Next(FertilizerRewards.Length)];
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
                    int escaped = Target;
                    Target = -1;
                    LoseLife();
                    CellResolved?.Invoke(escaped, Outcome.Escaped);
                }
            }
        }

        protected override void ApplyInput(MinigameInput input)
        {
            // Bấm ô trống không mất mạng. Chỉ trừ mạng nếu hết hạn mà chuột vẫn còn.
            if (!input.IsClick || input.CellIndex is not int cell || cell >= BoardSize * BoardSize) return;
            if (cell != Target)
            {
                CellResolved?.Invoke(cell, Outcome.Miss);
                return;
            }

            Target = -1;
            AddPoint();
            CellResolved?.Invoke(cell, Outcome.Hit);
        }
    }
}
