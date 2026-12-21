namespace SecondSpring.Domain.Minigames
{
    // Tọa độ tính theo ô, gốc ở góc trên bên trái. Giữ phần lẻ để xác định
    // đúng đường rê qua các ô khi con trỏ di chuyển nhanh hoặc đi chéo.
    public readonly struct MinigameInput
    {
        public double X { get; }
        public double Y { get; }
        public bool IsClick { get; }
        public (double X, double Y)? Previous { get; }

        public MinigameInput(double x, double y, bool isClick, (double X, double Y)? previous = null)
        {
            X = x;
            Y = y;
            IsClick = isClick;
            Previous = previous;
        }

        // Ô ngoài bàn có mã -1. Không làm tròn tọa độ âm về ô đầu tiên.
        public int CellIndex(int size) => CellAt(X, Y, size);

        internal static int CellAt(double x, double y, int size) =>
            x >= 0 && x < size && y >= 0 && y < size ? (int)y * size + (int)x : -1;
    }
}
