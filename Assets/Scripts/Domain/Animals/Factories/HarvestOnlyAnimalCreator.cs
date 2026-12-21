namespace SecondSpring.Domain.Animals
{
    public sealed class HarvestOnlyAnimalCreator : IAnimalCreator
    {
        public bool CanCreate(AnimalDefinition definition)
        {
            return definition != null && !definition.IsPeriodicProducer;
        }

        public Animal CreateAnimal(int id, AnimalDefinition definition)
        {
            return new HarvestOnlyAnimal(id, definition);
        }
    }
}
