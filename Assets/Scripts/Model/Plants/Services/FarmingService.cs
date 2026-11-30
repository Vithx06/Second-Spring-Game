using System;
using System.Collections.Generic;

// Điều phối trồng trọt: ô đất giữ trạng thái, kho giữ vật phẩm, service nối hai bên.
public sealed class FarmingService : IGameTimeListener,IFarmingQuery
{
    private readonly IInventory _inventory;
    private readonly GameClock _clock;
    private readonly List<FarmPlot> _plots;
    private readonly List<ICropCreator> _creators;
    private readonly Dictionary<ItemType,FertilizerDefinition> _fertilizers;
    private readonly IItemCatalog _items;
    private readonly Dictionary<CropType,CropDefinition> _definitions;

    public FarmingService(IInventory inventory,IEnumerable<FarmPlot> plots,IItemCatalog items,
        IEnumerable<ICropCreator> creators,IEnumerable<FertilizerDefinition> fertilizers,
        GameClock clock,IEnumerable<CropDefinition> definitions=null)
    {
        _inventory=inventory??throw new ArgumentNullException(nameof(inventory));
        _clock=clock??throw new ArgumentNullException(nameof(clock));
        _items=items??throw new ArgumentNullException(nameof(items));
        _plots=new List<FarmPlot>(plots??throw new ArgumentNullException(nameof(plots)));
        _creators=new List<ICropCreator>(creators??throw new ArgumentNullException(nameof(creators)));
        _definitions=new Dictionary<CropType,CropDefinition>();
        foreach(var definition in definitions??CropGameRules.CreateDefinitions())
        {
            if(definition==null)throw new ArgumentException("Null crop definition.");
            _definitions.Add(definition.Type,definition);
        }
        if(_plots.Exists(p=>p==null) || new HashSet<FarmPlot>(_plots).Count!=_plots.Count || _creators.Exists(c=>c==null))
            throw new ArgumentException("Invalid registered farming objects.");
        var ids=new HashSet<int>();
        foreach(var plot in _plots)
            // Mọi ô, kể cả ID 0, phải có ID riêng để lưu và tải lại đúng vị trí.
            if(!ids.Add(plot.Id))throw new ArgumentException("Duplicate plot ID.");
        _fertilizers=new Dictionary<ItemType,FertilizerDefinition>();
        foreach(var fertilizer in fertilizers??throw new ArgumentNullException(nameof(fertilizers)))
        {
            if(fertilizer==null)throw new ArgumentException("Null fertilizer definition.");
            _fertilizers.Add(fertilizer.Item,fertilizer);
        }
    }

    private bool Owns(FarmPlot plot) => plot!=null && _plots.Contains(plot);
    public bool Till(FarmPlot plot) => !_clock.IsStopped && Owns(plot) && plot.StartTilling();

    public bool Plant(FarmPlot plot,CropDefinition definition)
    {
        if(_clock.IsStopped || !Owns(plot) || !plot.CanPlant() || definition==null)return false;
        // Gieo và tải dùng đúng cấu hình đã đăng ký, tránh đổi thông số cây sau khi tải.
        if(!_definitions.TryGetValue(definition.Type,out var registered) || !ReferenceEquals(definition,registered))return false;
        ItemDefinition seed=_items.FindItem(definition.SeedItem);
        if(seed==null || _items.FindItem(definition.ProductItem)==null || _inventory.GetQuantity(definition.SeedItem)<1)return false;
        ICropCreator creator=_creators.Find(c=>c.CanCreate(definition));
        if(creator==null)return false;
        Crop crop=creator.CreateCrop(definition);
        // Kiểm tra cây trước khi trừ hạt. Creator lỗi không được làm mất hạt giống.
        if(crop==null || crop.Owner!=null || crop.State!=CropState.Stage1 || crop.Definition!=definition)return false;
        if(!_inventory.TryRemove(definition.SeedItem,1))return false;
        if(!plot.Plant(crop))
        {
            if(!_inventory.TryAdd(definition.SeedItem,1))throw new InvalidOperationException("Seed rollback failed.");
            return false;
        }
        return true;
    }

    public bool Water(FarmPlot plot)
    {
        if(_clock.IsStopped || !Owns(plot) || plot.CurrentCrop==null)return false;
        bool result=plot.CurrentCrop.Water();
        RemoveDeadCrop(plot);
        return result;
    }

    public bool Fertilize(FarmPlot plot,ItemType fertilizerItem)
    {
        if(_clock.IsStopped || !Owns(plot) || plot.CurrentCrop==null || !plot.CurrentCrop.CanFertilize()
            || !_fertilizers.TryGetValue(fertilizerItem,out var fertilizer))return false;
        ItemDefinition item=_items.FindItem(fertilizerItem);
        if(item==null || !_inventory.TryRemove(fertilizerItem,fertilizer.RequiredQuantity))return false;
        if(plot.CurrentCrop.Fertilize(fertilizer))return true;
        // Nếu bón không thành công thì hoàn lại đúng số lượng phân đã trừ.
        if(!_inventory.TryAdd(fertilizerItem,fertilizer.RequiredQuantity))throw new InvalidOperationException("Fertilizer rollback failed.");
        return false;
    }

    public bool Harvest(FarmPlot plot)
    {
        if(_clock.IsStopped || !Owns(plot) || plot.CurrentCrop==null || !plot.CurrentCrop.CanHarvest())return false;
        Crop crop=plot.CurrentCrop;
        ItemDefinition item=_items.FindItem(crop.Definition.ProductItem);
        if(item==null)return false;
        // Chỉ lấy kết quả làm tròn một lần; kiểm tra kho và cộng kho dùng cùng con số.
        int amount=crop.CalculateYield();
        if(!_inventory.CanAdd(crop.Definition.ProductItem,amount) || !_inventory.TryAdd(crop.Definition.ProductItem,amount))return false;
        if(!crop.Harvest())
        {
            if(!_inventory.TryRemove(crop.Definition.ProductItem,amount))throw new InvalidOperationException("Harvest rollback failed.");
            return false;
        }
        if(crop.State==CropState.Harvested)plot.RemoveCrop(ResidueType.CropRemains);
        return true;
    }

    // GameClock truyền giờ game tới Model; không nhân tốc độ hoặc đổi sang giây lần nữa.
    public void OnTimeElapsed(float deltaTime)
    {
        PlantTime.ValidateDelta(deltaTime);
        if(_clock.IsStopped)return;
        foreach(FarmPlot plot in _plots)
        {
            plot.UpdateTilling(deltaTime);
            if(plot.CurrentCrop==null)continue;
            plot.CurrentCrop.UpdateGrowth(deltaTime);
            RemoveDeadCrop(plot);
        }
    }
    private static void RemoveDeadCrop(FarmPlot plot)
    {
        if(plot.CurrentCrop!=null && plot.CurrentCrop.State==CropState.Dead)plot.RemoveCrop(ResidueType.RottenCrop);
    }
    public void OnHourChanged(int day,int hour) { }
    public void OnDayChanged(int day)
    {
        if(day<1)throw new ArgumentOutOfRangeException(nameof(day));
    }

    public int GetTotalPlotCount() => _plots.Count;
    public int GetPlantedCropCount() => _plots.FindAll(plot=>plot.CurrentCrop!=null).Count;
    public int GetMatureCropCount() => _plots.FindAll(plot=>plot.CurrentCrop!=null && plot.CurrentCrop.CanHarvest()).Count;

    public List<FarmPlotSaveData> CaptureState() => _plots.ConvertAll(plot=>plot.CaptureState());

    // Kiểm tra bản lưu bằng các cây chưa thuộc ô đất; không thay trạng thái nông trại đang chơi.
    internal void ValidateState(IReadOnlyList<FarmPlotSaveData> data) => PrepareRestoredState(data);

    public void RestoreState(IReadOnlyList<FarmPlotSaveData> data)
    {
        var restored=PrepareRestoredState(data);
        // Kiểm tra đủ mọi ô trước khi thay trạng thái để không tải dở nửa nông trại.
        for(int i=0;i<_plots.Count;i++)_plots[i].RestoreState(restored[i].state,restored[i].crop);
    }

    // Dùng cùng một bước kiểm tra cho SaveManager và thao tác khôi phục thực sự.
    private List<(FarmPlotSaveData state,Crop crop)> PrepareRestoredState(IReadOnlyList<FarmPlotSaveData> data)
    {
        if(data==null || data.Count!=_plots.Count)throw new ArgumentException("Invalid farming state.");
        var byId=new Dictionary<int,FarmPlotSaveData>();
        foreach(var state in data)
        {
            if(state==null || byId.ContainsKey(state.Id))throw new ArgumentException("Duplicate or null plot state.");
            byId.Add(state.Id,state);
        }
        var restored=new List<(FarmPlotSaveData state,Crop crop)>();
        var uniqueCrops=new HashSet<Crop>();
        foreach(var plot in _plots)
        {
            if(!byId.TryGetValue(plot.Id,out var state))throw new ArgumentException("Missing plot state.");
            Crop crop=null;
            if(state.CurrentCrop!=null)
            {
                if(!_definitions.TryGetValue(state.CurrentCrop.Type,out var definition))throw new ArgumentException("Unknown crop type.");
                var creator=_creators.Find(candidate=>candidate.CanCreate(definition));
                if(creator==null)throw new ArgumentException("Missing crop creator.");
                crop=creator.CreateCrop(definition);
                if(crop==null || crop.Definition!=definition || crop.Owner!=null || !uniqueCrops.Add(crop))throw new ArgumentException("Invalid restored crop.");
                crop.RestoreState(state.CurrentCrop);
            }
            plot.ValidateRestoredState(state,crop);
            restored.Add((state,crop));
        }
        return restored;
    }
}
