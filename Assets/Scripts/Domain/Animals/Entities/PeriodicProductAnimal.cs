using System;

namespace SecondSpring.Domain.Animals
{
    public sealed class PeriodicProductAnimal : Animal
    {
        // Số ngày đã ăn đủ trong chu kỳ sản xuất hiện tại.
        public int ProductionProgress { get; private set; }

        public PeriodicProductAnimal(int id, AnimalDefinition definition) : base(id, definition)
        {
            if (!definition.IsPeriodicProducer)
                throw new ArgumentException("Loài này không cho trứng hoặc sữa.", nameof(definition));
        }

        internal override bool TryRestoreProgress(int age, int growth, int production)
        {
            if (production < 0 || production >= Definition.ProductionCycleDays
                || (production > 0 && (growth != Definition.MaturityDays || production > age - growth)))
                return false;

            if (!base.TryRestoreProgress(age, growth, 0)) return false;
            ProductionProgress = production;
            return true;
        }

        protected override int ProduceOneDay()
        {
            ProductionProgress++;
            if (ProductionProgress < Definition.ProductionCycleDays) return 0;

            // Đủ chu kỳ thì trả sản lượng và bắt đầu chu kỳ mới.
            ProductionProgress = 0;
            return Definition.ProductUnits;
        }
    }
}
