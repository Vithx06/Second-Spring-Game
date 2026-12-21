using System;
using System.Collections.Generic;
using SecondSpring.Domain.Animals;

namespace SecondSpring.Infrastructure.Persistence
{
    [Serializable]
    public sealed class AnimalPenSaveData
    {
        public AnimalType Type;
        public int FedDay;
        public int StoredProducts;
        public AnimalSaveData[] Animals;
    }

    [Serializable]
    public sealed class AnimalHerdSaveData
    {
        // Giữ bộ đếm ngay cả khi con có ID lớn nhất đã rời chuồng.
        public int NextId;
        public AnimalPenSaveData[] Pens;

        public static AnimalHerdSaveData Capture(AnimalPenRegistry registry)
        {
            var result = new List<AnimalPenSaveData>();
            foreach (var pen in registry.Pens)
            {
                var animals = new AnimalSaveData[pen.Animals.Count];
                for (int i = 0; i < animals.Length; i++)
                    animals[i] = AnimalSaveData.Capture(pen.Animals[i]);

                result.Add(new AnimalPenSaveData
                {
                    Type = pen.Definition.Type,
                    FedDay = pen.FedDay,
                    StoredProducts = pen.StoredProducts,
                    Animals = animals
                });
            }
            return new AnimalHerdSaveData { Pens = result.ToArray(), NextId = registry.NextId };
        }

        // Dựng đàn tạm để lỗi ở một chuồng không làm thay đổi các chuồng khác.
        public bool TryRestore(AnimalPenRegistry registry, int day, int hour)
        {
            if (Pens == null || Pens.Length != Enum.GetValues(typeof(AnimalType)).Length
                || day < 1 || day > 365 || hour < 0 || hour > 23 || NextId < 1) return false;

            var pens = new Dictionary<AnimalType, AnimalPen>();
            var ids = new HashSet<int>();
            foreach (var saved in Pens)
            {
                if (saved == null || pens.ContainsKey(saved.Type) || !registry.TryGetPen(saved.Type, out var current)
                    || saved.Animals == null || saved.Animals.Length > AnimalPen.Capacity) return false;

                var definition = current.Definition;
                if (saved.FedDay < 0 || saved.FedDay > day
                    || (saved.FedDay == day && hour < definition.FeedStartHour)
                    || saved.StoredProducts < 0 || saved.StoredProducts > (day - 1) * AnimalPen.Capacity * definition.ProductUnits)
                    return false;

                var pen = new AnimalPen(definition, day, saved.FedDay, saved.StoredProducts);
                foreach (var entry in saved.Animals)
                {
                    if (entry == null || entry.Id < 1 || entry.Id >= NextId || !ids.Add(entry.Id)
                        || entry.Age >= day) return false;

                    var animal = registry.CreateAnimal(entry.Id, definition);
                    if (!animal.TryRestoreProgress(entry.Age, entry.GrowthProgress, entry.ProductionProgress))
                        return false;
                    pen.Add(animal);
                }
                pens.Add(saved.Type, pen);
            }
            registry.ReplacePens(pens, NextId);
            return true;
        }
    }
}
