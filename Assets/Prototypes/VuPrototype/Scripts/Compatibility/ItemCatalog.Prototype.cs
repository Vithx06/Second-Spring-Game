using System;

public sealed partial class ItemCatalog
{
    public static ItemCategory CategoryOf(ItemType type)
    {
        if(!Enum.IsDefined(typeof(ItemType),type))throw new ArgumentOutOfRangeException(nameof(type));
        if(type<=ItemType.OrangeSeed)return ItemCategory.Seed;
        if(type<=ItemType.Orange)return ItemCategory.CropProduct;
        if(type<=ItemType.Fish)return ItemCategory.AnimalProduct;
        if(type<=ItemType.FishFeed)return ItemCategory.AnimalFeed;
        return ItemCategory.Fertilizer;
    }
}
