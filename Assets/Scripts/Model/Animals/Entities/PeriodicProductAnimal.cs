using System;

public sealed class PeriodicProductAnimal : Animal
{
    private int _productionProgress;
    public int ProductionProgress => _productionProgress;

    public PeriodicProductAnimal(AnimalDefinition definition) : base(RequirePeriodic(definition)) { }

    protected override int ProduceOneDay(bool penFed)
    {
        if (!penFed) return 0;
        _productionProgress++;
        if (_productionProgress < Definition.ProductionCycleDays) return 0;
        _productionProgress = 0;
        return Definition.ProductUnits;
    }

    public override AnimalSaveData CaptureState()
    {
        var data = base.CaptureState();
        data.ProductionProgress = _productionProgress;
        return data;
    }

    public override void RestoreState(AnimalSaveData data)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        if (!data.ProductionProgress.HasValue || data.ProductionProgress.Value < 0
            || data.ProductionProgress.Value >= Definition.ProductionCycleDays
            || (data.GrowthProgress < Definition.MaturityDays && data.ProductionProgress.Value != 0))
            throw new ArgumentException("Invalid animal production progress.");
        base.RestoreState(data);
        _productionProgress = data.ProductionProgress.Value;
    }

    private static AnimalDefinition RequirePeriodic(AnimalDefinition definition)
    {
        if (definition == null) throw new ArgumentNullException(nameof(definition));
        if (!definition.IsPeriodicProducer) throw new ArgumentException("Animal does not produce periodic products.");
        return definition;
    }
}
