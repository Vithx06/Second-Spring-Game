using System;

namespace SecondSpring.Domain.Wallet
{
    public sealed class Wallet : IWallet
    {
        private int _balance;
        public int Balance => _balance;
        public event Action<int> BalanceChanged;

        public Wallet(int initialBalance) => RestoreState(initialBalance);
        public bool CanAfford(int amount) => amount >= 0 && amount <= _balance;

        public bool TrySpend(int amount)
        {
            if (!CanAfford(amount)) return false;
            _balance -= amount;
            BalanceChanged?.Invoke(_balance);
            return true;
        }

        public bool TryEarn(int amount)
        {
            // Kiểm tra trước phép cộng để số dư không bị tràn thành số âm.
            if (amount < 0 || amount > int.MaxValue - _balance) return false;
            _balance += amount;
            BalanceChanged?.Invoke(_balance);
            return true;
        }

        public int CaptureState() => _balance;

        // Tải ván không phải giao dịch. Chỉ xét thắng sau khi đã dựng đủ các phân hệ.
        public void RestoreState(int data)
        {
            if (data < 0) throw new ArgumentOutOfRangeException(nameof(data));
            _balance = data;
        }
    }
}
