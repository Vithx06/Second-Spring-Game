using System;

// Thu/khôi phục toàn ván qua các Model; repository chỉ giữ trách nhiệm đọc và ghi một ô lưu.
public sealed class SaveManager
{
    private readonly FarmingService _farming;
    private readonly AnimalPenRegistry _animals;
    private readonly Inventory _inventory;
    private readonly Wallet _wallet;
    private readonly GameClock _clock;
    private readonly MinigameManager _minigames;
    private readonly WinConditionManager _winCondition;
    private readonly ISaveRepository _repository;
    private readonly ShopFacade _shop;
    private readonly Action _onStateRestored;
    private bool _busy;

    // Nối cùng các Model đang chơi; callback dựng lại AnimalService sau tải/rollback như luồng đã thống nhất.
    public SaveManager(FarmingService farming, AnimalPenRegistry animals, Inventory inventory, Wallet wallet,
        GameClock clock, MinigameManager minigames, WinConditionManager winCondition,
        ISaveRepository repository, ShopFacade shop, Action onStateRestored)
    {
        _farming = farming ?? throw new ArgumentNullException(nameof(farming));
        _animals = animals ?? throw new ArgumentNullException(nameof(animals));
        _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _minigames = minigames ?? throw new ArgumentNullException(nameof(minigames));
        _winCondition = winCondition ?? throw new ArgumentNullException(nameof(winCondition));
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _shop = shop ?? throw new ArgumentNullException(nameof(shop));
        _onStateRestored = onStateRestored ?? throw new ArgumentNullException(nameof(onStateRestored));
    }

    // Lưu thủ công khi còn chơi và không ở giữa minigame; tạm dừng đồng hồ trong toàn bộ quá trình ghi.
    public void SaveGame()
    {
        if (_busy) throw new SaveNotAllowedException("Một thao tác lưu hoặc tải khác đang được xử lý.");
        if (_clock.IsStopped || _winCondition.Status != GameStatus.Playing)
            throw new SaveNotAllowedException("Ván đang dừng hoặc đã kết thúc.");
        if (_minigames.ActiveMinigame != null) throw new SaveNotAllowedException("Một lượt minigame đang diễn ra.");
        var clockBefore = _clock.CaptureState();
        _busy = true;
        _clock.Stop();
        try
        {
            var data = CaptureState();
            Validate(data);
            _repository.Write(data);
        }
        finally
        {
            _clock.RestoreState(clockBefore);
            if (_winCondition.Status != GameStatus.Playing) _clock.Stop();
            _busy = false;
        }
    }

    // Tải đủ trạng thái hoặc hoàn nguyên; không phát lại giao dịch, kết toán ngày hay phần thưởng.
    public void LoadGame()
    {
        if (_busy) throw new SaveOperationException("tải", new InvalidOperationException("Another save operation is in progress."));
        var clockBefore = _clock.CaptureState();
        bool wasStopped = _clock.IsStopped;
        var minigameBefore = _minigames.CaptureRuntimeState();
        SaveGame before = null;
        bool restoring = false, loaded = false, unsafeState = false;
        _busy = true;
        _clock.Stop();
        try
        {
            before = CaptureState();
            var data = _repository.Read();
            Validate(data);
            restoring = true;
            RestoreState(data);
            _onStateRestored();
            // Chỉ tiếp tục đồng hồ sau khi các Model đã phục hồi đủ, rồi xét lại kết quả cuối ván.
            _clock.RestoreState(data.Clock);
            _winCondition.EvaluateRestoredState();
            loaded = true;
        }
        catch (Exception error)
        {
            if (restoring)
            {
                try
                {
                    RestoreState(before);
                    _minigames.RestoreRuntimeState(minigameBefore);
                    _onStateRestored();
                }
                catch (Exception rollbackError)
                {
                    unsafeState = true;
                    // Không báo tải thất bại bình thường nếu không thể bảo toàn ván đang chơi.
                    throw new SaveRecoveryException(error, rollbackError);
                }
            }
            // Giữ nguyên loại lỗi đã phân loại; lỗi khôi phục khác vẫn mang theo nguyên nhân gốc.
            if (error is TransactionRollbackException || error is SaveRecoveryException)
            {
                unsafeState = true;
                throw;
            }
            if (error is BusinessException) throw;
            throw new SaveOperationException("tải", error);
        }
        finally
        {
            if (!loaded)
            {
                _clock.RestoreState(clockBefore);
                // Chỉ chạy tiếp khi ván cũ đã được bảo toàn; rollback lỗi phải giữ đồng hồ dừng.
                if (wasStopped || unsafeState) _clock.Stop();
            }
            _busy = false;
        }
    }

    // Kiểm tra ô lưu đã có tệp, không bắt đầu tải hoặc thay đổi ván hiện tại.
    public bool HasSaveGame() => !_busy && _repository.Exists();

    // Đọc thông tin để xác nhận ghi đè; chỉ trả null khi chưa có bản lưu, các lỗi khác được báo cụ thể.
    public (DateTime savedAt, int day, int balance)? GetSaveInfo()
    {
        if (_busy) throw new SaveOperationException("đọc thông tin", new InvalidOperationException("Another save operation is in progress."));
        SaveGame data;
        try { data = _repository.Read(); }
        catch (SaveNotFoundException) { return null; }
        Validate(data);
        return (data.SavedAt, data.Clock.CurrentDay, data.Balance);
    }

    // Chụp bản sao từng phân hệ; snapshot nội bộ còn dùng để rollback khi tải giữa một lượt minigame.
    private SaveGame CaptureState() => new SaveGame {
        SavedAt = DateTime.UtcNow, Plots = _farming.CaptureState(), Pens = _animals.CaptureState(),
        InventoryItems = _inventory.CaptureState(), Balance = _wallet.CaptureState(), Clock = _clock.CaptureState(),
        Minigame = _minigames.CapturePersistentState(), Status = _winCondition.CaptureState(), DailyOrder = _shop.CaptureState()
    };

    // Kiểm tra đầy đủ từng Model và quan hệ thời gian trước khi thay bất kỳ dữ liệu nào của ván đang chơi.
    private void Validate(SaveGame data)
    {
        if (data == null || data.SavedAt == default || data.Plots == null || data.Pens == null || data.InventoryItems == null
            || data.Clock == null || data.Minigame == null || data.DailyOrder == null || data.Balance < 0
            || !Enum.IsDefined(typeof(GameStatus), data.Status))
            throw new InvalidSaveDataException("Thiếu thông tin bắt buộc hoặc có giá trị không hợp lệ.");
        try
        {
            var clock = new GameClock(); clock.RestoreState(data.Clock);
            var inventory = new Inventory(_inventory); inventory.RestoreState(data.InventoryItems);
            var minigames = new MinigameManager(inventory, clock); minigames.RestoreState(data.Minigame);
            _farming.ValidateState(data.Plots);
            _animals.ValidateState(data.Pens);
            _shop.ValidateState(data.DailyOrder, clock.Day);
            long savedHour = (long)data.Clock.CurrentDay * 24 + data.Clock.CurrentHour;
            long invitationHour = (long)data.Minigame.LastProcessedDay * 24 + data.Minigame.LastProcessedHour;
            if (invitationHour > savedHour || (data.Minigame.CurrentInvitation.HasValue && invitationHour != savedHour)
                || data.DailyOrder.Day != data.Clock.CurrentDay || data.Plots.Count != _farming.GetTotalPlotCount()
                || data.Pens.Count != Enum.GetValues(typeof(AnimalType)).Length)
                throw new InvalidSaveDataException("Lịch minigame, đơn hàng hoặc số lượng ô đất/chuồng không khớp bản lưu.");
            foreach (var pen in data.Pens)
            {
                if (pen.FedDay > data.Clock.CurrentDay) throw new InvalidSaveDataException("Ngày cho ăn vượt ngày hiện tại của bản lưu.");
                var definition = _animals.GetPen(pen.AnimalType).Definition;
                if (pen.FedDay == data.Clock.CurrentDay && data.Clock.CurrentHour < definition.FeedStartHour)
                    throw new InvalidSaveDataException("Chuồng được ghi đã ăn trước giờ cho ăn hợp lệ.");
            }
        }
        catch (ArgumentException error) { throw new InvalidSaveDataException("Trạng thái của một phân hệ không hợp lệ.", error); }
    }

    // Khôi phục đồng hồ trước để các Model dùng đúng ngày, giữ dừng cho đến khi toàn ván đã sẵn sàng.
    private void RestoreState(SaveGame data)
    {
        _clock.RestoreState(data.Clock);
        _clock.Stop();
        _farming.RestoreState(data.Plots);
        _animals.RestoreState(data.Pens);
        _inventory.RestoreState(data.InventoryItems);
        _wallet.RestoreState(data.Balance);
        _shop.RestoreState(data.DailyOrder);
        _minigames.RestoreState(data.Minigame);
        _winCondition.RestoreState(data.Status);
    }
}
