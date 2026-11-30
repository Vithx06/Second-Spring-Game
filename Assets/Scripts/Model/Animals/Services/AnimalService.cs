using System;
using System.Collections.Generic;

// Service nối đàn với kho và đồng hồ; phía khởi tạo đăng ký service vào GameClock.
public sealed class AnimalService : IGameTimeListener
{
    private readonly AnimalPenRegistry _pens;
    private readonly IInventory _inventory;
    private readonly GameClock _clock;
    private int _lastSettledDay;

    // Nối chuồng với kho và đồng hồ chung; khi tải ván, tạo lại service sau khi khôi phục đàn và giờ.
    public AnimalService(AnimalPenRegistry pens, IInventory inventory, GameClock clock)
    {
        _pens = pens ?? throw new ArgumentNullException(nameof(pens));
        _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        foreach (AnimalType type in Enum.GetValues(typeof(AnimalType)))
            if (_pens.GetPen(type).FedDay > _clock.Day)
                throw new ArgumentException("Pen feeding day cannot be ahead of the clock.");
        // Trạng thái đàn đầu ngày hiện tại đã bao gồm kết toán các ngày trước, không phát lại sau tải.
        _lastSettledDay = _clock.Day - 1;
    }

    // Cho cả chuồng ăn một lần/ngày từ giờ quy định, chỉ đánh dấu đã ăn khi trừ đủ thức ăn.
    public bool FeedPen(AnimalType type)
    {
        if (_clock.IsStopped || !Enum.IsDefined(typeof(AnimalType), type)) return false;
        var pen = _pens.GetPen(type);
        int day = _clock.Day;
        if (_clock.Hour < pen.Definition.FeedStartHour || pen.FedDay >= day || pen.AnimalCount == 0) return false;
        ItemType feed = GetFeedItem(pen.Definition.Category);
        int quantity = pen.GetFeedRequired();
        // Chưa đủ thức ăn thì giữ nguyên cả kho lẫn FedDay; lượng tính theo đàn lúc bấm cho ăn.
        if (!_inventory.TryRemove(feed, quantity)) return false;
        if (pen.Feed(day)) return true;
        if (!_inventory.TryAdd(feed, quantity)) throw new InvalidOperationException("Feed rollback failed.");
        return false;
    }

    // Chọn thức ăn chung của nhóm gia cầm, gia súc hoặc cá theo cấu hình giống.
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

    // Thu trứng/sữa tối đa theo chỗ trống của kho, giữ sản phẩm còn dư trong chuồng.
    public bool CollectProducts(AnimalType type, ItemType itemType)
    {
        if (_clock.IsStopped || !Enum.IsDefined(typeof(AnimalType), type)) return false;
        var pen = _pens.GetPen(type);
        if (pen.Definition.ProductItem != itemType || !pen.GetStoredProducts().TryGetValue(itemType, out int stored)) return false;
        // Thu sản phẩm định kỳ được phép nhận một phần, khác với lượt thu thịt/cá phải đủ toàn bộ.
        int quantity = Math.Min(stored, _inventory.GetRemainingCapacity(itemType));
        if (quantity <= 0 || !_inventory.TryAdd(itemType, quantity)) return false;
        if (pen.CollectProducts(itemType, quantity)) return true;
        if (!_inventory.TryRemove(itemType, quantity)) throw new InvalidOperationException("Product rollback failed.");
        return false;
    }

    // Thu số con trưởng thành được chọn theo ID; phải nhập đủ sản lượng vào kho mới xóa khỏi đàn.
    public bool HarvestAnimals(AnimalType type, int quantity)
    {
        if (_clock.IsStopped || !Enum.IsDefined(typeof(AnimalType), type) || quantity <= 0) return false;
        var pen = _pens.GetPen(type);
        var selected = pen.SelectAdults(quantity);
        if (selected.Count != quantity) return false;
        // Cộng bằng long trước khi kiểm tra sức chứa để không làm tràn int khi tính sản lượng cả lô.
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

    // Nhận callback Observer và kiểm tra thời lượng; chăn nuôi chỉ tăng trưởng ở mốc kết toán ngày.
    public void OnTimeElapsed(float elapsedGameHours)
    {
        if (float.IsNaN(elapsedGameHours) || float.IsInfinity(elapsedGameHours) || elapsedGameHours < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsedGameHours));
    }

    // Không tự cho ăn theo mốc giờ; FeedPen đọc trực tiếp đồng hồ khi người chơi thực hiện thao tác.
    public void OnHourChanged(int day, int hour) { }

    // Khi đồng hồ sang ngày mới, kết toán ngày vừa kết thúc và bỏ qua thông báo đã xử lý.
    public void OnDayChanged(int day)
    {
        if (day < 1 || day != _clock.Day) throw new ArgumentOutOfRangeException(nameof(day));
        if (_clock.IsStopped) return;
        // Callback mang ngày mới, còn thức ăn và sản xuất thuộc ngày cũ vừa đi qua 00:00.
        int finishedDay = day - 1;
        if (finishedDay <= _lastSettledDay) return;
        if (finishedDay != _lastSettledDay + 1)
            throw new InvalidOperationException("Animal service must subscribe before advancing time and be recreated after loading.");
        // Kiểm tra hết các chuồng trước để lỗi ngày hoặc tràn số không làm đàn cập nhật dở giữa chừng.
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
