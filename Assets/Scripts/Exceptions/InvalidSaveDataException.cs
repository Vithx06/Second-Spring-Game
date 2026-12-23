using System;

namespace SecondSpring.Exceptions
{
    public sealed class InvalidSaveDataException : BusinessException
    {
        // Giữ nguyên lỗi gốc để biết trường nào của bản lưu bị sai.
        public InvalidSaveDataException(string reason, Exception innerException = null)
            : base(reason, innerException) { }
    }
}
