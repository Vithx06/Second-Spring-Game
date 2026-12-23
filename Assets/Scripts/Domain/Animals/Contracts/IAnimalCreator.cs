namespace SecondSpring.Domain.Animals
{
    public interface IAnimalCreator
    {
        // Kiểm tra xem lớp này có thể tạo vật nuôi thuộc loài đã chọn không.
        bool CanCreate(AnimalDefinition definition);

        // Tạo một cá thể mới với ID được cấp.
        Animal CreateAnimal(int id, AnimalDefinition definition);
    }

    public sealed class HarvestOnlyAnimalCreator : IAnimalCreator
    {
        public bool CanCreate(AnimalDefinition definition) => definition?.IsPeriodicProducer == false;
        public Animal CreateAnimal(int id, AnimalDefinition definition) => new HarvestOnlyAnimal(id, definition);
    }

    public sealed class PeriodicProductAnimalCreator : IAnimalCreator
    {
        public bool CanCreate(AnimalDefinition definition) => definition?.IsPeriodicProducer == true;
        public Animal CreateAnimal(int id, AnimalDefinition definition) => new PeriodicProductAnimal(id, definition);
    }
}
