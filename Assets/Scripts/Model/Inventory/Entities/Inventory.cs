using System;
using System.Collections.Generic;

// Kho v3 giới hạn theo từng loại: vật tư 50, sản phẩm 100; không giới hạn số loại.
public partial class Inventory : IInventory,IItemCatalog
{
    private readonly Dictionary<ItemType,int> _items=new Dictionary<ItemType,int>();
    private readonly IItemCatalog _catalog;
    public Inventory(IItemCatalog catalog)
    {
        _catalog=catalog??throw new ArgumentNullException(nameof(catalog));
    }

    public ItemDefinition FindItem(ItemType type) => _catalog.FindItem(type);
    public int GetQuantity(ItemType type) => _items.TryGetValue(type,out int quantity)?quantity:0;
    public int GetMaxQuantity(ItemType type)
    {
        var item=_catalog.FindItem(type);
        if(item==null)return 0;
        return item.Category==ItemCategory.CropProduct || item.Category==ItemCategory.AnimalProduct?100:50;
    }
    public int GetRemainingCapacity(ItemType type) => GetMaxQuantity(type)-GetQuantity(type);
    // Trả bản chụp chỉ đọc; giao diện không thể tự sửa Dictionary của kho.
    public IReadOnlyList<ItemStack> GetItems()
    {
        var result=new List<ItemStack>();
        foreach(var pair in _items)result.Add(new ItemStack(_catalog.FindItem(pair.Key),pair.Value));
        return result.AsReadOnly();
    }
    public virtual bool CanAdd(ItemType type,int quantity)
    {
        return quantity>0 && quantity<=GetRemainingCapacity(type);
    }
    public bool TryAdd(ItemType type,int quantity)
    {
        if(!CanAdd(type,quantity))return false;
        _items[type]=GetQuantity(type)+quantity;
        return true;
    }
    public bool TryRemove(ItemType type,int quantity)
    {
        if(quantity<=0 || GetQuantity(type)<quantity)return false;
        int remaining=_items[type]-quantity;
        if(remaining==0)_items.Remove(type);else _items[type]=remaining;
        return true;
    }

    public Dictionary<ItemType,int> CaptureState() => new Dictionary<ItemType,int>(_items);
    public void RestoreState(IDictionary<ItemType,int> data)
    {
        if(data==null)throw new ArgumentNullException(nameof(data));
        var restored=new Dictionary<ItemType,int>();
        foreach(var pair in data)
        {
            if(_catalog.FindItem(pair.Key)==null || pair.Value<0 || pair.Value>GetMaxQuantity(pair.Key))
                throw new ArgumentException("Invalid inventory state.");
            if(pair.Value>0)restored.Add(pair.Key,pair.Value);
        }
        // Chỉ thay kho sau khi đã kiểm tra toàn bộ dữ liệu, tránh tải nửa chừng.
        _items.Clear();
        foreach(var pair in restored)_items.Add(pair.Key,pair.Value);
    }
}
