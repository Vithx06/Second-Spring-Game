using System;
using System.Collections.Generic;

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
    public bool SaveGame()
    {
        if (_busy || _clock.IsStopped || _winCondition.Status != GameStatus.Playing || _minigames.ActiveMinigame != null) return false;
        var clockBefore = _clock.CaptureState();
        _busy = true;
        _clock.Stop();
        try { return _repository.Write(CaptureState()); }
        finally
        {
            _clock.RestoreState(clockBefore);
            if (_winCondition.Status != GameStatus.Playing) _clock.Stop();
            _busy = false;
        }
    }

    // Tải đủ trạng thái hoặc hoàn nguyên; không phát lại giao dịch, kết toán ngày hay phần thưởng.
    public bool LoadGame()
    {
        if (_busy) return false;
        var clockBefore = _clock.CaptureState();
        bool wasStopped = _clock.IsStopped;
        var minigameBefore = _minigames.CaptureRuntimeState();
        SaveGame before = null;
        bool restoring = false, loaded = false;
        _busy = true;
        _clock.Stop();
        try
        {
            before = CaptureState();
            var data = _repository.Read();
            if (!Validate(data)) return false;
            restoring = true;
            RestoreState(data);
            _onStateRestored();
            // Chỉ tiếp tục đồng hồ sau khi các Model đã phục hồi đủ, rồi xét lại kết quả cuối ván.
            _clock.RestoreState(data.Clock);
            _winCondition.EvaluateRestoredState();
            loaded = true;
            return true;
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
                    // Không báo tải thất bại bình thường nếu không thể bảo toàn ván đang chơi.
                    throw new InvalidOperationException("Save load rollback failed.", new AggregateException(error, rollbackError));
                }
            }
            return false;
        }
        finally
        {
            if (!loaded)
            {
                _clock.RestoreState(clockBefore);
                if (wasStopped) _clock.Stop();
            }
            _busy = false;
        }
    }

    // Kiểm tra ô lưu đã có tệp, không bắt đầu tải hoặc thay đổi ván hiện tại.
    public bool HasSaveGame() => !_busy && _repository.Exists();

    // Đọc thời điểm lưu, ngày và tiền để giao diện xác nhận ghi đè; trả null nếu dữ liệu không hợp lệ.
    public (DateTime savedAt, int day, int balance)? GetSaveInfo()
    {
        if (_busy) return null;
        var data = _repository.Read();
        return Validate(data) ? (data.SavedAt, data.Clock.CurrentDay, data.Balance) : ((DateTime, int, int)?)null;
    }

    // Chụp bản sao từng phân hệ; snapshot nội bộ còn dùng để rollback khi tải giữa một lượt minigame.
    private SaveGame CaptureState() => new SaveGame {
        SavedAt = DateTime.UtcNow, Plots = _farming.CaptureState(), Pens = _animals.CaptureState(),
        InventoryItems = _inventory.CaptureState(), Balance = _wallet.CaptureState(), Clock = _clock.CaptureState(),
        Minigame = _minigames.CapturePersistentState(), Status = _winCondition.CaptureState(), DailyOrder = _shop.CaptureState()
    };

    // Kiểm tra cấu trúc và quan hệ thời gian trước khi áp; mỗi Model tiếp tục kiểm tra luật riêng lúc RestoreState.
    private bool Validate(SaveGame data)
    {
        if (data == null || data.SavedAt == default || data.Plots == null || data.Pens == null || data.InventoryItems == null
            || data.Clock == null || data.Minigame == null || data.DailyOrder == null || data.Balance < 0
            || !Enum.IsDefined(typeof(GameStatus), data.Status)) return false;
        try
        {
            var clock = new GameClock(); clock.RestoreState(data.Clock);
            var inventory = new Inventory(_inventory); inventory.RestoreState(data.InventoryItems);
            var minigames = new MinigameManager(inventory, clock); minigames.RestoreState(data.Minigame);
            long savedHour = (long)data.Clock.CurrentDay * 24 + data.Clock.CurrentHour;
            long invitationHour = (long)data.Minigame.LastProcessedDay * 24 + data.Minigame.LastProcessedHour;
            if (invitationHour > savedHour || (data.Minigame.CurrentInvitation.HasValue && invitationHour != savedHour)
                || data.DailyOrder.Day != data.Clock.CurrentDay || data.Plots.Count != _farming.GetTotalPlotCount()
                || data.Pens.Count != Enum.GetValues(typeof(AnimalType)).Length) return false;
            var plots = new HashSet<int>();
            foreach (var plot in data.Plots) if (plot == null || !plots.Add(plot.Id)) return false;
            var types = new HashSet<AnimalType>();
            var ids = new HashSet<int>();
            foreach (var pen in data.Pens)
            {
                if (pen == null || !Enum.IsDefined(typeof(AnimalType), pen.AnimalType) || !types.Add(pen.AnimalType)
                    || pen.Animals == null || pen.StoredProducts == null || pen.FedDay < 0 || pen.FedDay > data.Clock.CurrentDay) return false;
                var definition = _animals.GetPen(pen.AnimalType).Definition;
                if (pen.FedDay == data.Clock.CurrentDay && data.Clock.CurrentHour < definition.FeedStartHour) return false;
                foreach (var animal in pen.Animals) if (animal == null || !ids.Add(animal.Id)) return false;
            }
            return true;
        }
        catch (ArgumentException) { return false; }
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
