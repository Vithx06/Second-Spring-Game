using System;
using System.Collections.Generic;

public sealed class GrassCuttingMinigame : Minigame
{
    private readonly int _rows = 10;
    private readonly int _columns = 10;
    private readonly int _rockCount = 10;
    private readonly HashSet<int> _rocks = new HashSet<int>();
    private readonly HashSet<int> _cutCells = new HashSet<int>();
    private int _initialGrassCount;
    private readonly float _targetRatio = 0.8f;
    private int? _lastRock;
    private readonly IReadOnlyList<ItemType> _feedRewards = Array.AsReadOnly(new[] {
        ItemType.PoultryFeed, ItemType.LivestockFeed, ItemType.FishFeed
    });
    private readonly Random _random;

    // Trả bản sao chỉ đọc để giao diện không thể sửa bàn hoặc tăng số cỏ đã cắt từ bên ngoài.
    public IReadOnlyCollection<int> Rocks => new List<int>(_rocks).AsReadOnly();
    public IReadOnlyCollection<int> CutCells => new List<int>(_cutCells).AsReadOnly();
    public float CutRatio => _initialGrassCount == 0 ? 0 : (float)_cutCells.Count / _initialGrassCount;

    // Tạo lượt cắt cỏ; cho phép truyền nguồn ngẫu nhiên để kiểm tra bàn và phần thưởng có thể lặp lại.
    public GrassCuttingMinigame(Random random = null)
    {
        _random = random ?? new Random();
    }

    // Dựng bàn 100 ô với đúng 10 đá khác nhau, còn lại 90 cỏ chưa cắt.
    protected override void Setup()
    {
        _rocks.Clear();
        _cutCells.Clear();
        _lastRock = null;
        int cellCount = _rows * _columns;
        var cells = new int[cellCount];
        for (int i = 0; i < cellCount; i++) cells[i] = i;
        // Xáo trộn từng phần bằng cách hoán đổi các ô: lấy 10 ô không trùng, không cần bốc lại khi gặp ô đã chọn.
        for (int i = 0; i < _rockCount; i++)
        {
            int chosen = _random.Next(i, cellCount);
            int cell = cells[chosen];
            cells[chosen] = cells[i];
            cells[i] = cell;
            _rocks.Add(cell);
        }
        _initialGrassCount = cellCount - _rocks.Count;
    }

    // Cỏ và đá không tự di chuyển; lớp cha đã cập nhật thời gian thực và xét hết giờ.
    protected override void PlayCore(float realDeltaSeconds) { }

    // Cắt theo thao tác rê hợp lệ; ra ngoài bàn hoặc ngừng rê thì kết thúc lần tiếp xúc đá hiện tại.
    protected override void ApplyInput(MinigameInput input)
    {
        int cellCount = _rows * _columns;
        if (!input.IsHover || !input.CellIndex.HasValue || input.CellIndex.Value < 0 || input.CellIndex.Value >= cellCount)
        {
            _lastRock = null;
            return;
        }
        int toCell = input.CellIndex.Value;
        // Không nối đường xuyên bàn khi ô trước ở ngoài bàn hoặc chưa có vị trí trước đó.
        int fromCell = input.PreviousCellIndex.HasValue && input.PreviousCellIndex.Value >= 0
            && input.PreviousCellIndex.Value < cellCount ? input.PreviousCellIndex.Value : toCell;
        CutAlongPath(fromCell, toCell);
    }

    // Thắng khi cắt ít nhất 80% của 90 ô cỏ, tương ứng 72 ô; lớp cha quyết định thua do giờ hoặc mạng.
    protected override MinigameStatus EvaluateResult() =>
        CutRatio >= _targetRatio ? MinigameStatus.Won : MinigameStatus.Running;

    // Chọn một trong ba loại thức ăn, thưởng đúng 3 đơn vị; bộ điều phối sẽ quản lý việc nhận vào kho.
    protected override MinigameResult BuildReward() =>
        new MinigameResult(true, _feedRewards[_random.Next(_feedRewards.Count)], RewardQuantity);

    // Duyệt các ô đường thẳng nối tâm ô trước và ô hiện tại đi qua, theo đúng thứ tự di chuyển.
    private void CutAlongPath(int fromCell, int toCell)
    {
        int column = fromCell % _columns, row = fromCell / _columns;
        int targetColumn = toCell % _columns, targetRow = toCell / _columns;
        int distanceX = Math.Abs(targetColumn - column), distanceY = Math.Abs(targetRow - row);
        int stepX = Math.Sign(targetColumn - column), stepY = Math.Sign(targetRow - row);
        int crossedX = 0, crossedY = 0;
        while (Status == MinigameStatus.Running)
        {
            int cell = row * _columns + column;
            if (_rocks.Contains(cell))
            {
                // Một lần rê giữ trên cùng đá chỉ mất một mạng; sang ô khác rồi quay lại sẽ mất tiếp.
                if (_lastRock != cell) LoseLife();
                _lastRock = cell;
            }
            else
            {
                _lastRock = null;
                _cutCells.Add(cell);
            }
            // Dừng ngay khi đủ cỏ hoặc hết mạng, không xử lý đá/cỏ nằm sau điểm kết thúc trên đường rê.
            if (Status != MinigameStatus.Running || CutRatio >= _targetRatio || (column == targetColumn && row == targetRow)) return;
            // So sánh mốc vượt biên ô theo hai trục bằng số nguyên, không phụ thuộc tốc độ chuột.
            int boundaryX = (2 * crossedX + 1) * distanceY;
            int boundaryY = (2 * crossedY + 1) * distanceX;
            if (boundaryX == boundaryY)
            {
                // Đi đúng qua góc thì sang ô chéo; hai ô chỉ chạm tại góc không được tính là đi vào.
                column += stepX; row += stepY;
                crossedX++; crossedY++;
            }
            else if (boundaryX < boundaryY)
            {
                column += stepX;
                crossedX++;
            }
            else
            {
                row += stepY;
                crossedY++;
            }
        }
    }
}
