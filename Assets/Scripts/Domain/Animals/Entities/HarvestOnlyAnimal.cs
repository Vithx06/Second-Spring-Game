using System;

namespace SecondSpring.Domain.Animals
{
    public sealed class HarvestOnlyAnimal : Animal
    {
        public HarvestOnlyAnimal(int id, AnimalDefinition definition) : base(id, definition)
        {
            if (definition.IsPeriodicProducer)
                throw new ArgumentException("Loài này có sản phẩm định kỳ.", nameof(definition));
        }

        // Lợn và cá chỉ cho thịt khi thu hoạch.
        protected override int ProduceOneDay(bool penFed) => 0;
    }
}
