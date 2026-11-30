using System;

// Báo lệnh gameplay bị chặn khi ván đang dừng hoặc đã kết thúc.
public sealed class GameNotRunningException : BusinessException
{
    public string Action { get; }

    // Giữ thao tác bị chặn; không suy đoán thắng/thua chỉ từ trạng thái dừng của đồng hồ.
    public GameNotRunningException(string action, Exception innerException = null)
        : base($"Không thể thực hiện {action} khi ván đang dừng hoặc đã kết thúc.", innerException)
    {
        Action = action;
    }
}
