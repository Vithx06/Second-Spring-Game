using System;

public sealed class HarvestOnlyAnimalCreator : IAnimalCreator
{
    public bool CanCreate(AnimalDefinition definition) => definition != null && !definition.IsPeriodicProducer;
    public Animal CreateAnimal(AnimalDefinition definition)
    {
        if (!CanCreate(definition)) throw new ArgumentException("Unsupported animal production type.");
        return new HarvestOnlyAnimal(definition);
    }
}
