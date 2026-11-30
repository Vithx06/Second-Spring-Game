using System;

public sealed partial class ItemDefinition
{
    // Hai thành viên này dành cho prototype cũ. Kho và trồng trọt mới không dùng string ID.
    public string Id => ItemIdentifiers.GetId(Type);
    public ItemDefinition(string id,string name,int maxStackSize=50)
        :this(ItemIdentifiers.Parse(id),name,ItemCatalog.CategoryOf(ItemIdentifiers.Parse(id)))
    {
        if(maxStackSize<1)throw new ArgumentOutOfRangeException(nameof(maxStackSize));
    }
}
