using System;
using System.Collections.Generic;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    public sealed class AnimalService : IGameTimeListener, IDisposable
    {
        private readonly GameClock _clock;
        private readonly AnimalPenRegistry _registry;
        private readonly IAnimalStore _store;

        public AnimalService(GameClock clock, AnimalPenRegistry registry, IAnimalStore store)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _clock.Subscribe(this);
        }

        public void Dispose() => _clock.Unsubscribe(this);

        private bool IsActive => !_clock.IsStopped && _clock.Day <= 365;

        public bool NeedsFeed(AnimalType type) =>
            IsActive && _registry.TryGetPen(type, out var pen) && pen.CanFeed(_clock.Day, _clock.Hour);

        public bool FeedPen(AnimalType type)
        {
            if (!NeedsFeed(type)) return false;
            var pen = _registry.GetPen(type);
            if (!_store.TryConsumeFeed(pen.Definition.Category, pen.FeedRequired)) return false;

            pen.MarkFed();
            return true;
        }

        public int CollectProducts(AnimalType type)
        {
            if (!IsActive || !_registry.TryGetPen(type, out var pen) || pen.StoredProducts == 0)
                return 0;

            int received = _store.StoreProducts(type, pen.StoredProducts);
            pen.TakeProducts(received);
            return received;
        }

        public bool HarvestAnimal(AnimalType type, int id)
        {
            if (!_registry.TryGetPen(type, out var pen)) return false;
            var animal = pen.GetAdultById(id);
            return animal != null && Harvest(pen, new[] { animal });
        }

        public bool HarvestAllAdults(AnimalType type)
        {
            return _registry.TryGetPen(type, out var pen) && Harvest(pen, pen.GetAllAdults());
        }

        private bool Harvest(AnimalPen pen, IReadOnlyList<Animal> adults)
        {
            if (!IsActive || adults.Count == 0) return false;
            int total = 0;
            foreach (var animal in adults) total += animal.GetHarvestYield();

            // Chỉ loại vật nuôi sau khi kho nhận đủ thịt của cả lượt thu.
            if (!_store.TryStoreMeat(pen.Definition.Type, total)) return false;
            pen.RemoveAdults(adults);
            return true;
        }

        public void OnDayChanged(int day)
        {
            // Ngày 366 kết thúc ván trước khi kết toán đàn.
            if (day > 365 || _clock.IsStopped) return;
            foreach (var pen in _registry.Pens) pen.ApplyDailyUpdate(day);
        }

        public void OnTimeElapsed(float elapsedGameHours) { }
        public void OnHourChanged(int day, int hour) { }
    }
}
