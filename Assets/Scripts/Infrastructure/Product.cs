using System.Collections.Generic;
using System.Linq;
using System;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Trading;

namespace SecondSpring.Infrastructure
{
    // Dữ liệu tên, biểu tượng và giá dùng để khởi tạo hai danh mục kho và chợ.
    public sealed class Product
    {
        public readonly int Category;
        public readonly string Name;
        public readonly int Buy;
        public readonly int Sell;
        public readonly string Icon;
        public int Capacity => Sell > 0 ? 100 : 50;
        public readonly AnimalType? Species;

        public ItemDefinition Definition { get; }

        private Product(int category, string name, int buy, int sell, string icon, AnimalType? species = null)
        {
            Category = category;
            Name = name;
            Buy = buy;
            Sell = sell;
            Icon = icon;
            Species = species;
            if (species.HasValue) return;
            var key = category == 0 ? icon.Substring(5) + "Seed" : category == 4 ? icon.Substring(8) : icon;
            var kind = category switch
            {
                0 => ItemCategory.Seed, 2 => ItemCategory.AnimalFeed, 3 => ItemCategory.Fertilizer,
                4 => ItemCategory.CropProduct, _ => ItemCategory.AnimalProduct
            };
            Definition = new ItemDefinition(Enum.Parse<ItemType>(key), name, kind);
        }

        private static readonly Product[] Catalog =
        {
            new Product(0, "Hạt lúa", 10, 0, "Seed_Rice"),
            new Product(0, "Hạt ngô", 15, 0, "Seed_Corn"),
            new Product(0, "Giống mía", 20, 0, "Seed_Sugarcane"),
            new Product(0, "Giống dâu tây", 60, 0, "Seed_Strawberry"),
            new Product(0, "Cây giống táo", 120, 0, "Seed_Apple"),
            new Product(0, "Cây giống cam", 120, 0, "Seed_Orange"),
            new Product(0, "Giống hoa hồng", 20, 0, "Seed_Rose"),
            new Product(0, "Giống hoa lan", 35, 0, "Seed_Orchid"),
            new Product(1, "Gà con", 20, 0, "Chicken_Young", AnimalType.Chicken),
            new Product(1, "Vịt con", 25, 0, "Duck_Young", AnimalType.Duck),
            new Product(1, "Bê", 200, 0, "Cow_Young", AnimalType.Cow),
            new Product(1, "Lợn con", 100, 0, "Pig_Young", AnimalType.Pig),
            new Product(1, "Cá giống", 10, 0, "Fish_Young", AnimalType.Fish),
            new Product(2, "Thức ăn gia cầm", 5, 0, "PoultryFeed"),
            new Product(2, "Thức ăn gia súc", 5, 0, "LivestockFeed"),
            new Product(2, "Thức ăn cho cá", 5, 0, "FishFeed"),
            new Product(3, "Phân năng suất", 5, 0, "FertilizerYield"),
            new Product(3, "Phân chín nhanh", 5, 0, "FertilizerSpeed"),
            new Product(4, "Lúa", 0, 8, "Product_Rice"),
            new Product(4, "Ngô", 0, 12, "Product_Corn"),
            new Product(4, "Mía", 0, 16, "Product_Sugarcane"),
            new Product(4, "Dâu tây", 0, 14, "Product_Strawberry"),
            new Product(4, "Táo", 0, 20, "Product_Apple"),
            new Product(4, "Cam", 0, 20, "Product_Orange"),
            new Product(4, "Hoa hồng", 0, 18, "Product_Rose"),
            new Product(4, "Hoa lan", 0, 30, "Product_Orchid"),
            new Product(5, "Trứng gà", 0, 5, "ChickenEgg"),
            new Product(5, "Trứng vịt", 0, 7, "DuckEgg"),
            new Product(5, "Sữa bò", 0, 18, "Milk"),
            new Product(5, "Thịt gà", 0, 70, "ChickenMeat"),
            new Product(5, "Thịt vịt", 0, 85, "DuckMeat"),
            new Product(5, "Thịt bò", 0, 250, "Beef"),
            new Product(5, "Thịt lợn", 0, 150, "Pork"),
            new Product(5, "Thịt cá", 0, 20, "FishMeat")
        };

        public static IReadOnlyList<Product> All { get; } = Array.AsReadOnly(Catalog);
        public static ShopCatalog Shop { get; } = new ShopCatalog(
            Catalog.Where(p => !p.Species.HasValue).Select(p => new ShopOffer(p.Definition, p.Buy, p.Sell)).ToList(),
            Catalog.Where(p => p.Species.HasValue).ToDictionary(p => p.Species.Value, p => p.Buy));

        public static IItemCatalog Items { get; } = new ItemCatalog(Catalog.Where(p => p.Definition != null).Select(p => p.Definition));
        public static Product Find(ItemType type) => Array.Find(Catalog, p => p.Definition?.Type == type);
        public static Product Find(string key) => Array.Find(Catalog, p => p.Icon == key);
    }
}
