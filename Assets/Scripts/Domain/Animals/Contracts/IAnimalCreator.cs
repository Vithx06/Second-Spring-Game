namespace SecondSpring.Domain.Animals
{
    public interface IAnimalCreator
    {
        // Kiểm tra xem lớp này có thể tạo vật nuôi thuộc loài đã chọn không.
        bool CanCreate(AnimalDefinition definition);

        // Tạo một cá thể mới với ID được cấp.
        Animal CreateAnimal(int id, AnimalDefinition definition);
    }
}
