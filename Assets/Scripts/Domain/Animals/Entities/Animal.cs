using System;

namespace SecondSpring.Domain.Animals
{
    public abstract class Animal
    {
        public int Id { get; }
        public AnimalDefinition Definition { get; }
        public int Age { get; private set; }
        public int GrowthProgress { get; private set; }
        public bool IsDead => Age >= Definition.MaxAgeDays;

        protected Animal(int id, AnimalDefinition definition)
        {
            if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));

            Id = id;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        }

        // Mức trưởng thành phụ thuộc vào số ngày được ăn đủ.
        public bool IsAdult() => GrowthProgress >= Definition.MaturityDays;

        public int GetHarvestYield() => !IsDead && IsAdult() ? Definition.HarvestYield : 0;

        // Trả về số trứng hoặc lượng sữa tạo ra khi kết thúc ngày.
        public int AdvanceOneDay(bool penFed)
        {
            if (IsDead) return 0;

            // Vật nuôi vẫn tăng tuổi khi bỏ ăn. Con chết già không tạo sản phẩm.
            Age++;
            if (IsDead || !penFed) return 0;

            // Con vừa trưởng thành chỉ bắt đầu sản xuất từ ngày hôm sau.
            if (!IsAdult())
            {
                GrowthProgress++;
                return 0;
            }

            return ProduceOneDay();
        }

        // Khôi phục trực tiếp để không tính lại sản lượng của những ngày đã qua.
        internal virtual bool TryRestoreProgress(int age, int growth, int production)
        {
            if (age < 0 || age >= Definition.MaxAgeDays || growth < 0 || growth > age
                || growth > Definition.MaturityDays || production != 0) return false;

            Age = age;
            GrowthProgress = growth;
            return true;
        }

        protected abstract int ProduceOneDay();
    }
}
