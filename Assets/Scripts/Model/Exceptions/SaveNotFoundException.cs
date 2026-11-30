using System;

// Báo người chơi yêu cầu tải khi chưa có bản lưu.
public sealed class SaveNotFoundException : BusinessException
{
    // Giữ nguyên nhân gốc nếu phát hiện bản lưu không còn tồn tại trong lúc đọc.
    public SaveNotFoundException(Exception innerException = null)
        : base("Chưa có bản lưu để tải.", innerException) { }
}
