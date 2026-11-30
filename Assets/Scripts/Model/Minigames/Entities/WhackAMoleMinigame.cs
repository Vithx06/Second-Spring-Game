using System;
using System.Collections.Generic;

public sealed class WhackAMoleMinigame : Minigame
{
    private readonly int _targetHits = 20;
    private readonly int _cellCount = 9;
    private readonly float _spawnIntervalSeconds = 1;
    private readonly float _targetLifetimeSeconds = 0.5f;
    private float _timeUntilNextSpawn;
    private float _targetRemainingSeconds;
    private int _hits;
    private readonly HashSet<int> _activeTargets = new HashSet<int>();
    private readonly IReadOnlyList<ItemType> _fertilizerRewards = Array.AsReadOnly(new[] {
        ItemType.YieldBoostFertilizer, ItemType.GrowthBoostFertilizer
    });
    private readonly Random _random;

    public int Hits => _hits;
    public int TargetHits => _targetHits;
    // Trả bản sao chỉ đọc để giao diện không tự thêm hoặc xóa mục tiêu đang chơi.
    public IReadOnlyCollection<int> ActiveTargets => new List<int>(_activeTargets).AsReadOnly();

    // Tạo lượt đập chuột; cho phép truyền nguồn ngẫu nhiên để kiểm tra vị trí và thưởng có thể lặp lại.
    public WhackAMoleMinigame(Random random = null)
    {
        _random = random ?? new Random();
    }

    // Bắt đầu bàn 3 x 3 trống, chưa có điểm; mục tiêu đầu xuất hiện sau một giây thực.
    protected override void Setup()
    {
        _hits = 0;
        _activeTargets.Clear();
        _timeUntilNextSpawn = _spawnIntervalSeconds;
        _targetRemainingSeconds = 0;
    }

    // Đi qua từng mốc sinh/hết hạn trong khoảng cập nhật để thời gian cập nhật dài không bỏ sót lần mất mạng.
    protected override void PlayCore(float realDeltaSeconds)
    {
        float remaining = realDeltaSeconds;
        while (remaining > 0 && Status == MinigameStatus.Running)
        {
            float step = Math.Min(remaining, _timeUntilNextSpawn);
            if (_activeTargets.Count > 0) step = Math.Min(step, _targetRemainingSeconds);
            _timeUntilNextSpawn = Math.Max(0, _timeUntilNextSpawn - step);
            if (_activeTargets.Count > 0) _targetRemainingSeconds = Math.Max(0, _targetRemainingSeconds - step);
            remaining = Math.Max(0, remaining - step);

            // Mục tiêu sống đúng 0,5 giây; hết hạn chỉ trừ một mạng rồi bỏ khỏi bàn.
            if (_activeTargets.Count > 0 && _targetRemainingSeconds == 0)
            {
                _activeTargets.Clear();
                LoseLife();
                if (Status != MinigameStatus.Running) return;
            }
            if (_timeUntilNextSpawn == 0)
            {
                // Không sinh thêm ở đúng hạn cuối, vì lượt không còn thời gian nhận thao tác.
                if (remaining == 0 && RemainingSeconds == 0) return;
                _activeTargets.Add(_random.Next(_cellCount));
                _targetRemainingSeconds = _targetLifetimeSeconds;
                _timeUntilNextSpawn = _spawnIntervalSeconds;
            }
        }
    }

    // Chỉ đếm một lần khi bấm trúng mục tiêu đang còn sống; bấm trống, ô ngoài bàn hoặc rê không bị phạt.
    protected override void ApplyInput(MinigameInput input)
    {
        if (!input.IsClick || !input.CellIndex.HasValue || input.CellIndex.Value < 0 || input.CellIndex.Value >= _cellCount) return;
        if (!_activeTargets.Remove(input.CellIndex.Value)) return;
        _hits++;
        // Đập trúng kết thúc mục tiêu hiện tại nhưng giữ nguyên lịch sinh mỗi giây, không sinh bù ngay.
        _targetRemainingSeconds = 0;
    }

    // Đập đủ 20 con thì thắng ngay; hết mạng và hết thời gian do lớp cha quản lý.
    protected override MinigameStatus EvaluateResult() =>
        _hits >= _targetHits ? MinigameStatus.Won : MinigameStatus.Running;

    // Chọn đều một trong hai loại phân (50/50), thưởng 3 đơn vị cùng loại và chưa tự nhập kho.
    protected override MinigameResult BuildReward() =>
        new MinigameResult(true, _fertilizerRewards[_random.Next(_fertilizerRewards.Count)], RewardQuantity);
}
