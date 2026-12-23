using SecondSpring.Domain.Inventory;
using System.Collections.Generic;
using System;

namespace SecondSpring.Domain.Animals
{
    // Các con cùng loài dùng chung thông số, mỗi con có tiến độ nuôi riêng.
    public sealed class AnimalDefinition
    {
        public AnimalType Type { get; }
        public AnimalCategory Category { get; }
        public string Name { get; }
        public int FeedStartHour { get; }
        public int MaturityDays { get; }
        public int MaxAgeDays { get; }
        public ItemType FeedItem => Category switch
        {
            AnimalCategory.Poultry => ItemType.PoultryFeed,
            AnimalCategory.Livestock => ItemType.LivestockFeed,
            _ => ItemType.FishFeed
        };
        public ItemType? ProductItem => Type switch
        {
            AnimalType.Chicken => ItemType.ChickenEgg,
            AnimalType.Duck => ItemType.DuckEgg,
            AnimalType.Cow => ItemType.Milk,
            _ => null
        };
        public ItemType HarvestItem => Type switch
        {
            AnimalType.Chicken => ItemType.ChickenMeat,
            AnimalType.Duck => ItemType.DuckMeat,
            AnimalType.Cow => ItemType.Beef,
            AnimalType.Pig => ItemType.Pork,
            AnimalType.Fish => ItemType.FishMeat,
            _ => throw new ArgumentOutOfRangeException()
        };
        public int HarvestYield { get; }

        // Lợn và cá chỉ cho thịt nên không có chu kỳ sản xuất.
        public int ProductionCycleDays { get; }
        public int ProductUnits { get; }
        public bool IsPeriodicProducer => ProductionCycleDays > 0;

        private AnimalDefinition(AnimalType type, AnimalCategory category, string name,
            int feedStartHour, int maturityDays, int maxAgeDays, int harvestYield,
            int productionCycleDays = 0, int productUnits = 0)
        {
            Type = type;
            Category = category;
            Name = name;
            FeedStartHour = feedStartHour;
            MaturityDays = maturityDays;
            MaxAgeDays = maxAgeDays;
            HarvestYield = harvestYield;
            ProductionCycleDays = productionCycleDays;
            ProductUnits = productUnits;
        }

        private static readonly Dictionary<AnimalType, AnimalDefinition> Definitions =
            new Dictionary<AnimalType, AnimalDefinition>
            {
                [AnimalType.Chicken] = new AnimalDefinition(AnimalType.Chicken, AnimalCategory.Poultry, "Gà",
                    feedStartHour: 7, maturityDays: 3, maxAgeDays: 18, harvestYield: 2,
                    productionCycleDays: 1, productUnits: 1),
                [AnimalType.Duck] = new AnimalDefinition(AnimalType.Duck, AnimalCategory.Poultry, "Vịt",
                    feedStartHour: 9, maturityDays: 4, maxAgeDays: 22, harvestYield: 3,
                    productionCycleDays: 2, productUnits: 1),
                [AnimalType.Cow] = new AnimalDefinition(AnimalType.Cow, AnimalCategory.Livestock, "Bò",
                    feedStartHour: 14, maturityDays: 7, maxAgeDays: 35, harvestYield: 8,
                    productionCycleDays: 2, productUnits: 2),
                [AnimalType.Pig] = new AnimalDefinition(AnimalType.Pig, AnimalCategory.Livestock, "Lợn",
                    feedStartHour: 11, maturityDays: 5, maxAgeDays: 20, harvestYield: 6),
                [AnimalType.Fish] = new AnimalDefinition(AnimalType.Fish, AnimalCategory.Fish, "Cá",
                    feedStartHour: 17, maturityDays: 4, maxAgeDays: 15, harvestYield: 2)
            };

        public static AnimalDefinition Get(AnimalType type)
        {
            if (Definitions.TryGetValue(type, out var definition)) return definition;
            throw new ArgumentOutOfRangeException(nameof(type), type, "Loài vật nuôi không hợp lệ.");
        }
    }
}
