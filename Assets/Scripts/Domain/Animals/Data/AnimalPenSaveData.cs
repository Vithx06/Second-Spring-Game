using SecondSpring.Domain.Inventory;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System;

namespace SecondSpring.Domain.Animals
{
    [DataContract]
    public sealed class AnimalPenSaveData
    {
        [DataMember(IsRequired = true)] public AnimalType Type;
        [DataMember(IsRequired = true)] public int FedDay;
        [DataMember(IsRequired = true)] public List<AnimalSaveData> Animals;
        public Dictionary<ItemType, int> StoredProducts { get; set; } = new Dictionary<ItemType, int>();

        // Mỗi loài hiện có tối đa một loại sản phẩm định kỳ. JSON cũ chỉ ghi số lượng.
        [DataMember(Name = "StoredProducts", IsRequired = true)] private int _quantity;

        [OnSerializing]
        private void BeforeWrite(StreamingContext context)
        {
            if (!TryGetQuantity(out _quantity)) throw new SerializationException("Sai sản phẩm trong chuồng.");
        }

        [OnDeserialized]
        private void AfterRead(StreamingContext context)
        {
            StoredProducts = new Dictionary<ItemType, int>();
            if (_quantity == 0) return;
            var item = AnimalDefinition.Get(Type).ProductItem;
            if (item == null || _quantity < 0) throw new SerializationException("Sai sản lượng trong chuồng.");
            StoredProducts.Add(item.Value, _quantity);
        }

        internal bool TryGetQuantity(out int quantity)
        {
            quantity = 0;
            if (StoredProducts == null) return false;
            if (StoredProducts.Count == 0) return true;
            var item = AnimalDefinition.Get(Type).ProductItem;
            return StoredProducts.Count == 1 && item != null
                && StoredProducts.TryGetValue(item.Value, out quantity) && quantity >= 0;
        }
    }

    [DataContract]
    public sealed class AnimalHerdSaveData
    {
        // Giữ bộ đếm ngay cả khi con có ID lớn nhất đã rời chuồng.
        [DataMember(IsRequired = true)] public int NextId;
        [DataMember(IsRequired = true)] public AnimalPenSaveData[] Pens;

        public static AnimalHerdSaveData Capture(AnimalPenRegistry registry)
        {
            var result = registry.CaptureState();
            return new AnimalHerdSaveData { Pens = result.ToArray(), NextId = registry.NextId };
        }

        // Dựng đàn tạm để lỗi ở một chuồng không làm thay đổi các chuồng khác.
        public bool TryRestore(AnimalPenRegistry registry, int day, int hour)
        {
            if (Pens == null || Pens.Length != Enum.GetValues(typeof(AnimalType)).Length
                || day < 1 || day > 365 || hour < 0 || hour > 23 || NextId < 1) return false;

            var pens = new Dictionary<AnimalType, AnimalPen>();
            var ids = new HashSet<int>();
            foreach (var saved in Pens)
            {
                if (saved == null || pens.ContainsKey(saved.Type) || !registry.TryGetPen(saved.Type, out var current)
                    || saved.Animals == null || saved.Animals.Count > AnimalPen.Capacity) return false;

                var definition = current.Definition;
                if (saved.FedDay < 0 || saved.FedDay > day
                    || (saved.FedDay == day && hour < definition.FeedStartHour)
                    || !saved.TryGetQuantity(out int quantity) || quantity > (day - 1) * AnimalPen.Capacity * definition.ProductUnits)
                    return false;

                var pen = new AnimalPen(definition, day, saved.FedDay, quantity);
                foreach (var entry in saved.Animals)
                {
                    if (entry == null || entry.Id < 1 || entry.Id >= NextId || !ids.Add(entry.Id)
                        || entry.Age >= day) return false;

                    var animal = registry.CreateAnimal(entry.Id, definition);
                    try { animal.RestoreState(entry); }
                    catch (ArgumentException) { return false; }
                    pen.Add(animal);
                }
                pens.Add(saved.Type, pen);
            }
            registry.ReplacePens(pens, NextId);
            return true;
        }
    }
}
