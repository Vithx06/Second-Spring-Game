using SecondSpring.Domain.Inventory;

namespace SecondSpring.Domain.Trading
{
    public sealed class DailyOrder
    {
        public int Day { get; }
        public ItemType ItemType { get; }
        public const int RequiredQuantity = 10;
        public int RewardAmount { get; }
        public bool IsCompleted { get; private set; }

        public DailyOrder(int day, ItemType itemType, int rewardAmount, bool completed = false)
        {
            Day = day;
            ItemType = itemType;
            RewardAmount = rewardAmount;
            IsCompleted = completed;
        }

        public bool CanComplete(int day, int quantity) =>
            !IsCompleted && day == Day && quantity >= RequiredQuantity;

        internal bool MarkCompleted()
        {
            if (IsCompleted) return false;
            IsCompleted = true;
            return true;
        }

        public DailyOrderSaveData CaptureState() => new DailyOrderSaveData
        {
            Day = Day, ItemType = ItemType, RewardAmount = RewardAmount, IsCompleted = IsCompleted
        };

        internal void UndoCompletion() => IsCompleted = false;
    }
}
