using System.Runtime.Serialization;
using System;
using SecondSpring.Domain.Inventory;

namespace SecondSpring.Domain.Trading
{
    [DataContract]
    public sealed class DailyOrderSaveData
    {
        [DataMember] public int Day;
        [DataMember] public string Item;
        [DataMember(Name = "Reward")] public int RewardAmount;
        [DataMember(Name = "Completed")] public bool IsCompleted;

        // Giữ mã chuỗi của bản lưu cũ, kể cả tiền tố Product_ của nông sản.
        public ItemType ItemType
        {
            get => TryGetItem(out var value) ? value : throw new ArgumentException("Mã đơn hàng không hợp lệ.");
            set => Item = Key(value);
        }

        private static string Key(ItemType type) =>
            type >= ItemType.Rice && type <= ItemType.Orchid ? "Product_" + type : type.ToString();

        public bool TryGetItem(out ItemType type)
        {
            string name = Item != null && Item.StartsWith("Product_", StringComparison.Ordinal) ? Item.Substring(8) : Item;
            return Enum.TryParse(name, out type) && Enum.IsDefined(typeof(ItemType), type) && Key(type) == Item;
        }
    }
}
