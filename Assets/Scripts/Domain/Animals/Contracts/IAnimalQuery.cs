using System.Collections.Generic;

namespace SecondSpring.Domain.Animals
{
    public interface IAnimalQuery
    {
        int GetOwnedCount(AnimalType type);
        int GetAdultCount(AnimalType type);
        IReadOnlyList<int> GetAdultIds(AnimalType type);
        int GetCapacity(AnimalType type);
        int GetTotalAnimalCount();
    }
}
