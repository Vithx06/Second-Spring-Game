public interface IAnimalCreator
{
    bool CanCreate(AnimalDefinition definition);
    Animal CreateAnimal(AnimalDefinition definition);
}
