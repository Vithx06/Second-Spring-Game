using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Owns the plant toolbar and coordinates the independent clock and warehouse views.
public sealed class PlantSystemView : MonoBehaviour
{
    [SerializeField] private Sprite[] _soilAndCropSprites;
    [SerializeField] private Sprite[] _itemSprites;
    private readonly Dictionary<string,Sprite> _sprites=new Dictionary<string,Sprite>();
    private readonly FarmGui _gui=new FarmGui();
    private PlantSystemController _controller;
    private InventoryView _inventoryView;
    private GameClockView _clockView;
    private static readonly Rect Toolbar=new Rect(12,565,1256,144);
    private static readonly string[] ToolNames={"Xới đất","Gieo","Tưới nước","Thu hoạch","Phân năng suất","Phân chín nhanh"};

    public void Initialize(PlantSystemController controller)
    {
        _controller=controller;
        _sprites.Clear();
        foreach(var sprite in (_soilAndCropSprites??Array.Empty<Sprite>()).Concat(_itemSprites??Array.Empty<Sprite>()))
            if(sprite)_sprites[sprite.name]=sprite;
        // Existing scenes need no new serialized references or manual component setup.
        _inventoryView=GetComponent<InventoryView>();
        if(!_inventoryView)_inventoryView=gameObject.AddComponent<InventoryView>();
        _clockView=GetComponent<GameClockView>();
        if(!_clockView)_clockView=gameObject.AddComponent<GameClockView>();
        _inventoryView.Initialize(controller.Inventory,controller.Crops,FindSprite,()=>controller.OpenWarehouse(false));
        _clockView.Initialize(controller.Clock);
    }
    public Sprite FindSprite(string name) => _sprites.TryGetValue(name,out var sprite)?sprite:null;
    public bool Covers(Vector2 screen)
    {
        if(!_controller)return false;
        _gui.Layout();
        var point=_gui.ScreenToCanvas(screen);
        return _controller.WarehouseOpen || GameClockView.InputArea.Contains(point)
            || (_controller.Selected && Toolbar.Contains(point));
    }
    private void OnGUI()
    {
        if(!_controller || _controller.Clock==null)return;
        _gui.Layout();_gui.Styles();
        var before=GUI.matrix;
        try
        {
            GUI.matrix=_gui.Matrix;
            _clockView.Draw(_gui);
            if(_controller.WarehouseOpen)_inventoryView.Draw(_gui);
            else
            {
                DrawWaterNeeds();
                if(_controller.Selected)DrawTools();
                else GUI.Label(new Rect(260,15,770,36),_controller.Notice,_gui.Small);
            }
        }
        finally { GUI.matrix=before; }
    }
    private void DrawTools()
    {
        var selected=_controller.Selected;if(!selected)return;
        FarmGui.Board(Toolbar);
        GUI.Label(new Rect(28,572,1160,25),selected.name+" · "+StateText(selected.Model),_gui.Text);
        if(_gui.Button(new Rect(1223,575,30,24),"×")) { _controller.CloseTools();return; }
        for(int i=0;i<_controller.Crops.Length;i++)
        {
            var crop=_controller.Crops[i];var rect=new Rect(25+i*75,605,70,73);
            Color before=GUI.backgroundColor;
            if(_controller.SelectedCrop==crop.Type)GUI.backgroundColor=new Color(.55f,.8f,.40f);
            if(_gui.Button(rect,""))_controller.ChooseCrop(crop.Type);
            GUI.backgroundColor=before;
            FarmGui.Icon(new Rect(rect.x+13,rect.y+2,42,39),FindSprite("Seed_"+crop.Type));
            GUI.Label(new Rect(rect.x,rect.y+40,rect.width,23),crop.Name,_gui.Small);
            GUI.Label(new Rect(rect.x+40,rect.y+2,28,21),_controller.Inventory.GetQuantity(crop.SeedItem).ToString(),_gui.Small);
        }
        for(int i=0;i<6;i++)
        {
            var tool=(PlantTool)i;var rect=new Rect(640+i%3*200,605+i/3*43,190,39);
            if(_gui.Button(rect,""))_controller.ChooseTool(tool);
            GUI.DrawTexture(new Rect(rect.x+3,rect.y+3,32,32),FarmGui.ToolIcon(tool),ScaleMode.ScaleToFit);
            string name=ToolNames[i];
            if(tool==PlantTool.YieldFertilizer)name+=" · "+_controller.Inventory.GetQuantity(ItemType.YieldBoostFertilizer);
            if(tool==PlantTool.GrowthFertilizer)name+=" · "+_controller.Inventory.GetQuantity(ItemType.GrowthBoostFertilizer);
            GUI.Label(new Rect(rect.x+36,rect.y+2,150,34),name,_gui.Small);
        }
        GUI.Label(new Rect(25,681,1205,22),_controller.Notice,_gui.Small);
    }
    private void DrawWaterNeeds()
    {
        foreach(var plot in _controller.Plots)
        {
            var crop=plot.Model.CurrentCrop;
            if(crop==null || !crop.CanWater || crop.WateringCount!=0)continue;
            var screen=_controller.MapCamera.WorldToScreenPoint(plot.transform.position+Vector3.up*.5f);
            var point=_gui.ScreenToCanvas(screen);
            float bob=Mathf.Sin(Time.unscaledTime*3+plot.Model.Id)*3;
            GUI.DrawTexture(new Rect(point.x-10,point.y-24+bob,20,24),FarmToolIcons.Get(FarmToolIcons.Kind.Drop),ScaleMode.ScaleToFit);
        }
    }
    public static string StateText(FarmPlot plot)
    {
        switch(plot.Status)
        {
            case FarmPlotStatus.Untilled:return "Đất chưa xới";
            case FarmPlotStatus.Tilling:return "Đang xới · còn "+GameClock.FormatDuration(plot.TillingTimeRemaining);
            case FarmPlotStatus.ReadyToSow:return "Sẵn sàng gieo";
            case FarmPlotStatus.HaveResidue:return plot.ResidueType==ResidueType.RottenCrop?"Cây chết · xới để dọn":"Còn tàn dư · xới để dọn";
            default:
                var crop=plot.CurrentCrop;
                if(crop==null)return "Đất trống";
                return crop.Definition.Name+" · "+(crop.CanHarvest()?"Đã chín":crop.CanWater && crop.WateringCount==0?"Cần tưới":"Còn "+GameClock.FormatDuration(crop.GrowthTimeRemaining));
        }
    }
}
