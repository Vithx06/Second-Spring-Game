using System;

// Báo nội dung bản lưu hỏng hoặc vi phạm các ràng buộc dữ liệu của ván.
public sealed class InvalidSaveDataException : BusinessException
{
    public string Reason { get; }

    // Giữ lý do không hợp lệ và lỗi kiểm tra gốc, không khôi phục dữ liệu tại đây.
    public InvalidSaveDataException(string reason, Exception innerException = null)
        : base($"Dữ liệu lưu không hợp lệ: {reason}", innerException)
    {
        Reason = reason;
    }
}
