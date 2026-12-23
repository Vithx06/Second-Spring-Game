using SecondSpring.Domain.Inventory;
using System.Collections.Generic;
using System;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    public sealed class AnimalService : IGameTimeListener, IDisposable
    {
        private readonly GameClock _clock;
        private readonly AnimalPenRegistry _registry;
        private readonly IInventory _inventory;
        private int _currentDay;
        private int _currentHour;

        public AnimalService(GameClock clock, AnimalPenRegistry registry, IInventory inventory)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            // Ván tải lúc 10 giờ phải cho ăn được ngay, không đợi qua mốc 11 giờ.
            OnHourChanged(clock.GetCurrentDay(), clock.GetCurrentHour());
            _clock.Subscribe(this);
        }

        public void Dispose() => _clock.Unsubscribe(this);

        private bool IsActive => !_clock.IsStopped && _clock.Day <= WinConditionManager.MaxDay;

        public bool NeedsFeed(AnimalType type) =>
            IsActive && _registry.TryGetPen(type, out var pen) && pen.CanFeed(_currentDay, _currentHour);

        public bool FeedPen(AnimalType type)
        {
            if (!NeedsFeed(type)) return false;
            var pen = _registry.GetPen(type);
            return _inventory.TryRemove(pen.Definition.FeedItem, pen.GetFeedRequired())
                && pen.Feed(_currentDay);
        }

        public bool CollectProducts(AnimalType type, ItemType itemType) =>
            _registry.TryGetPen(type, out var pen) && pen.Definition.ProductItem == itemType
            && CollectProducts(type) > 0;

        public int CollectProducts(AnimalType type)
        {
            if (!IsActive || !_registry.TryGetPen(type, out var pen) || pen.StoredProducts == 0)
                return 0;

            if (pen.Definition.ProductItem is not ItemType item) return 0;
            int received = Math.Min(pen.StoredProducts, _inventory.GetRemainingCapacity(item));
            if (received <= 0 || !_inventory.TryAdd(item, received)) return 0;
            if (pen.CollectProducts(item, received)) return received;
            _inventory.TryRemove(item, received);
            return 0;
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
            return _inventory.TryAdd(pen.Definition.HarvestItem, total) && pen.RemoveAdults(adults);
        }

        public void OnDayChanged(int day)
        {
            // Ngày 366 kết thúc ván trước khi kết toán đàn.
            if (day > WinConditionManager.MaxDay || _clock.IsStopped) return;
            foreach (var pen in _registry.Pens) pen.ApplyDailyUpdate(day);
        }

        public void OnTimeElapsed(float elapsedGameHours) { }
        public void OnHourChanged(int day, int hour)
        {
            _currentDay = day;
            _currentHour = hour;
        }
    }
}
