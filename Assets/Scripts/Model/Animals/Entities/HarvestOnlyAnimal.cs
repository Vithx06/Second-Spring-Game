using System;

public sealed class HarvestOnlyAnimal : Animal
{
    public HarvestOnlyAnimal(AnimalDefinition definition) : base(RequireHarvestOnly(definition)) { }
    protected override int ProduceOneDay(bool penFed) => 0;

    private static AnimalDefinition RequireHarvestOnly(AnimalDefinition definition)
    {
        if (definition == null) throw new ArgumentNullException(nameof(definition));
        if (definition.IsPeriodicProducer) throw new ArgumentException("Animal requires periodic production.");
        return definition;
    }
}
