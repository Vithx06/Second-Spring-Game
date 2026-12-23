using SecondSpring.Domain.Inventory;
using System.Collections.Generic;
using System;

namespace SecondSpring.Domain.Animals
{
    public sealed class AnimalPen
    {
        public const int Capacity = 20;
        private readonly List<Animal> _animals = new List<Animal>(Capacity);
        private int _currentDay;

        public AnimalDefinition Definition { get; }
        public IReadOnlyList<Animal> Animals { get; }
        public int FedDay { get; private set; }
        public int StoredProducts { get; private set; }
        public int AnimalCount => _animals.Count;
        public int AdultCount
        {
            get
            {
                int count = 0;
                foreach (var animal in _animals)
                    if (animal.GetHarvestYield() > 0) count++;
                return count;
            }
        }
        public int GetFeedRequired() => (AnimalCount + 4) / 5;

        internal AnimalPen(AnimalDefinition definition, int day, int fedDay = 0, int products = 0)
        {
            Definition = definition;
            _currentDay = day;
            FedDay = fedDay;
            StoredProducts = products;
            Animals = _animals.AsReadOnly();
        }

        public bool CanAdd(int count) => count > 0 && count <= Capacity - _animals.Count;

        internal void Add(Animal animal)
        {
            if (!CanAdd(1) || animal.Definition != Definition || animal.IsDead())
                throw new InvalidOperationException("Không thể thêm vật nuôi vào chuồng.");

            _animals.Add(animal);
        }

        internal bool CanAddAnimals(IReadOnlyList<Animal> animals)
        {
            if (animals == null || !CanAdd(animals.Count)) return false;
            var ids = new HashSet<int>();
            foreach (var existing in _animals) ids.Add(existing.Id);
            foreach (var animal in animals)
                if (animal == null || animal.Definition != Definition || animal.IsDead() || !ids.Add(animal.Id))
                    return false;

            return true;
        }

        public bool AddAnimals(IReadOnlyList<Animal> animals)
        {
            if (!CanAddAnimals(animals)) return false;
            // Không thêm một phần nếu một cá thể sai loài hoặc trùng mã.
            _animals.AddRange(animals);
            return true;
        }

        public bool CanFeed(int day, int hour)
        {
            return _animals.Count > 0 && day == _currentDay && FedDay != day
                && hour >= Definition.FeedStartHour && hour < 24;
        }

        public bool Feed(int day)
        {
            if (day != _currentDay || FedDay == day || AnimalCount == 0) return false;
            FedDay = day;
            return true;
        }

        public AnimalPenSaveData CaptureState() => new AnimalPenSaveData
        {
            Type = Definition.Type, FedDay = FedDay, StoredProducts = new Dictionary<ItemType, int>(GetStoredProducts()),
            Animals = _animals.ConvertAll(animal => animal.CaptureState())
        };

        public IReadOnlyDictionary<ItemType, int> GetStoredProducts()
        {
            var products = new Dictionary<ItemType, int>();
            if (Definition.ProductItem != null) products.Add(Definition.ProductItem.Value, StoredProducts);
            return products;
        }

        // Mọi con trong chuồng lúc kết thúc ngày đều hưởng bữa ăn của ngày đó.
        public void ApplyDailyUpdate(int day)
        {
            while (_currentDay < day)
            {
                bool fed = FedDay == _currentDay;
                foreach (var animal in _animals)
                    StoredProducts += animal.AdvanceOneDay(fed);

                RemoveDeadAnimals();
                _currentDay++;
            }
        }

        private void RemoveDeadAnimals() => _animals.RemoveAll(animal => animal.IsDead());

        public Animal GetAdultById(int id) =>
            _animals.Find(animal => animal.Id == id && animal.GetHarvestYield() > 0);

        public IReadOnlyList<Animal> GetAllAdults() =>
            _animals.FindAll(animal => animal.GetHarvestYield() > 0).AsReadOnly();

        public bool RemoveAdults(IReadOnlyList<Animal> adults)
        {
            if (adults == null || adults.Count == 0) return false;
            var selected = new HashSet<Animal>();
            foreach (var animal in adults)
                if (!_animals.Contains(animal) || animal.GetHarvestYield() <= 0 || !selected.Add(animal)) return false;
            _animals.RemoveAll(selected.Contains);
            return true;
        }

        public bool CollectProducts(ItemType itemType, int quantity)
        {
            if (Definition.ProductItem != itemType || quantity <= 0 || quantity > StoredProducts) return false;
            StoredProducts -= quantity;
            return true;
        }
    }
}
