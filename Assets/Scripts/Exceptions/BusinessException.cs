using System;

namespace SecondSpring.Exceptions
{
    // Lỗi nghiệp vụ mà dịch vụ có thể chuyển thành thông báo cho người chơi.
    public abstract class BusinessException : Exception
    {
        protected BusinessException(string message, Exception innerException = null)
            : base(message, innerException) { }
    }
}
