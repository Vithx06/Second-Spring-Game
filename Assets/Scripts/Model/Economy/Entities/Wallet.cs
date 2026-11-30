using System;

// Model C# thuần: quản lý tiền; việc vẽ số dư thuộc View viết sau.
public sealed class Wallet : IWallet
{
    private int _balance;
    public int Balance => _balance;
    public event Action<int> BalanceChanged;

    public Wallet(int initialBalance = 1000)
    {
        if (initialBalance < 0) throw new ArgumentOutOfRangeException(nameof(initialBalance));
        _balance = initialBalance;
    }

    public bool CanAfford(int amount) => amount >= 0 && amount <= _balance;

    public bool TrySpend(int amount)
    {
        if (amount <= 0 || !CanAfford(amount)) return false;
        _balance -= amount;
        BalanceChanged?.Invoke(_balance);
        return true;
    }

    public bool TryEarn(int amount)
    {
        // Cộng bằng điều kiện trước để không làm tràn int hoặc biến tiền thành số âm.
        if (amount <= 0 || amount > int.MaxValue - _balance) return false;
        _balance += amount;
        BalanceChanged?.Invoke(_balance);
        return true;
    }

    public int CaptureState() => _balance;

    public void RestoreState(int data)
    {
        if (data < 0) throw new ArgumentOutOfRangeException(nameof(data));
        // Tải ván khôi phục im lặng; SaveManager sẽ xét lại thắng/thua sau khi tải đủ hệ thống.
        _balance = data;
    }
}
