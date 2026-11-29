using System;
using System.Collections.Generic;

// Danh mục tra cấu hình vật phẩm theo enum; Inventory chỉ giữ số lượng từng loại.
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

    public static ItemCatalog CreateDefault()
    {
        string[] names={
            "Hạt lúa","Hạt ngô","Giống mía","Giống hoa hồng","Giống hoa lan","Giống dâu tây","Cây giống táo","Cây giống cam",
            "Lúa","Ngô","Mía","Hoa hồng","Hoa lan","Dâu tây","Táo","Cam",
            "Trứng gà","Trứng vịt","Sữa bò","Thịt gà","Thịt vịt","Thịt bò","Thịt lợn","Cá",
            "Thức ăn gia cầm","Thức ăn gia súc","Thức ăn cá","Phân tăng năng suất","Phân chín nhanh"
        };
        var items=new List<ItemDefinition>();
        foreach(ItemType type in Enum.GetValues(typeof(ItemType)))
        {
            var category=type<=ItemType.OrangeSeed?ItemCategory.Seed:
                type<=ItemType.Orange?ItemCategory.CropProduct:type<=ItemType.Fish?ItemCategory.AnimalProduct:
                type<=ItemType.FishFeed?ItemCategory.AnimalFeed:ItemCategory.Fertilizer;
            items.Add(new ItemDefinition(type,names[(int)type],category));
        }
        return new ItemCatalog(items);
    }

}
