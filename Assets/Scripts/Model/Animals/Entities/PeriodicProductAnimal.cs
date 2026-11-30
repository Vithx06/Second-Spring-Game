using System;

public sealed class PeriodicProductAnimal : Animal
{
    private int _productionProgress;
    public int ProductionProgress => _productionProgress;

    // Tạo cá thể cho trứng/sữa với tiến độ sản xuất ban đầu bằng 0.
    public PeriodicProductAnimal(AnimalDefinition definition) : base(RequirePeriodic(definition)) { }

    // Tích một ngày đủ ăn; đủ chu kỳ thì trả sản lượng và bắt đầu chu kỳ mới.
    protected override int ProduceOneDay(bool penFed)
    {
        // Bỏ ăn chỉ tạm dừng, không xóa tiến độ sản xuất đã tích từ các ngày trước.
        if (!penFed) return 0;
        _productionProgress++;
        if (_productionProgress < Definition.ProductionCycleDays) return 0;
        _productionProgress = 0;
        return Definition.ProductUnits;
    }

    // Bổ sung tiến độ sản xuất vào dữ liệu lưu chung của cá thể.
    public override AnimalSaveData CaptureState()
    {
        var data = base.CaptureState();
        data.ProductionProgress = _productionProgress;
        return data;
    }

    // Kiểm tra chu kỳ sản xuất trước khi khôi phục cả trạng thái chung và tiến độ sản xuất.
    public override void RestoreState(AnimalSaveData data)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        if (!data.ProductionProgress.HasValue || data.ProductionProgress.Value < 0
            || data.ProductionProgress.Value >= Definition.ProductionCycleDays
            || (data.GrowthProgress < Definition.MaturityDays && data.ProductionProgress.Value != 0))
            throw new ArgumentException("Invalid animal production progress.");
        // Con non chưa được tích sản xuất; dữ liệu lỗi phải bị từ chối trước khi đổi ID hoặc tuổi.
        base.RestoreState(data);
        _productionProgress = data.ProductionProgress.Value;
    }

    // Kiểm tra cấu hình có sản phẩm định kỳ trước khi lớp cha cấp ID.
    private static AnimalDefinition RequirePeriodic(AnimalDefinition definition)
    {
        if (definition == null) throw new ArgumentNullException(nameof(definition));
        if (!definition.IsPeriodicProducer) throw new ArgumentException("Animal does not produce periodic products.");
        return definition;
    }
}
