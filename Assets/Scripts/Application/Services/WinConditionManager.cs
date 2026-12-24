using SecondSpring.Domain.Wallet;
using System;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    public sealed class WinConditionManager : IGameTimeListener, IDisposable
    {
        private readonly GameClock _clock;
        private readonly IWallet _wallet;
        public int MoneyGoal { get; }
        public GameStatus Status { get; private set; }
        public event Action Finished;

        public WinConditionManager(GameClock clock, IWallet wallet)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            MoneyGoal = clock.Settings.MoneyGoal;
            _clock.Subscribe(this);
            _wallet.BalanceChanged += OnBalanceChanged;
        }

        // Xét số dư hiện có, không cộng dồn doanh thu của các lần bán.
        public void OnBalanceChanged(int balance)
        {
            if (Status != GameStatus.Playing) return;
            CheckFailure(_clock.Day);
            CheckVictory();
        }

        // Đăng ký trước các hệ thống kết toán để dừng ngay lúc 00:00 sau ngày cuối.
        public void OnDayChanged(int day) => CheckFailure(day);

        private void CheckVictory()
        {
            if (_wallet.Balance >= MoneyGoal) Finish(GameStatus.Won);
        }

        private void CheckFailure(int day)
        {
            if (day > _clock.Settings.LastPlayableDay) Finish(GameStatus.Lost);
        }

        public void OnHourChanged(int day, int hour) { }
        public void OnTimeElapsed(float elapsedGameHours) { }

        public int GetMoneyGoal() => MoneyGoal;
        public int GetMaxDay() => _clock.Settings.LastPlayableDay;
        public int GetRemainingDays() => Math.Max(0, GetMaxDay() - _clock.Day + 1);
        public float GetMoneyProgress() => Math.Min(1f, (float)_wallet.Balance / MoneyGoal);
        public GameStatus CaptureState() => Status;

        public void EvaluateRestoredState() => OnBalanceChanged(_wallet.Balance);

        public void RestoreState(GameStatus savedStatus)
        {
            // Chỉ ván đang chơi mới được lưu. Kết quả được xét theo ví và đồng hồ vừa khôi phục.
            if (savedStatus != GameStatus.Playing)
                throw new ArgumentException("Bản lưu phải là ván đang chơi.", nameof(savedStatus));

            EvaluateRestoredState();
        }

        private void Finish(GameStatus status)
        {
            if (Status != GameStatus.Playing) return;
            Status = status;
            _clock.Stop();
            Finished?.Invoke();
        }

        public void Dispose()
        {
            _clock.Unsubscribe(this);
            _wallet.BalanceChanged -= OnBalanceChanged;
        }
    }
}
