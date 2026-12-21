using SecondSpring.Domain.Animals;

namespace SecondSpring.Application.Interfaces
{
    // Các thao tác chưa đủ tiền, thức ăn hoặc chỗ chứa thịt phải giữ nguyên dữ liệu.
    public interface IAnimalStore
    {
        bool TrySpend(int amount);
        bool TryConsumeFeed(AnimalCategory category, int quantity);
        bool TryStoreMeat(AnimalType type, int quantity);

        // Trứng và sữa có thể nhập một phần. Trả về số lượng thực nhận.
        int StoreProducts(AnimalType type, int quantity);
    }
}
