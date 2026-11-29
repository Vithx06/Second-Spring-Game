// Một ô giữ tối đa một cây. ID ổn định giúp khôi phục đúng ô khi lưu/tải.
public partial class FarmPlot
{
    private readonly int _id;
    private FarmPlotStatus _status;
    private Crop _currentCrop;
    private readonly float _tillingDuration;
    private float _tillingTimeRemaining;
    private ResidueType _residueType;

    public FarmPlot(int id,float tillingDuration)
    {
        if(id<0)throw new System.ArgumentOutOfRangeException(nameof(id));
        _id=id;
        PlantTime.RequirePositive(tillingDuration, nameof(tillingDuration));
        _tillingDuration = tillingDuration;
        _status = FarmPlotStatus.Untilled;
        _residueType = ResidueType.None;
    }
    public int Id => _id;
    public FarmPlotStatus Status => _status;
    public Crop CurrentCrop => _currentCrop;
    public ResidueType ResidueType => _residueType;
    public float TillingTimeRemaining => _tillingTimeRemaining;
    // Chỉ đất chưa xới hoặc còn tàn dư mới nhận yêu cầu xới.
    public bool CanTill() => _status == FarmPlotStatus.Untilled || _status == FarmPlotStatus.HaveResidue;
    public bool StartTilling()
    {
        if (!CanTill()) return false;
        _tillingTimeRemaining = _tillingDuration;
        _status = FarmPlotStatus.Tilling;
        return true;
    }
    public void UpdateTilling(float deltaTime)
    {
        PlantTime.ValidateDelta(deltaTime);
        if (_status != FarmPlotStatus.Tilling) return;
        // Chặn thời gian ở 0; hoàn tất mới dọn tàn dư và cho phép gieo.
        _tillingTimeRemaining = System.Math.Max(0, _tillingTimeRemaining - deltaTime);
        if (_tillingTimeRemaining > 0) return;
        _residueType = ResidueType.None;
        _status = FarmPlotStatus.ReadyToSow;
    }
    public bool CanPlant() => _status == FarmPlotStatus.ReadyToSow && _currentCrop == null;
    public bool Plant(Crop crop)
    {
        if (!CanPlant() || crop == null || crop.Owner != null || crop.State != CropState.Stage1) return false;
        // Một cây chỉ được thuộc về một ô đất.
        _currentCrop = crop;
        crop.Owner = this;
        _status = FarmPlotStatus.HavePlant;
        return true;
    }
    public void RemoveCrop(ResidueType residueType)
    {
        if (_currentCrop == null) return;
        bool harvested = _currentCrop.State == CropState.Harvested && residueType == ResidueType.CropRemains;
        bool dead = _currentCrop.State == CropState.Dead && residueType == ResidueType.RottenCrop;
        if (!harvested && !dead) throw new System.InvalidOperationException("Only finished crops can be removed with matching residue.");
        // Chỉ cây đã thu hoạch xong hoặc đã chết mới được rời ô đất.
        _currentCrop.Owner = null;
        _currentCrop = null;
        _residueType = residueType;
        _status = FarmPlotStatus.HaveResidue;
    }

    public FarmPlotSaveData CaptureState() => new FarmPlotSaveData {
        Id=_id,Status=_status,TillingTimeRemaining=_tillingTimeRemaining,
        ResidueType=_residueType,CurrentCrop=_currentCrop?.CaptureState()
    };

    internal void ValidateRestoredState(FarmPlotSaveData data,Crop crop)
    {
        if(data==null || data.Id!=_id || !System.Enum.IsDefined(typeof(FarmPlotStatus),data.Status)
            || !System.Enum.IsDefined(typeof(ResidueType),data.ResidueType)
            || !PlantTime.IsValid(data.TillingTimeRemaining) || data.TillingTimeRemaining>_tillingDuration
            || ((data.CurrentCrop==null)!=(crop==null)) || (crop!=null && (crop.Owner!=null
                || crop.Definition.Type!=data.CurrentCrop.Type || crop.State!=data.CurrentCrop.State)))
            throw new System.ArgumentException("Invalid plot state.");
        if((data.Status==FarmPlotStatus.HavePlant)!=(crop!=null)
            || (data.Status==FarmPlotStatus.Tilling && data.TillingTimeRemaining<=0)
            || (data.Status!=FarmPlotStatus.Tilling && data.TillingTimeRemaining!=0)
            || (data.Status==FarmPlotStatus.HaveResidue && data.ResidueType==ResidueType.None)
            || (data.Status!=FarmPlotStatus.HaveResidue && data.Status!=FarmPlotStatus.Tilling && data.ResidueType!=ResidueType.None)
            || (crop!=null && (crop.State==CropState.Dead || crop.State==CropState.Harvested)))
            throw new System.ArgumentException("Inconsistent plot state.");
    }

    public void RestoreState(FarmPlotSaveData data,Crop crop)
    {
        ValidateRestoredState(data,crop);
        if(_currentCrop!=null)_currentCrop.Owner=null;
        _status=data.Status;
        _tillingTimeRemaining=data.TillingTimeRemaining;
        _residueType=data.ResidueType;
        _currentCrop=crop;
        if(crop!=null)crop.Owner=this;
    }
}
