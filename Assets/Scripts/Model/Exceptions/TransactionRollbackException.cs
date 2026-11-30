using System;

// Lỗi nghiêm trọng: giao dịch không thể hoàn nguyên; không thuộc nhóm BusinessException có thể xử lý thông thường.
public sealed class TransactionRollbackException : Exception
{
    public string Operation { get; }

    // Giữ giao dịch bị lỗi để Controller nhận biết dữ liệu có thể chưa được bảo toàn.
    public TransactionRollbackException(string operation, Exception innerException = null)
        : base($"Không thể hoàn nguyên giao dịch {operation}.", innerException)
    {
        Operation = operation;
    }
}
