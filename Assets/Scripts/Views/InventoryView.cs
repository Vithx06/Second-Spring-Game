using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Owns warehouse presentation and filtering; never adds or removes inventory items.
[DisallowMultipleComponent]
public sealed class InventoryView : MonoBehaviour
{
    private IInventory _inventory;
    private readonly Dictionary<ItemType,CropDefinition> _cropsByItem=new Dictionary<ItemType,CropDefinition>();
    private Func<string,Sprite> _findSprite;
    private Action _close;
    private int _filter;
    private Vector2 _scroll;
    private static readonly string[] Filters={"Tất cả","Hạt giống","Sản phẩm","Thức ăn","Phân bón"};

    internal void Initialize(IInventory inventory,IReadOnlyList<CropDefinition> crops,
        Func<string,Sprite> findSprite,Action close)
    {
        _inventory=inventory;
        _findSprite=findSprite;
        _close=close;
        _cropsByItem.Clear();
        foreach(var crop in crops)
        {
            _cropsByItem[crop.SeedItem]=crop;
            _cropsByItem[crop.ProductItem]=crop;
        }
    }
    internal void Draw(FarmGui gui)
    {
        if(_inventory==null)return;
        FarmGui.Board(new Rect(175,125,930,465));
        GUI.Label(new Rect(200,143,820,34),"Nhà kho · tối đa 50 vật tư / 100 sản phẩm mỗi loại",gui.Title);
        if(gui.Button(new Rect(1056,143,30,27),"×")) { _close?.Invoke();return; }
        for(int i=0;i<Filters.Length;i++)if(gui.Button(new Rect(205+i*176,190,165,31),Filters[i]))_filter=i;
        var items=_inventory.GetItems().Where(item=>MatchesFilter(item.Item.Category)).OrderBy(item=>item.Item.Type).ToArray();
        _scroll=GUI.BeginScrollView(new Rect(205,237,880,295),_scroll,new Rect(0,0,855,Mathf.Max(280,Mathf.Ceil(items.Length/6f)*110)));
        try
        {
            for(int i=0;i<items.Length;i++)
            {
                var item=items[i];var rect=new Rect(i%6*142,i/6*110,132,102);
                FarmGui.Fill(rect,new Color32(217,183,121,255));
                if(_cropsByItem.TryGetValue(item.Item.Type,out var crop))
                    FarmGui.Icon(new Rect(rect.x+34,rect.y+4,64,57),_findSprite((item.Item.Category==ItemCategory.Seed?"Seed_":"Product_")+crop.Type));
                else if(item.Item.Category==ItemCategory.Fertilizer)
                    GUI.DrawTexture(new Rect(rect.x+43,rect.y+9,45,45),FarmGui.ToolIcon(item.Item.Type==ItemType.YieldBoostFertilizer?PlantTool.YieldFertilizer:PlantTool.GrowthFertilizer),ScaleMode.ScaleToFit);
                else FarmGui.Icon(new Rect(rect.x+34,rect.y+4,64,57),_findSprite("Item_"+item.Item.Type));
                GUI.Label(new Rect(rect.x+3,rect.y+61,126,25),item.Item.Name,gui.Small);
                GUI.Label(new Rect(rect.x+4,rect.y+82,124,20),item.Quantity+" / "+_inventory.GetMaxQuantity(item.Item.Type),gui.Small);
            }
        }
        finally { GUI.EndScrollView(); }
        GUI.Label(new Rect(205,542,880,28),items.Length==0?"Chưa có vật phẩm thuộc nhóm này.":"Giống được trừ khi gieo; sản phẩm được cộng khi thu hoạch thành công.",gui.Small);
    }
    private bool MatchesFilter(ItemCategory category) => _filter==0
        || (_filter==1 && category==ItemCategory.Seed)
        || (_filter==2 && (category==ItemCategory.CropProduct || category==ItemCategory.AnimalProduct))
        || (_filter==3 && category==ItemCategory.AnimalFeed)
        || (_filter==4 && category==ItemCategory.Fertilizer);
}
