using System;

namespace SecondSpring.Application.Interfaces
{
    public interface IBalanceSource
    {
        int Balance { get; }

        // Chỉ thông báo sau giao dịch thành công, không phát lại khi tải ván.
        event Action<int> BalanceChanged;
    }
}
