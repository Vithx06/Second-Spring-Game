using System;

// Báo thao tác không phù hợp với trạng thái hiện tại của cây, ô đất hoặc vật nuôi.
public sealed class InvalidActionException : BusinessException
{
    public string Action { get; }
    public string Reason { get; }

    // Giữ thao tác và lý do bị từ chối, ví dụ cây chưa chín hoặc chuồng đã ăn trong ngày.
    public InvalidActionException(string action, string reason, Exception innerException = null)
        : base($"Không thể thực hiện {action}: {reason}", innerException)
    {
        Action = action;
        Reason = reason;
    }
}
