using System;

// Lớp cha của lỗi nghiệp vụ mà Controller có thể bắt để thông báo cho người chơi.
public abstract class BusinessException : Exception
{
    // Giữ thông báo nghiệp vụ và nguyên nhân gốc nếu lỗi phát sinh từ thao tác khác.
    protected BusinessException(string message, Exception innerException = null) : base(message, innerException) { }
}
