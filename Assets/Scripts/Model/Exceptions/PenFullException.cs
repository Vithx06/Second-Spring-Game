using System;

// Báo chuồng hoặc ao không đủ chỗ cho cả lô vật nuôi được yêu cầu.
public sealed class PenFullException : BusinessException
{
    public AnimalType AnimalType { get; }
    public int RequestedQuantity { get; }
    public int RemainingCapacity { get; }

    // Giữ loài, số con yêu cầu và số chỗ trống tại thời điểm mua.
    public PenFullException(AnimalType animalType, int requestedQuantity, int remainingCapacity, Exception innerException = null)
        : base($"Chuồng hoặc ao của {animalType} không đủ chỗ cho {requestedQuantity} con; còn {remainingCapacity} chỗ.", innerException)
    {
        AnimalType = animalType;
        RequestedQuantity = requestedQuantity;
        RemainingCapacity = remainingCapacity;
    }
}
