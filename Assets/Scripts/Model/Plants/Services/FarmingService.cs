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

    // Kiểm tra ván và quyền quản lý ô đất trước mọi thao tác của người chơi.
    private void RequirePlot(FarmPlot plot,string action)
    {
        if(_clock.IsStopped)throw new GameNotRunningException(action);
        if(plot==null || !_plots.Contains(plot))throw new InvalidActionException(action,"Ô đất không thuộc nông trại.");
    }

    // Bắt đầu xới một ô hợp lệ; không nhận thêm lượt xới trên ô đang xử lý hoặc đang có cây.
    public void Till(FarmPlot plot)
    {
        RequirePlot(plot,"xới đất");
        if(!plot.StartTilling())throw new InvalidActionException("xới đất","Ô đất đang xới, đã sẵn sàng gieo hoặc đang có cây.");
    }

    // Gieo đúng cấu hình đã đăng ký và chỉ tiêu hao một hạt sau khi cây mới được kiểm tra.
    public void Plant(FarmPlot plot,CropDefinition definition)
    {
        RequirePlot(plot,"gieo hạt");
        if(!plot.CanPlant())throw new InvalidActionException("gieo hạt","Ô đất chưa sẵn sàng gieo.");
        if(definition==null)throw new ArgumentNullException(nameof(definition));
        // Gieo và tải dùng đúng cấu hình đã đăng ký, tránh đổi thông số cây sau khi tải.
        if(!_definitions.TryGetValue(definition.Type,out var registered) || !ReferenceEquals(definition,registered))
            throw new InvalidActionException("gieo hạt","Giống cây chưa được đăng ký cho nông trại.");
        ItemDefinition seed=_items.FindItem(definition.SeedItem);
        if(seed==null || _items.FindItem(definition.ProductItem)==null)throw new InvalidOperationException("Missing crop item configuration.");
        int available=_inventory.GetQuantity(definition.SeedItem);
        if(available<1)throw new InsufficientItemsException(definition.SeedItem,1,available);
        ICropCreator creator=_creators.Find(c=>c.CanCreate(definition));
        if(creator==null)throw new InvalidOperationException("Missing crop creator.");
        Crop crop=creator.CreateCrop(definition);
        // Kiểm tra cây trước khi trừ hạt. Creator lỗi không được làm mất hạt giống.
        if(crop==null || crop.Owner!=null || crop.State!=CropState.Stage1 || crop.Definition!=definition)
            throw new InvalidOperationException("Invalid crop creator result.");
        if(!_inventory.TryRemove(definition.SeedItem,1))
            throw new InsufficientItemsException(definition.SeedItem,1,_inventory.GetQuantity(definition.SeedItem));
        if(!plot.Plant(crop))
        {
            RequireRollback(_inventory.TryAdd(definition.SeedItem,1),"gieo hạt");
            throw new InvalidActionException("gieo hạt","Ô đất không thể nhận cây mới.");
        }
    }

    // Tưới cây đang phát triển; lượt tưới thứ năm vẫn làm cây chết theo luật.
    public void Water(FarmPlot plot)
    {
        RequirePlot(plot,"tưới nước");
        if(plot.CurrentCrop==null || !plot.CurrentCrop.Water())
            throw new InvalidActionException("tưới nước","Ô đất không có cây đang phát triển.");
        RemoveDeadCrop(plot);
    }

    // Bón một lần trong đời cây; hoàn lại phân nếu cây từ chối sau khi đã lấy phân khỏi kho.
    public void Fertilize(FarmPlot plot,ItemType fertilizerItem)
    {
        RequirePlot(plot,"bón phân");
        if(plot.CurrentCrop==null || !plot.CurrentCrop.CanFertilize())
            throw new InvalidActionException("bón phân","Cây chưa thể bón hoặc đã được bón phân.");
        if(!_fertilizers.TryGetValue(fertilizerItem,out var fertilizer))
            throw new InvalidActionException("bón phân","Vật phẩm không phải loại phân được hỗ trợ.");
        ItemDefinition item=_items.FindItem(fertilizerItem);
        if(item==null)throw new InvalidOperationException("Missing fertilizer item configuration.");
        if(!_inventory.TryRemove(fertilizerItem,fertilizer.RequiredQuantity))
            throw new InsufficientItemsException(fertilizerItem,fertilizer.RequiredQuantity,_inventory.GetQuantity(fertilizerItem));
        if(plot.CurrentCrop.Fertilize(fertilizer))return;
        // Nếu bón không thành công thì hoàn lại đúng số lượng phân đã trừ.
        RequireRollback(_inventory.TryAdd(fertilizerItem,fertilizer.RequiredQuantity),"bón phân");
        throw new InvalidActionException("bón phân","Cây không thể nhận loại phân này.");
    }

    // Nhập đủ sản lượng đã chốt rồi mới thu cây; thiếu chỗ kho giữ nguyên cây và sản lượng.
    public void Harvest(FarmPlot plot)
    {
        RequirePlot(plot,"thu hoạch");
        if(plot.CurrentCrop==null || !plot.CurrentCrop.CanHarvest())
            throw new InvalidActionException("thu hoạch","Ô đất không có cây chín.");
        Crop crop=plot.CurrentCrop;
        ItemDefinition item=_items.FindItem(crop.Definition.ProductItem);
        if(item==null)throw new InvalidOperationException("Missing crop product configuration.");
        // Chỉ lấy kết quả làm tròn một lần; kiểm tra kho và cộng kho dùng cùng con số.
        int amount=crop.CalculateYield();
        if(!_inventory.CanAdd(crop.Definition.ProductItem,amount) || !_inventory.TryAdd(crop.Definition.ProductItem,amount))
            throw new InventoryFullException(crop.Definition.ProductItem,amount,_inventory.GetRemainingCapacity(crop.Definition.ProductItem));
        if(!crop.Harvest())
        {
            RequireRollback(_inventory.TryRemove(crop.Definition.ProductItem,amount),"thu hoạch cây");
            throw new InvalidActionException("thu hoạch","Cây không thể hoàn tất lượt thu.");
        }
        if(crop.State==CropState.Harvested)plot.RemoveCrop(ResidueType.CropRemains);
    }

    // Dừng ván trước khi báo lỗi nghiêm trọng nếu giao dịch không thể hoàn nguyên.
    private void RequireRollback(bool restored,string action)
    {
        if(restored)return;
        _clock.Stop();
        throw new TransactionRollbackException(action);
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
