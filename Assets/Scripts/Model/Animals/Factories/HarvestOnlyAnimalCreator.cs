using System;

public sealed class HarvestOnlyAnimalCreator : IAnimalCreator
{
    // Chỉ nhận cấu hình của nhóm vật nuôi không tạo trứng/sữa định kỳ.
    public bool CanCreate(AnimalDefinition definition) => definition != null && !definition.IsPeriodicProducer;
    // Tạo một con non chỉ cho sản phẩm khi thu hoạch cá thể trưởng thành.
    public Animal CreateAnimal(AnimalDefinition definition)
    {
        if (!CanCreate(definition)) throw new ArgumentException("Unsupported animal production type.");
        return new HarvestOnlyAnimal(definition);
    }
}
