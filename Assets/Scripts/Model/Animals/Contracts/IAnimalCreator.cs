public interface IAnimalCreator
{
    // Kiểm tra bộ tạo vật nuôi có tạo được nhóm vật nuôi theo cấu hình này hay không.
    bool CanCreate(AnimalDefinition definition);
    // Tạo một cá thể mới có ID riêng và chưa thuộc chuồng nào.
    Animal CreateAnimal(AnimalDefinition definition);
}
