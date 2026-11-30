using System;

// Báo không thể mở minigame được chọn theo lời mời và lượt chơi hiện tại.
public sealed class MinigameUnavailableException : BusinessException
{
    public MinigameType RequestedType { get; }
    public string Reason { get; }

    // Giữ trò được chọn và lý do từ chối, như hết lời mời hoặc đang chơi lượt khác.
    public MinigameUnavailableException(MinigameType requestedType, string reason, Exception innerException = null)
        : base($"Không thể bắt đầu minigame {requestedType}: {reason}", innerException)
    {
        RequestedType = requestedType;
        Reason = reason;
    }
}
