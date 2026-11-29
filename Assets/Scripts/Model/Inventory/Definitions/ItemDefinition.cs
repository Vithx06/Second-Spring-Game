using System;

// Type Object: cấu hình chung của một loại vật phẩm, tách khỏi số lượng trong kho.
public sealed partial class ItemDefinition
{
    public ItemType Type { get; }
    public string Name { get; }
    public ItemCategory Category { get; }

    public ItemDefinition(ItemType type,string name,ItemCategory category)
    {
        if(!Enum.IsDefined(typeof(ItemType),type) || !Enum.IsDefined(typeof(ItemCategory),category) || string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Invalid item definition.");
        Type=type;Name=name;Category=category;
    }

}
