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
        public static ItemCatalog Default { get; } = new ItemCatalog(new[]
        {
            new ItemDefinition(ItemType.RiceSeed, "Hạt lúa", ItemCategory.Seed),
            new ItemDefinition(ItemType.CornSeed, "Hạt ngô", ItemCategory.Seed),
            new ItemDefinition(ItemType.SugarcaneSeed, "Giống mía", ItemCategory.Seed),
            new ItemDefinition(ItemType.StrawberrySeed, "Giống dâu tây", ItemCategory.Seed),
            new ItemDefinition(ItemType.AppleSeed, "Cây giống táo", ItemCategory.Seed),
            new ItemDefinition(ItemType.OrangeSeed, "Cây giống cam", ItemCategory.Seed),
            new ItemDefinition(ItemType.RoseSeed, "Giống hoa hồng", ItemCategory.Seed),
            new ItemDefinition(ItemType.OrchidSeed, "Giống hoa lan", ItemCategory.Seed),
            new ItemDefinition(ItemType.PoultryFeed, "Thức ăn gia cầm", ItemCategory.AnimalFeed),
            new ItemDefinition(ItemType.LivestockFeed, "Thức ăn gia súc", ItemCategory.AnimalFeed),
            new ItemDefinition(ItemType.FishFeed, "Thức ăn cho cá", ItemCategory.AnimalFeed),
            new ItemDefinition(ItemType.FertilizerYield, "Phân năng suất", ItemCategory.Fertilizer),
            new ItemDefinition(ItemType.FertilizerSpeed, "Phân chín nhanh", ItemCategory.Fertilizer),
            new ItemDefinition(ItemType.Rice, "Lúa", ItemCategory.CropProduct),
            new ItemDefinition(ItemType.Corn, "Ngô", ItemCategory.CropProduct),
            new ItemDefinition(ItemType.Sugarcane, "Mía", ItemCategory.CropProduct),
            new ItemDefinition(ItemType.Strawberry, "Dâu tây", ItemCategory.CropProduct),
            new ItemDefinition(ItemType.Apple, "Táo", ItemCategory.CropProduct),
            new ItemDefinition(ItemType.Orange, "Cam", ItemCategory.CropProduct),
            new ItemDefinition(ItemType.Rose, "Hoa hồng", ItemCategory.CropProduct),
            new ItemDefinition(ItemType.Orchid, "Hoa lan", ItemCategory.CropProduct),
            new ItemDefinition(ItemType.ChickenEgg, "Trứng gà", ItemCategory.AnimalProduct),
            new ItemDefinition(ItemType.DuckEgg, "Trứng vịt", ItemCategory.AnimalProduct),
            new ItemDefinition(ItemType.Milk, "Sữa bò", ItemCategory.AnimalProduct),
            new ItemDefinition(ItemType.ChickenMeat, "Thịt gà", ItemCategory.AnimalProduct),
            new ItemDefinition(ItemType.DuckMeat, "Thịt vịt", ItemCategory.AnimalProduct),
            new ItemDefinition(ItemType.Beef, "Thịt bò", ItemCategory.AnimalProduct),
            new ItemDefinition(ItemType.Pork, "Thịt lợn", ItemCategory.AnimalProduct),
            new ItemDefinition(ItemType.FishMeat, "Thịt cá", ItemCategory.AnimalProduct),
        });

        private readonly Dictionary<ItemType, ItemDefinition> _items = new Dictionary<ItemType, ItemDefinition>();

        public ItemCatalog(IEnumerable<ItemDefinition> items)
        {
            foreach (var item in items) _items.Add(item.Type, item);
        }

        public ItemDefinition FindItem(ItemType type) => _items.TryGetValue(type, out var item) ? item : null;
    }
}
