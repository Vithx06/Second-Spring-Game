using System;
using System.Collections.Generic;

public sealed partial class ItemCatalog : IItemCatalog
{
    private readonly Dictionary<ItemType,ItemDefinition> _items=new Dictionary<ItemType,ItemDefinition>();
    public ItemCatalog(IEnumerable<ItemDefinition> items)
    {
        if(items==null)throw new ArgumentNullException(nameof(items));
        foreach(var item in items)Register(item);
    }
    internal void Register(ItemDefinition item)
    {
        if(item==null)throw new ArgumentNullException(nameof(item));
        _items.Add(item.Type,item);
    }
    public ItemDefinition FindItem(ItemType type) => _items.TryGetValue(type,out var item)?item:null;

}
