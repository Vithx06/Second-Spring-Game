using System;

namespace SecondSpring.Domain.Minigames
{
    public sealed class GrassCuttingMinigame : Minigame
    {
        private const int Size = 10;
        private const int RockCount = 10;
        private readonly bool[] _rocks = new bool[Size * Size];
        private readonly bool[] _cut = new bool[Size * Size];
        private int _lastCell = -1;

        // Mỗi đường rê cắt tối đa 11 đường dọc và 11 đường ngang, cộng hai đầu mút.
        private readonly double[] _crossings = new double[2 * (Size + 1) + 2];

        public override MinigameType Type => MinigameType.GrassCutting;
        public override int BoardSize => Size;
        public override int Goal => 72;
        public bool IsRock(int index) => _rocks[index];
        public bool IsCut(int index) => _cut[index];

        public GrassCuttingMinigame(Random random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));

            // Rút từng ô ra khỏi danh sách để luôn có đúng 10 viên đá khác vị trí.
            var cells = new int[Size * Size];
            for (int i = 0; i < cells.Length; i++) cells[i] = i;
            for (int i = 0; i < RockCount; i++)
            {
                int count = cells.Length - i;
                int pick = random.Next(count);
                _rocks[cells[pick]] = true;
                cells[pick] = cells[count - 1];
            }
        }

        protected override void HandleInput(MinigameInput input)
        {
            if (input.Previous.HasValue)
            {
                var start = input.Previous.Value;
                if (input.X != start.X || input.Y != start.Y)
                    Sweep(start.X, start.Y, input.X - start.X, input.Y - start.Y);
            }
            if (IsRunning) Touch(input.CellIndex(Size));
        }

        private void Sweep(double x, double y, double dx, double dy)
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
            if (cell < 0 || _cut[cell]) return;

            if (_rocks[cell]) LoseLife();
            else
            {
                _cut[cell] = true;
                AddPoint();
            }
        }
    }
}
