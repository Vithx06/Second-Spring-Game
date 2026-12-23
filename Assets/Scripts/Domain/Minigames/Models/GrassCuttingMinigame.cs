using SecondSpring.Domain.Inventory;
using System.Collections.Generic;
using System;

namespace SecondSpring.Domain.Minigames
{
    public sealed class GrassCuttingMinigame : Minigame
    {
        private static readonly ItemType[] FeedRewards =
        {
            ItemType.PoultryFeed, ItemType.LivestockFeed, ItemType.FishFeed
        };

        public static bool CanReward(ItemType item) => Array.IndexOf(FeedRewards, item) >= 0;

        private const int Size = 10;
        private const int RockCount = 10;
        private readonly HashSet<int> _rocks = new HashSet<int>();
        private readonly HashSet<int> _cut = new HashSet<int>();
        private readonly Random _random;
        public IReadOnlyCollection<int> Rocks => _rocks;
        public IReadOnlyCollection<int> CutCells => _cut;
        public float CutRatio => (float)_cut.Count / (Size * Size - RockCount);
        private int _lastCell = -1;

        // Mỗi đường rê cắt tối đa 11 đường dọc và 11 đường ngang, cộng hai đầu mút.
        private readonly double[] _crossings = new double[2 * (Size + 1) + 2];

        public override MinigameType Type => MinigameType.GrassCutting;
        public override int BoardSize => Size;
        public override int Goal => 72;
        public bool IsRock(int index) => _rocks.Contains(index);
        public bool IsCut(int index) => _cut.Contains(index);
        public event Action<int> RockTouched;

        public GrassCuttingMinigame(Random random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        protected override void Setup()
        {
            // Rút từng ô ra khỏi danh sách để luôn có đúng 10 viên đá khác vị trí.
            var cells = new int[Size * Size];
            for (int i = 0; i < cells.Length; i++) cells[i] = i;
            for (int i = 0; i < RockCount; i++)
            {
                int count = cells.Length - i;
                int pick = _random.Next(count);
                _rocks.Add(cells[pick]);
                cells[pick] = cells[count - 1];
            }
        }

        // Cỏ và đá đứng yên, chỉ thao tác rê chuột làm thay đổi bàn.
        protected override void PlayCore(float realDeltaSeconds) { }

        protected override MinigameStatus EvaluateResult() =>
            CutRatio >= .8f ? MinigameStatus.Won :
            Lives == 0 || Remaining <= 0 ? MinigameStatus.Lost : MinigameStatus.Running;

        protected override MinigameResult BuildReward()
        {
            var item = FeedRewards[_random.Next(FeedRewards.Length)];
            return new MinigameResult(this, item, RewardQuantity);
        }

        protected override void ApplyInput(MinigameInput input)
        {
            if (input.Previous.HasValue)
            {
                var start = input.Previous.Value;
                if (input.X != start.X || input.Y != start.Y)
                    CutAlongPath(start.X, start.Y, input.X - start.X, input.Y - start.Y);
            }
            if (IsRunning) Touch(input.CellIndex ?? -1);
        }

        private void CutAlongPath(double x, double y, double dx, double dy)
        {
            // Chia đường rê tại các biên ô. Cách này vẫn xét được đường rê
            // đi xuyên bàn khi cả điểm đầu lẫn điểm cuối đều ở ngoài.
            int count = 0;
            _crossings[count++] = 0;
            for (int edge = 0; edge <= Size; edge++)
            {
                if (dx != 0) AddCrossing((edge - x) / dx, ref count);
                if (dy != 0) AddCrossing((edge - y) / dy, ref count);
            }
            _crossings[count++] = 1;
            Array.Sort(_crossings, 0, count);

            // Lấy điểm giữa mỗi đoạn. Khi đi qua góc, bỏ qua đoạn có độ dài bằng 0.
            for (int i = 1; i < count && IsRunning; i++)
            {
                double left = _crossings[i - 1], right = _crossings[i];
                if (right - left < 1e-12) continue;
                double t = (left + right) / 2;
                Touch(MinigameInput.CellAt(x + dx * t, y + dy * t, Size));
            }
        }

        private void AddCrossing(double t, ref int count)
        {
            if (t > 0 && t < 1) _crossings[count++] = t;
        }

        private void Touch(int cell)
        {
            // Đứng yên trên đá chỉ mất một mạng. Rời ô rồi quay lại tính lần chạm mới.
            if (_lastCell == cell) return;
            _lastCell = cell;
            if (cell < 0 || cell >= Size * Size || _cut.Contains(cell)) return;

            if (_rocks.Contains(cell))
            {
                LoseLife();
                RockTouched?.Invoke(cell);
            }
            else
            {
                _cut.Add(cell);
                AddPoint();
            }
        }
    }
}
