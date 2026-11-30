using System;

public abstract class Animal
{
    private static int _nextId = 1;
    private int _id;
    private int _age;
    private int _growthProgress;

    public int Id => _id;
    public AnimalDefinition Definition { get; }
    public int Age => _age;
    public int GrowthProgress => _growthProgress;

    // Chuồng giữ quyền sở hữu để một cá thể không thể được thêm vào hai đàn cùng lúc.
    internal AnimalPen Owner { get; set; }

    // Gắn cấu hình giống và cấp ID mới cho một cá thể bắt đầu từ tuổi, tiến độ bằng 0.
    protected Animal(AnimalDefinition definition)
    {
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        if (_nextId == int.MaxValue) throw new InvalidOperationException("Animal IDs are exhausted.");
        _id = _nextId++;
    }

    // Xác định trưởng thành bằng số ngày nuôi đủ ăn đã tích lũy, không dựa riêng vào tuổi.
    public bool IsAdult() => _growthProgress >= Definition.MaturityDays;

    // Trả sản lượng thịt/cá của cá thể trưởng thành; chưa nhập kho hoặc loại con khỏi đàn.
    public int GetHarvestYield() => IsAdult() ? Definition.HarvestYield : 0;

    // Kết toán một ngày: luôn tăng tuổi, chỉ tăng trưởng hoặc sản xuất khi chuồng đã ăn.
    public int AdvanceOneDay(bool penFed)
    {
        if (_age == int.MaxValue) throw new InvalidOperationException("Animal age limit reached.");
        _age++;
        // Con còn non ở đầu ngày chỉ tăng trưởng, không sản xuất trong ngày trưởng thành.
        if (!IsAdult())
        {
            if (penFed) _growthProgress++;
            return 0;
        }
        return ProduceOneDay(penFed);
    }

    // Để từng nhóm vật nuôi tính sản lượng định kỳ khi cá thể đã trưởng thành từ đầu ngày.
    protected abstract int ProduceOneDay(bool penFed);

    // Chụp bản sao trạng thái cá thể để lưu, không mang theo tham chiếu tới chuồng hoặc cấu hình.
    public virtual AnimalSaveData CaptureState() => new AnimalSaveData {
        Id = _id, Age = _age, GrowthProgress = _growthProgress
    };

    // Khôi phục cá thể chưa thuộc chuồng sau khi kiểm tra ID, tuổi và tiến độ sinh trưởng.
    public virtual void RestoreState(AnimalSaveData data)
    {
        if (Owner != null) throw new InvalidOperationException("Restore animals through their pen registry.");
        ValidateState(data, Definition);
        // Dữ liệu đã hợp lệ trước khi thay cá thể hoặc cập nhật bộ cấp ID.
        EnsureNextId(data.Id + 1);
        _id = data.Id;
        _age = data.Age;
        _growthProgress = data.GrowthProgress;
    }

    // Kiểm tra bản ghi mà không tạo cá thể hay cấp ID mới khi SaveManager đọc thông tin ô lưu.
    internal static void ValidateState(AnimalSaveData data, AnimalDefinition definition)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        if (data.Id < 1 || data.Id == int.MaxValue || data.Age < 0
            || data.GrowthProgress < 0 || data.GrowthProgress > definition.MaturityDays
            || data.GrowthProgress > data.Age
            || (!definition.IsPeriodicProducer && data.ProductionProgress.HasValue))
            throw new ArgumentException("Invalid animal state.");
        if (definition.IsPeriodicProducer && (!data.ProductionProgress.HasValue || data.ProductionProgress.Value < 0
            || data.ProductionProgress.Value >= definition.ProductionCycleDays
            || (data.GrowthProgress < definition.MaturityDays && data.ProductionProgress.Value != 0)))
            throw new ArgumentException("Invalid animal production progress.");
    }

    // Nâng bộ cấp ID sau khi tải; không hạ xuống để tránh tái sử dụng ID đã cấp.
    public static void EnsureNextId(int nextId)
    {
        if (nextId < 1) throw new ArgumentOutOfRangeException(nameof(nextId));
        _nextId = Math.Max(_nextId, nextId);
    }
}
