using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

// Điều phối lời mời theo giờ game, lượt chơi theo giây thực và phần thưởng qua kho chung.
public sealed class MinigameManager : IGameTimeListener
{
    private readonly int _grassCuttingHour = 6;
    private readonly int _whackAMoleHour = 18;
    private MinigameType? _currentInvitation;
    private Minigame _activeMinigame;
    private readonly Dictionary<ItemType, int> _pendingRewards = new Dictionary<ItemType, int>();
    private readonly IReadOnlyDictionary<ItemType, int> _rewardsView;
    private readonly IInventory _inventory;
    private readonly GameClock _clock;
    private readonly Random _random;
    private int _lastProcessedDay;
    private int _lastProcessedHour = -1;

    public MinigameType? CurrentInvitation => _currentInvitation;
    public Minigame ActiveMinigame => _activeMinigame;
    public MinigameResult LastResult { get; private set; }
    public IReadOnlyDictionary<ItemType, int> PendingRewards => _rewardsView;

    // Nối kho, đồng hồ chung và nguồn ngẫu nhiên; không xử lý gameplay khi đồng hồ đã dừng.
    public MinigameManager(IInventory inventory, GameClock clock, Random random = null)
    {
        _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _random = random ?? new Random();
        _rewardsView = new ReadOnlyDictionary<ItemType, int>(_pendingRewards);
    }

    // Hết hạn lời mời cũ khi sang giờ mới, rồi mời đúng trò nếu hiện không có lượt đang chơi.
    public void OnHourChanged(int day, int hour)
    {
        if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
        if (hour < 0 || hour > 23) throw new ArgumentOutOfRangeException(nameof(hour));
        if (_clock.IsStopped) return;
        long currentHour = (long)day * 24 + hour;
        long processedHour = (long)_lastProcessedDay * 24 + _lastProcessedHour;
        // Không phát lại lời mời đã từ chối hoặc đã nhận khi callback giờ bị gọi lặp.
        if (currentHour <= processedHour) return;
        _lastProcessedDay = day;
        _lastProcessedHour = hour;
        _currentInvitation = null;
        if (_activeMinigame != null) return;
        if (hour == _grassCuttingHour) _currentInvitation = MinigameType.GrassCutting;
        else if (hour == _whackAMoleHour) _currentInvitation = MinigameType.WhackAMole;
    }

    // Từ chối lời mời hiện tại mà không thay mốc giờ đã xử lý hoặc phần thưởng chờ nhận.
    public void DeclineInvitation()
    {
        if (_clock.IsStopped) throw new GameNotRunningException("từ chối minigame");
        _currentInvitation = null;
    }

    // Chỉ bắt đầu đúng trò đang được mời và không mở hai lượt đồng thời.
    public void StartSelected(MinigameType type)
    {
        if (_clock.IsStopped) throw new GameNotRunningException("bắt đầu minigame");
        if (_activeMinigame != null) throw new MinigameUnavailableException(type, "Một lượt minigame khác đang diễn ra.");
        if (_currentInvitation != type) throw new MinigameUnavailableException(type, "Không có lời mời phù hợp hoặc lời mời đã hết hạn.");
        Minigame game;
        switch (type)
        {
            case MinigameType.GrassCutting: game = new GrassCuttingMinigame(_random); break;
            case MinigameType.WhackAMole: game = new WhackAMoleMinigame(_random); break;
            default: throw new MinigameUnavailableException(type, "Loại minigame không được hỗ trợ.");
        }
        game.StartGame();
        _activeMinigame = game;
        _currentInvitation = null;
        LastResult = null;
    }

    // Cập nhật lượt bằng giây thực; thu kết quả ngay khi lượt kết thúc do thời gian hoặc mất mạng.
    public void Tick(float realDeltaSeconds)
    {
        if (float.IsNaN(realDeltaSeconds) || float.IsInfinity(realDeltaSeconds) || realDeltaSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds));
        if (_clock.IsStopped || _activeMinigame == null) return;
        _activeMinigame.Tick(realDeltaSeconds);
        if (_activeMinigame.Result != null) ApplyResult(_activeMinigame.Result);
    }

    // Chuyển thao tác tới lượt đang chơi và thu kết quả ngay nếu thao tác vừa đạt mục tiêu.
    public void HandleInput(MinigameInput input)
    {
        if (input == null) throw new ArgumentNullException(nameof(input));
        if (_clock.IsStopped || _activeMinigame == null) return;
        _activeMinigame.HandleInput(input);
        if (_activeMinigame.Result != null) ApplyResult(_activeMinigame.Result);
    }

    // Nhận tối đa phần kho còn chứa của một loại thưởng, giữ phần dư để nhận ở lần sau.
    public void ClaimReward(ItemType itemType)
    {
        if (_clock.IsStopped) throw new GameNotRunningException("nhận thưởng minigame");
        if (!_pendingRewards.TryGetValue(itemType, out int pending))
            throw new InvalidActionException("nhận thưởng minigame", "Không có phần thưởng loại này đang chờ nhận.");
        int quantity = Math.Min(pending, _inventory.GetRemainingCapacity(itemType));
        if (quantity <= 0 || !_inventory.TryAdd(itemType, quantity))
            throw new InventoryFullException(itemType, pending, _inventory.GetRemainingCapacity(itemType));
        if (quantity == pending) _pendingRewards.Remove(itemType);
        else _pendingRewards[itemType] = pending - quantity;
    }

    // Ghi nhận một kết quả duy nhất; chỉ cộng thưởng khi thắng và không tự chuyển thưởng vào kho.
    private void ApplyResult(MinigameResult result)
    {
        if (result.IsWon)
        {
            ItemType item = result.RewardItem.Value;
            _pendingRewards.TryGetValue(item, out int pending);
            // Kiểm tra trước khi bỏ lượt để không làm mất thưởng nếu bộ đếm vượt giới hạn int.
            if (result.RewardQuantity > int.MaxValue - pending) throw new OverflowException("Pending reward count is too large.");
            _pendingRewards[item] = pending + result.RewardQuantity;
        }
        LastResult = result;
        // Bỏ tham chiếu lượt đã thu kết quả để Tick hoặc input tiếp theo không thể cộng lại thưởng.
        _activeMinigame = null;
    }

    // Nhận callback giờ game nhưng không dùng nó để chạy bộ đếm 30 giây thực của minigame.
    public void OnTimeElapsed(float elapsedGameHours)
    {
        if (float.IsNaN(elapsedGameHours) || float.IsInfinity(elapsedGameHours) || elapsedGameHours < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsedGameHours));
    }

    // Xóa lời mời của ngày cũ khi qua 00:00; lời mời mới chỉ do OnHourChanged phát đúng lịch.
    public void OnDayChanged(int day)
    {
        if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
        if (_clock.IsStopped) return;
        if (day > _lastProcessedDay) _currentInvitation = null;
    }

    // Hủy lượt và lời mời khi ván nông trại kết thúc, không tạo kết quả thua hoặc thưởng cho lượt bị hủy.
    public void CancelActiveGame()
    {
        _activeMinigame = null;
        _currentInvitation = null;
    }

    // Chụp lời mời, mốc giờ và bản sao thưởng chờ nhận; không cho lưu giữa một lượt minigame.
    public MinigameSaveData CaptureState()
    {
        if (_activeMinigame != null) throw new InvalidOperationException("Cannot save during an active minigame.");
        return CapturePersistentState();
    }

    // Snapshot nội bộ để hoàn nguyên nếu tải lỗi; không ghi tiến độ lượt đang chạy vào JSON.
    internal MinigameSaveData CapturePersistentState()
    {
        return new MinigameSaveData {
            CurrentInvitation = _currentInvitation, LastProcessedDay = _lastProcessedDay,
            LastProcessedHour = _lastProcessedHour, PendingRewards = new Dictionary<ItemType, int>(_pendingRewards)
        };
    }

    // Giữ tham chiếu lượt hiện tại trong bộ nhớ khi tải, để dữ liệu lỗi không làm mất lượt đang chơi.
    internal (Minigame game, MinigameResult result) CaptureRuntimeState() => (_activeMinigame, LastResult);

    // Chỉ phục vụ rollback trong cùng lần tải; không dựng lượt mới hoặc phát lại thưởng.
    internal void RestoreRuntimeState((Minigame game, MinigameResult result) state)
    {
        _activeMinigame = state.game;
        LastResult = state.result;
    }

    // Kiểm tra toàn bộ dữ liệu rồi khôi phục im lặng, không phát lại lời mời hoặc cộng thưởng từ kết quả cũ.
    public void RestoreState(MinigameSaveData data)
    {
        if (data == null || data.PendingRewards == null
            || (data.CurrentInvitation.HasValue && !Enum.IsDefined(typeof(MinigameType), data.CurrentInvitation.Value)))
            throw new ArgumentException("Invalid minigame save.");
        bool noHourProcessed = data.LastProcessedDay == 0 && data.LastProcessedHour == -1;
        if (!noHourProcessed && (data.LastProcessedDay < 1 || data.LastProcessedHour < 0 || data.LastProcessedHour > 23))
            throw new ArgumentException("Invalid invitation time.");
        if (data.CurrentInvitation.HasValue && (noHourProcessed || data.LastProcessedHour !=
            (data.CurrentInvitation.Value == MinigameType.GrassCutting ? _grassCuttingHour : _whackAMoleHour)))
            throw new ArgumentException("Invitation does not match its scheduled hour.");
        var pending = new Dictionary<ItemType, int>();
        foreach (var pair in data.PendingRewards)
        {
            // Chỉ thức ăn và hai loại phân là thưởng minigame; loại vật phẩm khác là dữ liệu lưu lỗi.
            bool allowed = pair.Key == ItemType.PoultryFeed || pair.Key == ItemType.LivestockFeed || pair.Key == ItemType.FishFeed
                || pair.Key == ItemType.YieldBoostFertilizer || pair.Key == ItemType.GrowthBoostFertilizer;
            if (!allowed || pair.Value <= 0) throw new ArgumentException("Invalid pending minigame reward.");
            pending.Add(pair.Key, pair.Value);
        }
        _activeMinigame = null;
        LastResult = null;
        _currentInvitation = data.CurrentInvitation;
        _lastProcessedDay = data.LastProcessedDay;
        _lastProcessedHour = data.LastProcessedHour;
        _pendingRewards.Clear();
        foreach (var pair in pending) _pendingRewards.Add(pair.Key, pair.Value);
    }
}
