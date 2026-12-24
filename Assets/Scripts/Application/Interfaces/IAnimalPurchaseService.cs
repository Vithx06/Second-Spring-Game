using SecondSpring.Domain.Animals;

namespace SecondSpring.Application.Interfaces
{
    public interface IAnimalPurchaseService
    {
        AnimalPurchaseResult BuyAnimal(AnimalType type, int quantity, int unitPrice);
    }
}
