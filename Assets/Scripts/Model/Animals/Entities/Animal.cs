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
    internal AnimalPen Owner { get; set; }

    protected Animal(AnimalDefinition definition)
    {
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        if (_nextId == int.MaxValue) throw new InvalidOperationException("Animal IDs are exhausted.");
        _id = _nextId++;
    }

    public bool IsAdult() => _growthProgress >= Definition.MaturityDays;
    public int GetHarvestYield() => IsAdult() ? Definition.HarvestYield : 0;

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

    protected abstract int ProduceOneDay(bool penFed);

    public virtual AnimalSaveData CaptureState() => new AnimalSaveData {
        Id = _id, Age = _age, GrowthProgress = _growthProgress
    };

    public virtual void RestoreState(AnimalSaveData data)
    {
        if (Owner != null) throw new InvalidOperationException("Restore animals through their pen registry.");
        if (data == null) throw new ArgumentNullException(nameof(data));
        if (data.Id < 1 || data.Id == int.MaxValue || data.Age < 0
            || data.GrowthProgress < 0 || data.GrowthProgress > Definition.MaturityDays
            || data.GrowthProgress > data.Age
            || (!Definition.IsPeriodicProducer && data.ProductionProgress.HasValue))
            throw new ArgumentException("Invalid animal state.");
        // Dữ liệu đã hợp lệ trước khi thay cá thể hoặc cập nhật bộ cấp ID.
        EnsureNextId(data.Id + 1);
        _id = data.Id;
        _age = data.Age;
        _growthProgress = data.GrowthProgress;
    }

    public static void EnsureNextId(int nextId)
    {
        if (nextId < 1) throw new ArgumentOutOfRangeException(nameof(nextId));
        _nextId = Math.Max(_nextId, nextId);
    }
}
