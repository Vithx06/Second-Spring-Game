using System.Runtime.Serialization;
using System;
using SecondSpring.Domain.Inventory;

namespace SecondSpring.Domain.Trading
{
    [DataContract]
    public sealed class DailyOrderSaveData
    {
        [DataMember(IsRequired = true)] public int Day;
        [DataMember(IsRequired = true)] public string Item;
        [DataMember(Name = "Reward", IsRequired = true)] public int RewardAmount;
        [DataMember(Name = "Completed", IsRequired = true)] public bool IsCompleted;

        public ItemType ItemType
        {
            get => TryGetItem(out var value) ? value : throw new ArgumentException("Mã đơn hàng không hợp lệ.");
            set => Item = value.ToString();
        }

        public bool TryGetItem(out ItemType type) =>
            Enum.TryParse(Item, out type) && Enum.IsDefined(typeof(ItemType), type) && type.ToString() == Item;
    }
}
