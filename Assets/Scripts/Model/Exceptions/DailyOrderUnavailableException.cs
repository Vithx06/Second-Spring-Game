using System;

// Báo đơn hàng không thể được giao, ví dụ đơn đã hoàn thành hoặc hết hạn.
public sealed class DailyOrderUnavailableException : BusinessException
{
    public string Reason { get; }

    // Giữ lý do để phân biệt đơn không tồn tại, đã giao hoặc không còn thuộc ngày hiện tại.
    public DailyOrderUnavailableException(string reason, Exception innerException = null)
        : base($"Không thể giao đơn hàng: {reason}", innerException)
    {
        Reason = reason;
    }
}
