using System.Collections.Generic;
using System.Globalization;
using System.Runtime.Serialization;
using System;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Farming;
using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Minigames;
using SecondSpring.Domain.Time;
using SecondSpring.Domain.Trading;

namespace SecondSpring.Application.Data
{
    // Thiếu bất kỳ phần nào thì từ chối đọc thay vì tự tạo dữ liệu mặc định.
    [DataContract]
    public sealed class SaveGame
    {
        public DateTime SavedAt { get; set; }

        [DataMember(Name = "SavedAt", IsRequired = true)]
        private string Timestamp
        {
            get => SavedAt.ToString("O", CultureInfo.InvariantCulture);
            set => SavedAt = DateTime.ParseExact(value, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }
        [DataMember(IsRequired = true)] public GameClockSaveData Clock;
        [DataMember(IsRequired = true)] public GameStatus Status;
        [DataMember(IsRequired = true)] public int Balance;
        public Dictionary<ItemType, int> InventoryItems { get; set; }

        [DataMember(Name = "InventoryItems", IsRequired = true)]
        private Dictionary<string, int> SerializedInventory
        {
            get
            {
                if (InventoryItems == null) return null;
                var items = new Dictionary<string, int>(InventoryItems.Count);
                foreach (var pair in InventoryItems)
                    items.Add(pair.Key.ToString(), pair.Value);
                return items;
            }
            set
            {
                if (value == null) throw new SerializationException("Thiếu dữ liệu kho.");
                var items = new Dictionary<ItemType, int>(value.Count);
                foreach (var pair in value)
                {
                    if (!Enum.TryParse(pair.Key, out ItemType type) || !Enum.IsDefined(typeof(ItemType), type)
                        || type.ToString() != pair.Key)
                        throw new SerializationException("Mã vật phẩm trong kho không hợp lệ.");
                    items.Add(type, pair.Value);
                }
                InventoryItems = items;
            }
        }

        [DataMember(IsRequired = true)] public AnimalHerdSaveData Herd;
        [DataMember(IsRequired = true)] public List<FarmPlotSaveData> Plots;
        [DataMember(IsRequired = true)] public DailyOrderSaveData DailyOrder;
        [DataMember(IsRequired = true)] public MinigameSaveData Minigame;
    }
}
