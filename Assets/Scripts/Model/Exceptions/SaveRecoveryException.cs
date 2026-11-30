using System;

// Lỗi nghiêm trọng: tải ván thất bại và không thể phục hồi ván cũ; phải xử lý riêng với BusinessException.
public sealed class SaveRecoveryException : Exception
{
    public Exception LoadError { get; }
    public Exception RollbackError { get; }

    // Giữ cả hai nguyên nhân trong InnerException để không làm mất lỗi tải hoặc lỗi rollback.
    public SaveRecoveryException(Exception loadError, Exception rollbackError)
        : base("Tải ván thất bại và không thể phục hồi ván cũ.", new AggregateException(
            loadError ?? throw new ArgumentNullException(nameof(loadError)),
            rollbackError ?? throw new ArgumentNullException(nameof(rollbackError))))
    {
        LoadError = loadError;
        RollbackError = rollbackError;
    }
}
