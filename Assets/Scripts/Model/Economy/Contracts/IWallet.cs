using System;

// Hợp đồng ví chung: chợ và các phân hệ dùng cùng một ví, không giữ bản sao tiền.
public interface IWallet
{
    int Balance { get; }
    event Action<int> BalanceChanged;
    bool CanAfford(int amount);
    bool TrySpend(int amount);
    bool TryEarn(int amount);
}
