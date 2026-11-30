using System;

// Điểm gọi nghiệp vụ nhà chính; tổng hợp qua query, không giữ một bản sao ví hoặc đàn để điều khiển.
public sealed class MainHouseFacade
{
    private readonly IFarmingQuery _farming;
    private readonly IAnimalQuery _animals;
    private readonly IWallet _wallet;
    private readonly GameClock _clock;
    private readonly WinConditionManager _winCondition;
    private readonly SaveManager _saveManager;

    // Nối các Model đang chơi; ví và đồng hồ phải là cùng đối tượng đã dùng cho WinConditionManager.
    public MainHouseFacade(IFarmingQuery farming, IAnimalQuery animals, IWallet wallet,
        GameClock clock, WinConditionManager winCondition, SaveManager saveManager)
    {
        _farming = farming ?? throw new ArgumentNullException(nameof(farming));
        _animals = animals ?? throw new ArgumentNullException(nameof(animals));
        _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _winCondition = winCondition ?? throw new ArgumentNullException(nameof(winCondition));
        _saveManager = saveManager ?? throw new ArgumentNullException(nameof(saveManager));
    }

    // Chụp tổng quan tiền, ngày, cây và đàn hiện tại; không dừng đồng hồ hoặc thay tiến độ gameplay.
    public FarmOverviewData GetOverview()
    {
        var overview = new FarmOverviewData {
            Balance = _wallet.Balance,
            MoneyGoal = _winCondition.GetMoneyGoal(),
            MoneyProgress = _winCondition.GetMoneyProgress(),
            CurrentDay = _clock.Day,
            MaxDay = _winCondition.GetMaxDay(),
            RemainingDays = _winCondition.GetRemainingDays(),
            TotalPlotCount = _farming.GetTotalPlotCount(),
            PlantedCropCount = _farming.GetPlantedCropCount(),
            MatureCropCount = _farming.GetMatureCropCount(),
            TotalAnimalCount = _animals.GetTotalAnimalCount()
        };
        // Dựng dictionary mới mỗi lần gọi để giao diện sửa bản tổng hợp không làm đổi dữ liệu đàn.
        foreach (AnimalType type in Enum.GetValues(typeof(AnimalType)))
        {
            overview.AnimalCounts.Add(type, _animals.GetOwnedCount(type));
            overview.AdultCounts.Add(type, _animals.GetAdultCount(type));
            overview.PenCapacities.Add(type, _animals.GetCapacity(type));
        }
        return overview;
    }

    // Đọc tốc độ đang dùng từ đồng hồ chung, kể cả khi nhà chính đang hiển thị kết quả cuối ván.
    public int GetSpeedMultiplier() => _clock.SpeedMultiplier;

    // Đổi tốc độ khi ván còn hoạt động; GameClock chỉ chấp nhận các mức x1, x2 và x5.
    public void SetSpeed(int multiplier)
    {
        if (_winCondition.Status != GameStatus.Playing || _clock.IsStopped) throw new GameNotRunningException("đổi tốc độ");
        if (!_clock.SetSpeed(multiplier)) throw new InvalidActionException("đổi tốc độ", "Chỉ hỗ trợ các mức x1, x2 và x5.");
    }

    // Yêu cầu lưu thủ công; UI xác nhận ghi đè trước khi gọi, SaveManager kiểm tra điều kiện của ván.
    public void SaveGame() => _saveManager.SaveGame();

    // Tải ô lưu và đánh giá lại ván; không tự phát giao dịch hoặc thưởng từ dữ liệu cũ.
    public void LoadGame() => _saveManager.LoadGame();

    // Cho giao diện biết có tệp lưu để bật thao tác tải hoặc hỏi xác nhận ghi đè.
    public bool HasSaveGame() => _saveManager.HasSaveGame();

    // Lấy thông tin ô lưu; null khi chưa có bản lưu, lỗi đọc hoặc dữ liệu lỗi được chuyển tới nơi gọi.
    public (DateTime savedAt, int day, int balance)? GetSaveInfo() => _saveManager.GetSaveInfo();
}
