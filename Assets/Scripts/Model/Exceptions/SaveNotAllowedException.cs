using System;

// Báo chưa được phép lưu ván ở trạng thái hiện tại.
public sealed class SaveNotAllowedException : BusinessException
{
    public string Reason { get; }

    // Giữ lý do chặn lưu, như đang chơi minigame hoặc ván đã kết thúc.
    public SaveNotAllowedException(string reason, Exception innerException = null)
        : base($"Không thể lưu ván: {reason}", innerException)
    {
        Reason = reason;
    }
}
