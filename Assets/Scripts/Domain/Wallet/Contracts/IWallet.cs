using System;

namespace SecondSpring.Domain.Wallet
{
    public interface IWallet
    {
        int Balance { get; }
        event Action<int> BalanceChanged;
        bool CanAfford(int amount);
        bool TrySpend(int amount);
        bool TryEarn(int amount);
    }
}
