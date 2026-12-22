using System;
using SecondSpring.Domain.Inventory;

namespace SecondSpring.Domain.Farming
{
    public enum CropType { Rice, Corn, Sugarcane, Strawberry, Apple, Orange, Rose, Orchid }
    public enum FertilizerType { None, Yield, Speed }
    public enum HarvestType { Single, Regrowing }
    public enum CropCategory { Grain, Fruit, Flower }

    public sealed class FertilizerDefinition
    {
        public ItemType Item { get; }
        public FertilizerType Type { get; }
        public int RequiredQuantity => 1;
        public float TimeMultiplier => Type == FertilizerType.Speed ? .75f : 1;
        public float YieldBonus => Type == FertilizerType.Yield ? .5f : 0;

        public FertilizerDefinition(ItemType item)
        {
            Item = item;
            Type = item switch
            {
                ItemType.FertilizerSpeed => FertilizerType.Speed,
                ItemType.FertilizerYield => FertilizerType.Yield,
                _ => throw new ArgumentException("Vật phẩm không phải phân bón.")
            };
        }
    }

    public sealed class CropDefinition
    {
        public CropType Type { get; }
        public string Name { get; }
        public string SpriteKey { get; }
        public ItemType SeedItem { get; }
        public ItemType ProductItem { get; }
        public int BaseYield { get; }
        public int Stage1Duration { get; }
        public int Stage2Duration => Stage1Duration;
        public int RegrowthDuration { get; }
        public int DroughtPenaltyThreshold => 12;
        public int DroughtDeathThreshold => 24;
        public int RotThreshold => 48;
        public HarvestType HarvestType => RegrowthDuration > 0 ? HarvestType.Regrowing : HarvestType.Single;
        public CropCategory Category => Type switch
        {
            CropType.Rose or CropType.Orchid => CropCategory.Flower,
            CropType.Strawberry or CropType.Apple or CropType.Orange => CropCategory.Fruit,
            _ => CropCategory.Grain
        };

        private CropDefinition(string name, string key, int days, int baseYield, int regrowthDays = 0)
        {
            Name = name;
            SpriteKey = key;
            Type = Enum.Parse<CropType>(key);
            SeedItem = Enum.Parse<ItemType>(key + "Seed");
            ProductItem = Enum.Parse<ItemType>(key);
            Stage1Duration = days * 24;
            RegrowthDuration = regrowthDays * 24;
            BaseYield = baseYield;
        }

        public int GetStageDuration(CropState state) => state switch
        {
            CropState.Seedling => Stage1Duration,
            CropState.Growing => Stage2Duration,
            CropState.Regrowing => RegrowthDuration,
            CropState.Ripe => RotThreshold,
            _ => 0
        };

        public static readonly System.Collections.Generic.IReadOnlyList<CropDefinition> All = Array.AsReadOnly(new[]
        {
            new CropDefinition("Lúa", "Rice", 1, 3), new CropDefinition("Ngô", "Corn", 2, 3),
            new CropDefinition("Mía", "Sugarcane", 2, 3), new CropDefinition("Dâu tây", "Strawberry", 2, 3, 1),
            new CropDefinition("Táo", "Apple", 4, 4, 2), new CropDefinition("Cam", "Orange", 5, 4, 2),
            new CropDefinition("Hoa hồng", "Rose", 2, 2), new CropDefinition("Hoa lan", "Orchid", 3, 2)
        });
    }
}
