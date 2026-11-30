using System;

// Báo thao tác đọc, ghi hoặc tải thất bại; lỗi phục hồi ván dùng SaveRecoveryException riêng.
public sealed class SaveOperationException : BusinessException
{
    public string Operation { get; }

    // Giữ thao tác thất bại và nguyên nhân gốc để phía điều khiển xử lý phù hợp.
    public SaveOperationException(string operation, Exception innerException = null)
        : base($"Không thể hoàn tất thao tác {operation} của bản lưu.", innerException)
    {
        Operation = operation;
    }
}
