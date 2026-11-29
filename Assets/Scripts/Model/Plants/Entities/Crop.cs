using System;

// Mỗi đối tượng là một cây cụ thể; các cây cùng giống dùng chung CropDefinition.
public abstract partial class Crop
{
    private readonly CropDefinition _definition;
    private CropState _state = CropState.Stage1;
    // Nhóm dữ liệu của giai đoạn đang lớn: lượt tưới, thời gian lớn và thời gian chịu hạn.
    private int _wateringCount;
    private float _growthTimeRemaining;
    private float _waterDeprivationElapsedTime;
    private bool _hasDroughtPenalty;
    // Hiệu quả phân bón tồn tại suốt đời cây; hệ số thời gian áp dụng cả lúc tái sinh.
    private FertilizerType _fertilizerType;
    private float _yieldBonus;
    private float _ripeElapsedTime;
    private float _pendingStageTimeMultiplier = 1f;
    // Chốt sản lượng đúng một lần khi chín; kho đầy hoặc tải ván không được bốc lại.
    private int? _committedYield;
    private readonly Func<double> _random;
    private static readonly Random Random = new Random();
    internal FarmPlot Owner { get; set; }

    public CropDefinition Definition => _definition;
    public CropState State => _state;
    public int WateringCount => _wateringCount;
    public float GrowthTimeRemaining => _growthTimeRemaining;
    public float WaterDeprivationElapsedTime => _waterDeprivationElapsedTime;
    public bool HasDroughtPenalty => _hasDroughtPenalty;
    public FertilizerType FertilizerType => _fertilizerType;
    public float RipeElapsedTime => _ripeElapsedTime;
    public int? CommittedYield => _committedYield;
    // Cây tái sinh cũng cần tưới như hai giai đoạn sinh trưởng đầu.
    public bool CanWater => _state==CropState.Stage1 || _state==CropState.Stage2 || _state==CropState.Regrowing;

    protected Crop(CropDefinition definition, Func<double> random = null)
    {
        _definition = definition ?? throw new ArgumentNullException(nameof(definition));
        _growthTimeRemaining = definition.Stage1Duration;
        _random = random ?? (() => Random.NextDouble());
    }

    public bool Water()
    {
        if (!CanWater) return false;
        // Mỗi giai đoạn cần tưới lại; tưới đến lần thứ năm làm cây chết.
        _wateringCount++;
        _waterDeprivationElapsedTime = 0;
        if (_wateringCount >= 5) Die();
        return true;
    }

    public bool CanFertilize() => CanWater
        && _fertilizerType == FertilizerType.None;

    public bool Fertilize(FertilizerDefinition fertilizer)
    {
        if(!CanFertilize() || fertilizer==null)return false;
        float remaining=_growthTimeRemaining*fertilizer.TimeMultiplier;
        if(!PlantTime.IsValid(remaining) || remaining<=0)return false;
        // Chỉ nhận một loại phân trong cả đời cây, kể cả cây thu hoạch nhiều lần.
        _fertilizerType=fertilizer.Type;
        _yieldBonus=fertilizer.YieldBonus;
        _growthTimeRemaining=remaining;
        _pendingStageTimeMultiplier=fertilizer.TimeMultiplier;
        return true;
    }

    public void UpdateGrowth(float deltaTime)
    {
        PlantTime.ValidateDelta(deltaTime);
        // Tiêu thụ cả phần thời gian dư ở trạng thái kế tiếp để không bỏ qua hạn hoặc thối cây.
        while (deltaTime > 0)
        {
            if (_state == CropState.Dead || _state == CropState.Harvested) return;
            if (_state == CropState.Ripe)
            {
                _ripeElapsedTime += deltaTime;
                if (_ripeElapsedTime >= _definition.RotThreshold) Die();
                return;
            }
            // Chưa tưới thì cây dừng lớn, nhưng thời gian chịu hạn vẫn tăng.
            if (_wateringCount == 0)
            {
                _waterDeprivationElapsedTime += deltaTime;
                if (_waterDeprivationElapsedTime >= _definition.DroughtPenaltyThreshold) _hasDroughtPenalty = true;
                if (_waterDeprivationElapsedTime >= _definition.DroughtDeathThreshold) Die();
                return;
            }
            if (deltaTime < _growthTimeRemaining)
            {
                _growthTimeRemaining -= deltaTime;
                return;
            }
            deltaTime -= _growthTimeRemaining;
            _wateringCount = 0;
            _waterDeprivationElapsedTime = 0;
            if (_state == CropState.Stage1)
            {
                _state = CropState.Stage2;
                _growthTimeRemaining = _definition.Stage2Duration * _pendingStageTimeMultiplier;
            }
            else
            {
                _state = CropState.Ripe;
                _growthTimeRemaining = 0;
                _ripeElapsedTime = 0;
                _pendingStageTimeMultiplier = 1f;
                _committedYield = ComputeYield();
            }
        }
    }

    public bool CanHarvest() => _state == CropState.Ripe;

    public int CalculateYield()
    {
        if(_committedYield.HasValue)return _committedYield.Value;
        int quantity=ComputeYield();
        if(CanHarvest())_committedYield=quantity;
        return quantity;
    }

    private int ComputeYield()
    {
        // Tăng/giảm đều tính trên năng suất gốc. Đuôi 0,5 được làm tròn ngẫu nhiên.
        double amount = _definition.BaseYield * (1d + _yieldBonus - (_hasDroughtPenalty ? 0.25d : 0));
        if (amount > int.MaxValue) throw new OverflowException("Crop yield exceeds item capacity.");
        int lower = (int)Math.Floor(amount);
        double fraction = amount - lower;
        if (Math.Abs(fraction - 0.5d) < 0.000001d)
        {
            double roll=_random();
            if(double.IsNaN(roll) || roll<0 || roll>=1)throw new InvalidOperationException("Invalid yield random value.");
            return lower+(roll<0.5d?0:1);
        }
        return fraction < 0.5d ? lower : lower + 1;
    }

    public abstract bool Harvest();
    private void Die() { _state=CropState.Dead;_committedYield=null; }
    protected void MarkHarvested() { _state=CropState.Harvested;_committedYield=null; }
    protected void BeginRegrowth()
    {
        _state = CropState.Regrowing;
        _wateringCount = 0;
        _waterDeprivationElapsedTime = 0;
        _ripeElapsedTime = 0;
        // Phân chín nhanh chỉ tác động lần chín kế tiếp; lứa mới dùng thời gian tái sinh gốc.
        _growthTimeRemaining = _definition.RegrowthDuration;
        _pendingStageTimeMultiplier = 1f;
        _committedYield = null;
        // Phân bón và hình phạt thiếu nước theo suốt đời cây, không được làm mới mỗi lần hái.
    }

    public CropSaveData CaptureState() => new CropSaveData {
        Type=Definition.Type,State=_state,WateringCount=_wateringCount,
        GrowthTimeRemaining=_growthTimeRemaining,WaterDeprivationElapsedTime=_waterDeprivationElapsedTime,
        HasDroughtPenalty=_hasDroughtPenalty,FertilizerType=_fertilizerType,YieldBonus=_yieldBonus,
        RipeElapsedTime=_ripeElapsedTime,PendingStageTimeMultiplier=_pendingStageTimeMultiplier,
        HasCommittedYield=_committedYield.HasValue,CommittedYield=_committedYield.GetValueOrDefault()
    };

    public void RestoreState(CropSaveData data)
    {
        if(data==null || data.Type!=Definition.Type || !Enum.IsDefined(typeof(CropState),data.State)
            || !Enum.IsDefined(typeof(FertilizerType),data.FertilizerType)
            || data.WateringCount<0 || data.WateringCount>5
            || !PlantTime.IsValid(data.GrowthTimeRemaining) || !PlantTime.IsValid(data.WaterDeprivationElapsedTime)
            || !PlantTime.IsValid(data.YieldBonus) || data.YieldBonus>1
            || !PlantTime.IsValid(data.RipeElapsedTime) || !PlantTime.IsValid(data.PendingStageTimeMultiplier)
            || data.PendingStageTimeMultiplier<=0 || data.PendingStageTimeMultiplier>1
            || data.CommittedYield<0 || (data.HasCommittedYield && data.State!=CropState.Ripe)
            || (data.State==CropState.Regrowing && Definition.HarvestType!=HarvestType.Regrowing))
            throw new ArgumentException("Invalid crop state.");
        bool growing=data.State==CropState.Stage1 || data.State==CropState.Stage2 || data.State==CropState.Regrowing;
        if((growing && (data.GrowthTimeRemaining<=0 || data.WateringCount>=5 || data.HasCommittedYield))
            || (data.State==CropState.Ripe && (data.GrowthTimeRemaining!=0 || data.WateringCount!=0
                || !data.HasCommittedYield || data.RipeElapsedTime>=Definition.RotThreshold))
            || (data.FertilizerType==FertilizerType.None && (data.YieldBonus!=0 || data.PendingStageTimeMultiplier!=1)))
            throw new ArgumentException("Inconsistent crop state.");
        if(data.HasCommittedYield)
        {
            double amount=Definition.BaseYield*(1d+data.YieldBonus-(data.HasDroughtPenalty?0.25d:0));
            double lower=Math.Floor(amount),fraction=amount-lower;
            bool valid=Math.Abs(fraction-.5d)<.000001d
                ? data.CommittedYield==lower || data.CommittedYield==lower+1
                : data.CommittedYield==(fraction<.5d?lower:lower+1);
            if(!valid)throw new ArgumentException("Invalid committed crop yield.");
        }
        _state=data.State;
        _wateringCount=data.WateringCount;
        _growthTimeRemaining=data.GrowthTimeRemaining;
        _waterDeprivationElapsedTime=data.WaterDeprivationElapsedTime;
        _hasDroughtPenalty=data.HasDroughtPenalty;
        _fertilizerType=data.FertilizerType;
        _yieldBonus=data.YieldBonus;
        _ripeElapsedTime=data.RipeElapsedTime;
        _pendingStageTimeMultiplier=data.PendingStageTimeMultiplier;
        _committedYield=data.HasCommittedYield?(int?)data.CommittedYield:null;
    }
}
