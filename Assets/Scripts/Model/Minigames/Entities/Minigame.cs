using System;

// Mẫu phương thức khuôn: lớp cha giữ vòng đời, lớp con chỉ cài luật chơi và cách chọn thưởng.
public abstract class Minigame
{
    private readonly float _durationSeconds = 30;
    private float _remainingSeconds = 30;
    private int _lives = 3;
    private readonly int _rewardQuantity = 3;
    private MinigameStatus _status = MinigameStatus.Ready;

    public MinigameStatus Status => _status;
    public MinigameResult Result { get; private set; }
    public float RemainingSeconds => _remainingSeconds;
    public int Lives => _lives;
    protected int RewardQuantity => _rewardQuantity;

    // Dựng bàn và bắt đầu lượt mới; gọi lại không làm mới thời gian, mạng hoặc kết quả.
    public void StartGame()
    {
        if (_status != MinigameStatus.Ready) return;
        Setup();
        _remainingSeconds = _durationSeconds;
        _status = MinigameStatus.Running;
    }

    // Cập nhật bằng giây thực, độc lập với tốc độ đồng hồ nông trại và không xử lý quá hạn lượt.
    public void Tick(float realDeltaSeconds)
    {
        if (float.IsNaN(realDeltaSeconds) || float.IsInfinity(realDeltaSeconds) || realDeltaSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds));
        if (_status != MinigameStatus.Running || realDeltaSeconds == 0) return;
        // Khoảng cập nhật dài chỉ được xử lý phần thời gian còn lại, không sinh mục tiêu sau giây thứ 30.
        float elapsed = Math.Min(realDeltaSeconds, _remainingSeconds);
        _remainingSeconds = Math.Max(0, _remainingSeconds - elapsed);
        PlayCore(elapsed);
        if (_status != MinigameStatus.Running) return;
        FinishGame(EvaluateResult());
    }

    // Chuyển thao tác cho luật riêng của trò và xét thắng/thua ngay sau thao tác đó.
    public void HandleInput(MinigameInput input)
    {
        if (input == null) throw new ArgumentNullException(nameof(input));
        if (_status != MinigameStatus.Running) return;
        ApplyInput(input);
        if (_status != MinigameStatus.Running) return;
        FinishGame(EvaluateResult());
    }

    // Chốt kết quả một lần; chỉ thắng mới tạo thưởng, hết mạng hoặc hết giờ chưa đạt mục tiêu thì thua.
    private void FinishGame(MinigameStatus status)
    {
        if (_status != MinigameStatus.Running) return;
        if (status != MinigameStatus.Running && status != MinigameStatus.Won && status != MinigameStatus.Lost)
            throw new InvalidOperationException("A running minigame must evaluate to running, won or lost.");
        if (_lives == 0) status = MinigameStatus.Lost;
        // Đạt mục tiêu trong phần thời gian hợp lệ của khoảng cập nhật cuối vẫn được tính thắng.
        else if (_remainingSeconds == 0 && status == MinigameStatus.Running) status = MinigameStatus.Lost;
        if (status == MinigameStatus.Running) return;
        var result = status == MinigameStatus.Won ? BuildReward() : new MinigameResult(false, null, 0);
        if (result == null || result.IsWon != (status == MinigameStatus.Won)
            || (status == MinigameStatus.Won && result.RewardQuantity != _rewardQuantity))
            throw new InvalidOperationException("Minigame result does not match its status or reward quantity.");
        Result = result;
        _status = status;
    }

    // Trừ một mạng khi luật riêng xác định va đá hoặc bỏ lỡ chuột; hết mạng thì thua ngay.
    protected void LoseLife()
    {
        if (_status != MinigameStatus.Running) return;
        _lives--;
        if (_lives == 0) FinishGame(MinigameStatus.Lost);
    }

    // Khởi tạo bàn chơi và các bộ đếm riêng trước khi lượt chuyển sang Running.
    protected abstract void Setup();

    // Cập nhật mục tiêu và sự kiện nội bộ theo phần giây thực hợp lệ của khoảng cập nhật.
    protected abstract void PlayCore(float realDeltaSeconds);

    // Xử lý ô và thao tác đầu vào; lớp con kiểm tra giới hạn ô theo kích thước bàn của mình.
    protected abstract void ApplyInput(MinigameInput input);

    // Trả Running khi chưa đạt mục tiêu, Won hoặc Lost khi luật riêng đã xác định kết quả.
    protected abstract MinigameStatus EvaluateResult();

    // Chọn vật phẩm thưởng của trò khi thắng, dùng RewardQuantity làm số lượng; không nhập kho tại đây.
    protected abstract MinigameResult BuildReward();
}
