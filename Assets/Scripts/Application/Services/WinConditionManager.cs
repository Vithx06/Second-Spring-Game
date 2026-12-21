using System;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    public sealed class WinConditionManager : IGameTimeListener, IDisposable
    {
        private readonly GameClock _clock;
        private readonly IBalanceSource _wallet;
        public const int MaxDay = 365;
        public const int DefaultGoal = 100000;
        public int MoneyGoal { get; }
        public GameStatus Status { get; private set; }
        public event Action Finished;

        public WinConditionManager(GameClock clock, IBalanceSource wallet, int moneyGoal = DefaultGoal)
        {
            if (moneyGoal <= 0) throw new ArgumentOutOfRangeException(nameof(moneyGoal));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            MoneyGoal = moneyGoal;
            _clock.Subscribe(this);
            _wallet.BalanceChanged += OnBalanceChanged;
        }

        // Xét số dư hiện có, không cộng dồn doanh thu của các lần bán.
        private void OnBalanceChanged(int balance)
        {
            if (Status != GameStatus.InProgress) return;
            if (_clock.Day > MaxDay) Finish(GameStatus.Lost);
            else if (balance >= MoneyGoal) Finish(GameStatus.Won);
        }

        // Đăng ký trước các hệ thống kết toán để dừng ngay lúc 00:00 ngày 366.
        public void OnDayChanged(int day)
        {
            if (day > MaxDay) Finish(GameStatus.Lost);
        }

        public void OnHourChanged(int day, int hour) { }
        public void OnTimeElapsed(float elapsedGameHours) { }

        public void EvaluateRestoredState(GameStatus savedStatus)
        {
            if (!Enum.IsDefined(typeof(GameStatus), savedStatus))
                throw new ArgumentOutOfRangeException(nameof(savedStatus));

            // Giữ kết quả đã chốt. Ván đang chơi cần xét lại theo mục tiêu hiện hành.
            if (savedStatus == GameStatus.InProgress) OnBalanceChanged(_wallet.Balance);
            else Finish(savedStatus);
        }

        private void Finish(GameStatus status)
        {
            if (Status != GameStatus.InProgress) return;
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
