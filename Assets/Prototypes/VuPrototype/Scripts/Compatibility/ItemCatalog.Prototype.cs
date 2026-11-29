using System;

public sealed partial class ItemCatalog
{
    public static ItemCategory CategoryOf(ItemType type)
    {
        if(!Enum.IsDefined(typeof(ItemType),type))throw new ArgumentOutOfRangeException(nameof(type));
        if(type<=ItemType.OrangeSeed)return ItemCategory.Seed;
        if(type<=ItemType.Orange)return ItemCategory.CropProduct;
        if(type<=ItemType.Sturgeon)return ItemCategory.AnimalProduct;
        if(type<=ItemType.FishFeed)return ItemCategory.AnimalFeed;
        if(type<=ItemType.GrowthBoostFertilizer)return ItemCategory.Fertilizer;
        return type==ItemType.Manure?ItemCategory.Manure:ItemCategory.Tool;
    }
}
