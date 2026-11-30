using System;

public sealed class PeriodicProductAnimalCreator : IAnimalCreator
{
    // Chỉ nhận cấu hình của nhóm vật nuôi có sản phẩm định kỳ như trứng hoặc sữa.
    public bool CanCreate(AnimalDefinition definition) => definition != null && definition.IsPeriodicProducer;
    // Tạo một con non có bộ đếm chu kỳ sản xuất riêng.
    public Animal CreateAnimal(AnimalDefinition definition)
    {
        if (!CanCreate(definition)) throw new ArgumentException("Unsupported animal production type.");
        return new PeriodicProductAnimal(definition);
    }
}
