using System;
using System.Collections.Generic;

// Chỉ lưu trạng thái ngoài lượt chơi, không lưu bàn hoặc tiến độ của trò chơi nhỏ đang chạy.
[Serializable]
public sealed class MinigameSaveData
{
    public MinigameType? CurrentInvitation;
    // Mốc giờ đã xử lý để lời mời hết hạn đúng giờ và không xuất hiện lại sau khi đã từ chối/nhận.
    // Cặp 0/-1 biểu thị bộ điều phối chưa nhận thông báo giờ nào từ đồng hồ.
    public int LastProcessedDay;
    public int LastProcessedHour = -1;
    public Dictionary<ItemType, int> PendingRewards = new Dictionary<ItemType, int>();
}
