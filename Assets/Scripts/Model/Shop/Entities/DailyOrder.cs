using System;

// Mỗi ngày chỉ có một đơn, yêu cầu 10 đơn vị cùng loại và chỉ nhận thưởng một lần.
public sealed class DailyOrder
{
    public const int QuantityPerOrder = 10;
    public int Day { get; private set; }
    public ItemType ItemType { get; private set; }
    public int RequiredQuantity => QuantityPerOrder;
    public int RewardAmount { get; private set; }
    public bool IsCompleted { get; private set; }

    public DailyOrder(int day, ItemType itemType, int rewardAmount)
    {
        Validate(day, itemType, rewardAmount);
        Day = day;
        ItemType = itemType;
        RewardAmount = rewardAmount;
    }

    public bool CanComplete(int day, int quantity) => day == Day && !IsCompleted && quantity >= RequiredQuantity;

    public void MarkCompleted()
    {
        if (IsCompleted) throw new InvalidOperationException("Order already completed.");
        IsCompleted = true;
    }

    public DailyOrderSaveData CaptureState() => new DailyOrderSaveData {
        Day = Day, ItemType = ItemType, RewardAmount = RewardAmount, IsCompleted = IsCompleted
    };

    public void RestoreState(DailyOrderSaveData data)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        Validate(data.Day, data.ItemType, data.RewardAmount);
        Day = data.Day;
        ItemType = data.ItemType;
        RewardAmount = data.RewardAmount;
        IsCompleted = data.IsCompleted;
    }

    private static void Validate(int day, ItemType itemType, int rewardAmount)
    {
        if (day < 1 || !Enum.IsDefined(typeof(ItemType), itemType) || rewardAmount <= 0)
            throw new ArgumentException("Invalid daily order.");
    }
}
