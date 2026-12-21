using System;
using System.Collections.Generic;

namespace SecondSpring.Domain.Animals
{
    public sealed class AnimalPenRegistry : IAnimalQuery
    {
        private Dictionary<AnimalType, AnimalPen> _pens = new Dictionary<AnimalType, AnimalPen>();
        private readonly IAnimalCreator[] _creators =
        {
            new PeriodicProductAnimalCreator(), new HarvestOnlyAnimalCreator()
        };

        public int NextId { get; private set; } = 1;
        public IEnumerable<AnimalPen> Pens => _pens.Values;

        public AnimalPenRegistry(int day = 1)
        {
            if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
            foreach (AnimalType type in Enum.GetValues(typeof(AnimalType)))
                _pens.Add(type, new AnimalPen(AnimalDefinition.Get(type), day));
        }

        public AnimalPen GetPen(AnimalType type) => _pens[type];
        public bool TryGetPen(AnimalType type, out AnimalPen pen) => _pens.TryGetValue(type, out pen);
        public int GetOwnedCount(AnimalType type) => GetPen(type).Animals.Count;
        public int GetAdultCount(AnimalType type)
        {
            int count = 0;
            var animals = GetPen(type).Animals;
            for (int i = 0; i < animals.Count; i++)
                if (animals[i].GetHarvestYield() > 0) count++;
            return count;
        }
        public int GetCapacity(AnimalType type) => _pens.ContainsKey(type) ? AnimalPen.Capacity : 0;

        public IReadOnlyList<int> GetAdultIds(AnimalType type)
        {
            var ids = new List<int>();
            foreach (var animal in GetPen(type).GetAllAdults()) ids.Add(animal.Id);
            return ids.AsReadOnly();
        }

        public int GetTotalAnimalCount()
        {
            int count = 0;
            foreach (var pen in Pens) count += pen.Animals.Count;
            return count;
        }

        internal Animal CreateAnimal(int id, AnimalDefinition definition)
        {
            foreach (var creator in _creators)
                if (creator.CanCreate(definition)) return creator.CreateAnimal(id, definition);

            throw new InvalidOperationException("Chưa hỗ trợ loài vật nuôi này.");
        }

        internal void AddNewborns(AnimalPen pen, int quantity)
        {
            for (int i = 0; i < quantity; i++)
                pen.Add(CreateAnimal(NextId++, pen.Definition));
        }

        // Chỉ thay đàn hiện tại sau khi kiểm tra xong toàn bộ bản lưu.
        internal void ReplacePens(Dictionary<AnimalType, AnimalPen> pens, int nextId)
        {
            _pens = pens;
            NextId = nextId;
        }
    }
}
