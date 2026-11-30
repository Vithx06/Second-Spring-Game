using System;

// Báo số lượng không hợp lệ hoặc quá lớn để thực hiện nghiệp vụ.
public sealed class InvalidQuantityException : BusinessException
{
    public int Quantity { get; }

    // Giữ nguyên số lượng bị từ chối, kể cả giá trị âm hoặc bằng 0.
    public InvalidQuantityException(int quantity, Exception innerException = null)
        : base($"Số lượng yêu cầu không hợp lệ: {quantity}.", innerException)
    {
        Quantity = quantity;
    }
}
