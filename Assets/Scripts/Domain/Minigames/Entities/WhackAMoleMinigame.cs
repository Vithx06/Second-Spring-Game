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
        public int Target { get; private set; }

        public WhackAMoleMinigame(Random random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Target = _random.Next(BoardSize * BoardSize);
        }

        protected override void AdvanceTime(double before, double now)
        {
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

        protected override void HandleInput(MinigameInput input)
        {
            // Bấm ô trống không mất mạng. Chỉ trừ mạng nếu hết hạn mà chuột vẫn còn.
            if (!input.IsClick || Target < 0 || input.CellIndex(BoardSize) != Target) return;

            Target = -1;
            AddPoint();
        }
    }
}
