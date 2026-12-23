using System.Collections.Generic;
using System;

namespace SecondSpring.Domain.Inventory
{
    public readonly struct ItemStack
    {
        public ItemDefinition Item { get; }
        public int Quantity { get; }
        public ItemStack(ItemDefinition item, int quantity)
        {
            Item = item;
            Quantity = quantity;
        }
    }

    public sealed class Inventory : IInventory
    {
        private readonly IItemCatalog _catalog;
        private readonly Dictionary<ItemType, int> _items = new Dictionary<ItemType, int>();
        public int Version { get; private set; }

        public Inventory(IItemCatalog catalog) => _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        public int GetQuantity(ItemType type) => _items.TryGetValue(type, out int count) ? count : 0;

        public IReadOnlyList<ItemStack> GetItems()
        {
            var items = new List<ItemStack>();
            foreach (var pair in _items) items.Add(new ItemStack(_catalog.FindItem(pair.Key), pair.Value));
            return items.AsReadOnly();
        }

        // Giới hạn áp dụng riêng cho từng mã hàng. Con giống không được nhập kho.
        public int GetMaxQuantity(ItemType type) => _catalog.FindItem(type)?.Category switch
        {
            null => 0,
            ItemCategory.CropProduct or ItemCategory.AnimalProduct => 100,
            _ => 50
        };

        public int GetRemainingCapacity(ItemType type) => GetMaxQuantity(type) - GetQuantity(type);
        public bool CanAdd(ItemType type, int quantity) => quantity > 0 && quantity <= GetRemainingCapacity(type);

        public bool TryAdd(ItemType type, int quantity)
        {
            if (!CanAdd(type, quantity)) return false;
            _items[type] = GetQuantity(type) + quantity;
            Version++;
            return true;
        }

        public bool TryRemove(ItemType type, int quantity)
        {
            int count = GetQuantity(type);
            if (quantity <= 0 || quantity > count) return false;
            if (count == quantity) _items.Remove(type);
            else _items[type] = count - quantity;
            Version++;
            return true;
        }

        public Dictionary<ItemType, int> CaptureState() => new Dictionary<ItemType, int>(_items);

        public void RestoreState(Dictionary<ItemType, int> data)
        {
            // Kiểm tra toàn bộ trước khi thay kho để một mã sai không làm mất hàng cũ.
            foreach (var pair in data)
                if (pair.Value <= 0 || pair.Value > GetMaxQuantity(pair.Key))
                    throw new ArgumentException("Số lượng trong kho không hợp lệ.");
            _items.Clear();
            foreach (var pair in data) _items.Add(pair.Key, pair.Value);
            Version++;
        }
    }
}
