using System.Collections.Generic;
using System;

namespace SecondSpring.Domain.Inventory
{
    public enum ItemCategory { Seed, AnimalFeed, Fertilizer, CropProduct, AnimalProduct }

    public sealed class ItemDefinition
    {
        public ItemType Type { get; }
        public string Name { get; }
        public ItemCategory Category { get; }
        public ItemDefinition(ItemType type, string name, ItemCategory category)
        {
            Type = type;
            Name = name;
            Category = category;
        }
    }

    public sealed class ItemCatalog : IItemCatalog
    {
        private readonly Dictionary<ItemType, ItemDefinition> _items = new Dictionary<ItemType, ItemDefinition>();

        public ItemCatalog(IEnumerable<ItemDefinition> items)
        {
            foreach (var item in items) _items.Add(item.Type, item);
        }

        public ItemDefinition FindItem(ItemType type) => _items.TryGetValue(type, out var item) ? item : null;
    }
}
