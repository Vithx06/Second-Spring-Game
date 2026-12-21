namespace SecondSpring.Domain.Animals
{
    public sealed class PeriodicProductAnimalCreator : IAnimalCreator
    {
        public bool CanCreate(AnimalDefinition definition)
        {
            return definition != null && definition.IsPeriodicProducer;
        }

        public Animal CreateAnimal(int id, AnimalDefinition definition)
        {
            return new PeriodicProductAnimal(id, definition);
        }
    }
}
