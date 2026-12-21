using System;
using SecondSpring.Domain.Animals;

namespace SecondSpring.Infrastructure.Persistence
{
    [Serializable]
    public sealed class AnimalSaveData
    {
        public int Id;
        public int Age;
        public int GrowthProgress;
        public int ProductionProgress;

        internal static AnimalSaveData Capture(Animal animal) => new AnimalSaveData
        {
            Id = animal.Id,
            Age = animal.Age,
            GrowthProgress = animal.GrowthProgress,
            ProductionProgress = animal is PeriodicProductAnimal producer ? producer.ProductionProgress : 0
        };
    }
}
