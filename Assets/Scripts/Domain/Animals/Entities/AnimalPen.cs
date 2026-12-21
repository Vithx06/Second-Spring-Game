using System;
using System.Collections.Generic;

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
        public int FeedRequired => (_animals.Count + 4) / 5;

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
            if (!CanAdd(1) || animal.Definition != Definition || animal.IsDead)
                throw new InvalidOperationException("Không thể thêm vật nuôi vào chuồng.");

            _animals.Add(animal);
        }

        public bool CanFeed(int day, int hour)
        {
            return _animals.Count > 0 && day == _currentDay && FedDay != day
                && hour >= Definition.FeedStartHour && hour < 24;
        }

        internal void MarkFed() => FedDay = _currentDay;

        // Mọi con trong chuồng lúc kết thúc ngày đều hưởng bữa ăn của ngày đó.
        internal void ApplyDailyUpdate(int day)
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

        private void RemoveDeadAnimals() => _animals.RemoveAll(animal => animal.IsDead);

        public Animal GetAdultById(int id) =>
            _animals.Find(animal => animal.Id == id && animal.GetHarvestYield() > 0);

        public IReadOnlyList<Animal> GetAllAdults() =>
            _animals.FindAll(animal => animal.GetHarvestYield() > 0).AsReadOnly();

        internal void RemoveAdults(IReadOnlyList<Animal> adults)
        {
            foreach (var adult in adults)
                _animals.Remove(adult);
        }

        internal void TakeProducts(int quantity)
        {
            if (quantity < 0 || quantity > StoredProducts)
                throw new ArgumentOutOfRangeException(nameof(quantity));

            StoredProducts -= quantity;
        }
    }
}
