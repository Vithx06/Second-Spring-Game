using System;
using System.Collections.Generic;

// Service nối đàn với kho và đồng hồ; phía khởi tạo đăng ký service vào GameClock.
public sealed class AnimalService : IGameTimeListener
{
    private readonly AnimalPenRegistry _pens;
    private readonly IInventory _inventory;
    private readonly GameClock _clock;
    private int _lastSettledDay;

    public AnimalService(AnimalPenRegistry pens, IInventory inventory, GameClock clock)
    {
        _pens = pens ?? throw new ArgumentNullException(nameof(pens));
        _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        foreach (AnimalType type in Enum.GetValues(typeof(AnimalType)))
            if (_pens.GetPen(type).FedDay > _clock.Day)
                throw new ArgumentException("Pen feeding day cannot be ahead of the clock.");
        _lastSettledDay = _clock.Day - 1;
    }

    public bool FeedPen(AnimalType type)
    {
        if (!Enum.IsDefined(typeof(AnimalType), type)) return false;
        var pen = _pens.GetPen(type);
        int day = _clock.Day;
        if (_clock.Hour < pen.Definition.FeedStartHour || pen.FedDay >= day || pen.AnimalCount == 0) return false;
        ItemType feed = GetFeedItem(pen.Definition.Category);
        int quantity = pen.GetFeedRequired();
        if (!_inventory.TryRemove(feed, quantity)) return false;
        if (pen.Feed(day)) return true;
        if (!_inventory.TryAdd(feed, quantity)) throw new InvalidOperationException("Feed rollback failed.");
        return false;
    }

    private static ItemType GetFeedItem(AnimalCategory category)
    {
        switch (category)
        {
            case AnimalCategory.Poultry: return ItemType.PoultryFeed;
            case AnimalCategory.Livestock: return ItemType.LivestockFeed;
            case AnimalCategory.Fish: return ItemType.FishFeed;
            default: throw new ArgumentOutOfRangeException(nameof(category));
        }
    }

    public bool CollectProducts(AnimalType type, ItemType itemType)
    {
        if (!Enum.IsDefined(typeof(AnimalType), type)) return false;
        var pen = _pens.GetPen(type);
        if (pen.Definition.ProductItem != itemType || !pen.GetStoredProducts().TryGetValue(itemType, out int stored)) return false;
        int quantity = Math.Min(stored, _inventory.GetRemainingCapacity(itemType));
        if (quantity <= 0 || !_inventory.TryAdd(itemType, quantity)) return false;
        if (pen.CollectProducts(itemType, quantity)) return true;
        if (!_inventory.TryRemove(itemType, quantity)) throw new InvalidOperationException("Product rollback failed.");
        return false;
    }

    public bool HarvestAnimals(AnimalType type, int quantity)
    {
        if (!Enum.IsDefined(typeof(AnimalType), type) || quantity <= 0) return false;
        var pen = _pens.GetPen(type);
        var selected = pen.SelectAdults(quantity);
        if (selected.Count != quantity) return false;
        long total = 0;
        foreach (var animal in selected) total += animal.GetHarvestYield();
        ItemType item = pen.Definition.HarvestItem;
        if (total > int.MaxValue || !_inventory.CanAdd(item, (int)total)
            || !_inventory.TryAdd(item, (int)total)) return false;
        // Thịt/cá phải vào kho đủ cả lượt rồi mới loại các cá thể đã chọn.
        if (pen.RemoveAdults(selected)) return true;
        if (!_inventory.TryRemove(item, (int)total)) throw new InvalidOperationException("Animal harvest rollback failed.");
        return false;
    }

    public void OnTimeElapsed(float elapsedGameHours)
    {
        if (float.IsNaN(elapsedGameHours) || float.IsInfinity(elapsedGameHours) || elapsedGameHours < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsedGameHours));
    }

    public void OnHourChanged(int day, int hour) { }

    public void OnDayChanged(int day)
    {
        if (day < 1 || day != _clock.Day) throw new ArgumentOutOfRangeException(nameof(day));
        int finishedDay = day - 1;
        if (finishedDay <= _lastSettledDay) return;
        if (finishedDay != _lastSettledDay + 1)
            throw new InvalidOperationException("Animal service must subscribe before advancing time and be recreated after loading.");
        var pens = new List<AnimalPen>();
        foreach (AnimalType type in Enum.GetValues(typeof(AnimalType)))
        {
            var pen = _pens.GetPen(type);
            pen.ValidateDailyUpdate(finishedDay);
            pens.Add(pen);
        }
        foreach (var pen in pens) pen.ApplyDailyUpdate(finishedDay);
        _lastSettledDay = finishedDay;
    }
}
