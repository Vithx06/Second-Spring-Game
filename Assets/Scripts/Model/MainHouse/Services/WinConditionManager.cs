using System;

// Xét số dư hiện tại và hạn ngày; nơi khởi tạo nối BalanceChanged và đăng ký đối tượng nhận thông báo này trước nghiệp vụ khác.
public sealed class WinConditionManager : IGameTimeListener
{
    private readonly int _moneyGoal;
    private readonly int _maxDay;
    private readonly IWallet _wallet;
    private readonly GameClock _clock;
    private readonly Action _cancelActiveGame;
    private GameStatus _status = GameStatus.Playing;
    private bool _endApplied;

    public GameStatus Status => _status;

    // Nối ví, đồng hồ và thao tác hủy trò chơi nhỏ; cho phép điều chỉnh mục tiêu khi cân bằng trò chơi.
    public WinConditionManager(IWallet wallet, GameClock clock, Action cancelActiveGame,
        int moneyGoal = 100000, int maxDay = 365)
    {
        _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _cancelActiveGame = cancelActiveGame ?? throw new ArgumentNullException(nameof(cancelActiveGame));
        if (moneyGoal <= 0) throw new ArgumentOutOfRangeException(nameof(moneyGoal));
        if (maxDay < 1) throw new ArgumentOutOfRangeException(nameof(maxDay));
        _moneyGoal = moneyGoal;
        _maxDay = maxDay;
        EvaluateRestoredState();
    }

    // Xét thắng ngay sau giao dịch, dựa vào số dư thực trong ví chứ không cộng dồn tiền đã từng kiếm.
    public void OnBalanceChanged(int balance)
    {
        if (balance < 0) throw new ArgumentOutOfRangeException(nameof(balance));
        if (_status != GameStatus.Playing) return;
        // Quá hạn phải thua dù ví vừa đủ tiền; tiền kiếm sau ngày cuối không được tính thắng.
        if (!CheckFailure(_clock.Day)) CheckVictory();
    }

    // Xét hạn khi vừa sang ngày mới; đăng ký trước nghiệp vụ khác để dừng ván ngay tại 00:00 ngày 366.
    public void OnDayChanged(int day)
    {
        if (day < 1 || day != _clock.Day) throw new ArgumentOutOfRangeException(nameof(day));
        if (_status != GameStatus.Playing) return;
        if (!CheckFailure(day)) CheckVictory();
    }

    // Nhận thông báo thời gian; điều kiện tiền/ngày không phụ thuộc số giờ trong ván đã trôi trong khoảng cập nhật.
    public void OnTimeElapsed(float elapsedGameHours)
    {
        if (float.IsNaN(elapsedGameHours) || float.IsInfinity(elapsedGameHours) || elapsedGameHours < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsedGameHours));
    }

    // Không kết thúc ván theo từng giờ; hạn ngày do OnDayChanged kiểm tra, tiền do BalanceChanged kiểm tra.
    public void OnHourChanged(int day, int hour) { }

    // Chốt thua khi ngày hiện tại đã vượt hạn; ngày 365 vẫn là ngày chơi hợp lệ.
    private bool CheckFailure(int day)
    {
        if (day <= _maxDay) return false;
        _status = GameStatus.Lost;
        ApplyEndState();
        return true;
    }

    // Chốt thắng khi số dư hiện tại đạt mục tiêu trong hạn, không dựa vào tổng thu nhập lịch sử.
    private bool CheckVictory()
    {
        if (_clock.Day > _maxDay || _wallet.Balance < _moneyGoal) return false;
        _status = GameStatus.Won;
        ApplyEndState();
        return true;
    }

    // Dừng đồng hồ và hủy trò chơi nhỏ một lần cho trạng thái kết thúc hiện tại, kể cả sau khi tải ván.
    private void ApplyEndState()
    {
        if (_endApplied) return;
        _endApplied = true;
        _clock.Stop();
        _cancelActiveGame();
    }

    // Trả mục tiêu số dư để nhà chính hiển thị cùng tiến độ tiền.
    public int GetMoneyGoal() => _moneyGoal;

    // Trả ngày cuối còn được chơi, mặc định là 365.
    public int GetMaxDay() => _maxDay;

    // Trả tiến độ từ 0 đến 1; số dư vượt mục tiêu vẫn hiển thị tối đa 100%.
    public float GetMoneyProgress() => Math.Min(1f, (float)_wallet.Balance / _moneyGoal);

    // Đếm số ngày chơi còn lại có tính ngày hiện tại: ngày 1 còn 365, ngày 365 còn 1, ngày 366 còn 0.
    public int GetRemainingDays() => _clock.Day > _maxDay ? 0 : _maxDay - _clock.Day + 1;

    // Chụp riêng trạng thái ván; ví và thời gian do các mô hình tương ứng cung cấp dữ liệu lưu.
    public GameStatus CaptureState() => _status;

    // Khôi phục kiểu liệt kê im lặng; SaveManager sẽ gọi EvaluateRestoredState sau khi phục hồi đủ ví và đồng hồ.
    public void RestoreState(GameStatus data)
    {
        if (!Enum.IsDefined(typeof(GameStatus), data)) throw new ArgumentException("Invalid game status.");
        _status = data;
        _endApplied = false;
    }

    // Sau tải, giữ kết quả đã chốt hoặc xét lại ván đang chơi theo hạn ngày và số dư vừa khôi phục.
    public void EvaluateRestoredState()
    {
        if (_status != GameStatus.Playing)
        {
            ApplyEndState();
            return;
        }
        if (!CheckFailure(_clock.Day)) CheckVictory();
    }
}
