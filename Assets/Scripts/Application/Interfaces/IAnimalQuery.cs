using System.Collections.Generic;
using SecondSpring.Domain.Animals;

namespace SecondSpring.Application.Interfaces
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
