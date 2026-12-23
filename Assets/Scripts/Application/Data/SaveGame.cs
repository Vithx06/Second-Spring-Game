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
        public const int CurrentVersion = 1;
        [DataMember(IsRequired = true)] public int Version = CurrentVersion;
        public DateTime SavedAt { get; set; }

        // Giữ chuỗi thời gian UTC của định dạng JSON phiên bản 1.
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

        // Khóa trong JSON là tên chính xác của ItemType.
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
                    var name = NormalizeLegacyName(pair.Key);
                    if (!Enum.TryParse(name, out ItemType type) || !Enum.IsDefined(typeof(ItemType), type)
                        || type.ToString() != name)
                        throw new SerializationException("Mã vật phẩm trong kho không hợp lệ.");
                    items.Add(type, pair.Value);
                }
                InventoryItems = items;
            }
        }

        // Chỉ chuyển mã của bản lưu cũ khi đọc. Các lần ghi sau đều dùng tên ItemType.
        private static string NormalizeLegacyName(string name)
        {
            if (name == null || !name.Contains("_")) return name;
            foreach (var crop in CropDefinition.All)
            {
                if (name == "Seed_" + crop.Type) return crop.SeedItem.ToString();
                if (name == "Product_" + crop.Type) return crop.ProductItem.ToString();
            }
            return name;
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            if (DailyOrder != null) DailyOrder.Item = NormalizeLegacyName(DailyOrder.Item);
        }

        public List<AnimalPenSaveData> Pens { get; set; }
        public int NextAnimalId { get; set; }

        [DataMember(Name = "Pens", IsRequired = true)]
        private AnimalHerdSaveData Herd
        {
            get => Pens == null ? null : new AnimalHerdSaveData { NextId = NextAnimalId, Pens = Pens.ToArray() };
            set
            {
                if (value?.Pens == null) return;
                NextAnimalId = value.NextId;
                Pens = new List<AnimalPenSaveData>(value.Pens);
            }
        }
        [DataMember(IsRequired = true)] public List<FarmPlotSaveData> Plots;
        [DataMember(IsRequired = true)] public DailyOrderSaveData DailyOrder;
        [DataMember(IsRequired = true)] public MinigameSaveData Minigame;
    }
}
