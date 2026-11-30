using System;

// Kết quả bất biến của một lượt; bộ điều phối nhận thưởng từ đây, chưa tự cộng vào kho.
public sealed class MinigameResult
{
    public bool IsWon { get; }
    public ItemType? RewardItem { get; }
    public int RewardQuantity { get; }

    // Tạo kết quả thắng có thưởng hợp lệ hoặc kết quả thua không mang vật phẩm nào.
    public MinigameResult(bool isWon, ItemType? rewardItem, int rewardQuantity)
    {
        if (isWon)
        {
            if (!rewardItem.HasValue || !Enum.IsDefined(typeof(ItemType), rewardItem.Value) || rewardQuantity <= 0)
                throw new ArgumentException("A won minigame requires a valid reward.");
        }
        else if (rewardItem.HasValue || rewardQuantity != 0)
            throw new ArgumentException("A lost minigame cannot grant a reward.");
        IsWon = isWon;
        RewardItem = rewardItem;
        RewardQuantity = rewardQuantity;
    }
}
