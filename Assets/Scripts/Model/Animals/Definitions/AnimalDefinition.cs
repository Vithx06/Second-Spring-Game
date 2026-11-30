using System;

// Các con cùng giống dùng chung cấu hình, không dùng chung tiến độ nuôi.
public sealed class AnimalDefinition
{
    public string Name { get; }
    public AnimalType Type { get; }
    public AnimalCategory Category { get; }
    public int FeedStartHour { get; }
    public int MaturityDays { get; }
    public int ProductionCycleDays { get; }
    public ItemType? ProductItem { get; }
    public int ProductUnits { get; }
    public ItemType HarvestItem { get; }
    public int HarvestYield { get; }
    public bool IsPeriodicProducer => ProductItem.HasValue;

    // Tạo cấu hình giống và kiểm tra lịch ăn, thời gian lớn, sản phẩm và sản lượng hợp lệ.
    public AnimalDefinition(string name, AnimalType type, AnimalCategory category,
        int feedStartHour, int maturityDays, int productionCycleDays,
        ItemType? productItem, int productUnits, ItemType harvestItem, int harvestYield)
    {
        if (string.IsNullOrWhiteSpace(name) || !Enum.IsDefined(typeof(AnimalType), type)
            || !Enum.IsDefined(typeof(AnimalCategory), category)
            || !Enum.IsDefined(typeof(ItemType), harvestItem)
            || (productItem.HasValue && !Enum.IsDefined(typeof(ItemType), productItem.Value)))
            throw new ArgumentException("Invalid animal definition.");
        if (feedStartHour < 0 || feedStartHour > 23) throw new ArgumentOutOfRangeException(nameof(feedStartHour));
        if (maturityDays < 1) throw new ArgumentOutOfRangeException(nameof(maturityDays));
        if (harvestYield < 1) throw new ArgumentOutOfRangeException(nameof(harvestYield));
        // Loài có trứng/sữa phải có chu kỳ và sản lượng dương; loài chỉ thu thịt/cá để cả hai bằng 0.
        if (productionCycleDays < 0 || productUnits < 0
            || (productItem.HasValue && (productionCycleDays == 0 || productUnits == 0))
            || (!productItem.HasValue && (productionCycleDays != 0 || productUnits != 0)))
            throw new ArgumentException("Inconsistent periodic production configuration.");

        Name = name;
        Type = type;
        Category = category;
        FeedStartHour = feedStartHour;
        MaturityDays = maturityDays;
        ProductionCycleDays = productionCycleDays;
        ProductItem = productItem;
        ProductUnits = productUnits;
        HarvestItem = harvestItem;
        HarvestYield = harvestYield;
    }

    // Tạo cấu hình mặc định của năm loài theo đặc tả v3; không tạo cá thể vật nuôi.
    public static AnimalDefinition[] CreateDefaults() => new[] {
        new AnimalDefinition("Gà", AnimalType.Chicken, AnimalCategory.Poultry, 7, 3, 1, ItemType.ChickenEgg, 1, ItemType.ChickenMeat, 2),
        new AnimalDefinition("Vịt", AnimalType.Duck, AnimalCategory.Poultry, 9, 4, 2, ItemType.DuckEgg, 1, ItemType.DuckMeat, 3),
        new AnimalDefinition("Bò", AnimalType.Cow, AnimalCategory.Livestock, 14, 7, 2, ItemType.Milk, 2, ItemType.CowMeat, 8),
        new AnimalDefinition("Lợn", AnimalType.Pig, AnimalCategory.Livestock, 11, 5, 0, null, 0, ItemType.PigMeat, 6),
        new AnimalDefinition("Cá", AnimalType.Fish, AnimalCategory.Fish, 17, 4, 0, null, 0, ItemType.Fish, 1)
    };
}
