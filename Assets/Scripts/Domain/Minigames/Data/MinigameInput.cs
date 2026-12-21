namespace SecondSpring.Domain.Minigames
{
    // Tọa độ tính theo ô, gốc ở góc trên bên trái. Giữ phần lẻ để xác định
    // đúng đường rê qua các ô khi con trỏ di chuyển nhanh hoặc đi chéo.
    public readonly struct MinigameInput
    {
        public double X { get; }
        public double Y { get; }
        public int? CellIndex { get; }
        public int? PreviousCellIndex { get; }
        public bool IsClick { get; }
        public bool IsHover => CellIndex.HasValue;
        public (double X, double Y)? Previous { get; }

        public MinigameInput(double x, double y, bool isClick, (double X, double Y)? previous = null, int boardSize = 10)
        {
            X = x;
            Y = y;
            IsClick = isClick;
            Previous = previous;
            int current = CellAt(x, y, boardSize);
            int last = previous.HasValue ? CellAt(previous.Value.X, previous.Value.Y, boardSize) : -1;
            CellIndex = current < 0 ? null : current;
            PreviousCellIndex = last < 0 ? null : last;
        }

        // Ô ngoài bàn có mã -1. Không làm tròn tọa độ âm về ô đầu tiên.
        internal static int CellAt(double x, double y, int size) =>
            x >= 0 && x < size && y >= 0 && y < size ? (int)y * size + (int)x : -1;
    }
}
