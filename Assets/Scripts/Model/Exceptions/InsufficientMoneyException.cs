using System;

// Báo giao dịch cần nhiều tiền hơn số dư hiện có.
public sealed class InsufficientMoneyException : BusinessException
{
    public int RequiredAmount { get; }
    public int AvailableAmount { get; }

    // Giữ số tiền cần và số dư tại thời điểm giao dịch bị từ chối.
    public InsufficientMoneyException(int requiredAmount, int availableAmount, Exception innerException = null)
        : base($"Không đủ tiền: cần {requiredAmount}, hiện có {availableAmount}.", innerException)
    {
        RequiredAmount = requiredAmount;
        AvailableAmount = availableAmount;
    }
}
