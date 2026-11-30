using System;
using System.Collections.Generic;

// Facade điều phối kho, ví, mua vật nuôi và đơn hàng. Controller sau này chỉ cần gửi yêu cầu tới đây.
public sealed class ShopFacade : IGameTimeListener
{
    private readonly IInventory _inventory;
    private readonly IWallet _wallet;
    private readonly ShopCatalog _catalog;
    private readonly GameClock _clock;
    private readonly Func<int, int> _chooseOrderIndex;
    private readonly AnimalPurchaseService _animalPurchaseService;
    private DailyOrder _currentOrder;
    private bool _trading;

    public ShopFacade(IInventory inventory, IWallet wallet, ShopCatalog catalog, GameClock clock,
        AnimalPurchaseService animalPurchaseService, Func<int, int> chooseOrderIndex = null)
    {
        _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _animalPurchaseService = animalPurchaseService ?? throw new ArgumentNullException(nameof(animalPurchaseService));
        var random = new Random();
        _chooseOrderIndex = chooseOrderIndex ?? random.Next;
        GenerateDailyOrder(clock.Day);
        // Nơi khởi tạo chung sẽ gọi clock.Subscribe(shop), giống FarmingService.
    }

    public int? GetBuyTotal(ItemType itemType, int quantity)
    {
        var offer = _catalog.FindOffer(itemType);
        return offer != null && offer.CanBuy ? Total(offer.BuyPrice, quantity) : null;
    }

    public int? GetSellTotal(ItemType itemType, int quantity)
    {
        var offer = _catalog.FindOffer(itemType);
        return offer != null && offer.CanSell ? Total(offer.SellPrice, quantity) : null;
    }

    public IReadOnlyList<ShopOffer> GetBuyOffers() => _catalog.GetBuyOffers();
    public IReadOnlyList<ShopOffer> GetSellOffers() => _catalog.GetSellOffers();
    public IReadOnlyDictionary<AnimalType, int> GetAnimalPrices() => _catalog.GetAnimalPrices();

    public int? GetAnimalBuyTotal(AnimalType type, int quantity)
    {
        var price = _catalog.GetAnimalPrice(type);
        return price.HasValue ? Total(price.Value, quantity) : null;
    }

    // Mua đủ số hàng yêu cầu; báo rõ lỗi nghiệp vụ trước khi đổi kho và ví.
    public void Buy(ItemType itemType, int quantity)
    {
        BeginTrade("mua hàng");
        try
        {
            if (quantity <= 0) throw new InvalidQuantityException(quantity);
            var offer = _catalog.FindOffer(itemType);
            if (offer == null) throw new OfferNotFoundException(itemType);
            if (!offer.CanBuy) throw new TradeNotAllowedException(itemType, isBuying: true);
            var total = Total(offer.BuyPrice, quantity);
            if (!total.HasValue) throw new InvalidQuantityException(quantity);
            if (!_wallet.CanAfford(total.Value)) throw new InsufficientMoneyException(total.Value, _wallet.Balance);
            if (!_inventory.CanAdd(itemType, quantity) || !_inventory.TryAdd(itemType, quantity))
                throw new InventoryFullException(itemType, quantity, _inventory.GetRemainingCapacity(itemType));
            // Đổi kho trước, ví sau: khi BalanceChanged phát ra, người đọc thấy giao dịch đầy đủ.
            if (_wallet.TrySpend(total.Value)) return;
            RequireRollback(_inventory.TryRemove(itemType, quantity), "mua hàng");
            throw new InvalidActionException("mua hàng", "Ví không thể hoàn tất thanh toán.");
        }
        finally { _trading = false; }
    }

    // Bán trọn số hàng và chỉ cộng tiền sau khi lấy hàng khỏi kho; hoàn lại hàng nếu ví từ chối.
    public void Sell(ItemType itemType, int quantity)
    {
        BeginTrade("bán hàng");
        try
        {
            if (quantity <= 0) throw new InvalidQuantityException(quantity);
            var offer = _catalog.FindOffer(itemType);
            if (offer == null) throw new OfferNotFoundException(itemType);
            if (!offer.CanSell) throw new TradeNotAllowedException(itemType, isBuying: false);
            var total = Total(offer.SellPrice, quantity);
            if (!total.HasValue) throw new InvalidQuantityException(quantity);
            if (total.Value > int.MaxValue - _wallet.Balance)
                throw new InvalidActionException("bán hàng", "Số dư sau giao dịch vượt giới hạn lưu trữ.");
            if (!_inventory.TryRemove(itemType, quantity))
                throw new InsufficientItemsException(itemType, quantity, _inventory.GetQuantity(itemType));
            if (_wallet.TryEarn(total.Value)) return;
            RequireRollback(_inventory.TryAdd(itemType, quantity), "bán hàng");
            throw new InvalidActionException("bán hàng", "Ví không thể nhận tiền bán hàng.");
        }
        finally { _trading = false; }
    }

    // Chuyển yêu cầu mua con giống sang AnimalPurchaseService sau khi kiểm tra giao dịch tại chợ.
    public void BuyAnimal(AnimalType type, int quantity)
    {
        BeginTrade("mua vật nuôi");
        try
        {
            // Service xử lý cả tiền và đàn; ShopFacade không trừ tiền lần nữa hoặc thêm con giống vào kho.
            _animalPurchaseService.BuyAnimal(type, quantity);
        }
        finally { _trading = false; }
    }

    public DailyOrder GetDailyOrder() => _currentOrder;

    public void GenerateDailyOrder(int day)
    {
        if (_clock.IsStopped) return;
        if (day != _clock.Day) throw new ArgumentException("Order day must match the shared clock.");
        // Không bốc lại đơn khi gọi nhiều lần cùng ngày, kể cả sau khi đã giao xong.
        if (_currentOrder != null && _currentOrder.Day == day) return;
        var offers = _catalog.GetSellOffers();
        if (offers.Count == 0) throw new InvalidOperationException("No sellable items for daily orders.");
        int index = _chooseOrderIndex(offers.Count);
        if (index < 0 || index >= offers.Count) throw new InvalidOperationException("Invalid order selection.");
        var offer = offers[index];
        var reward = Total(offer.SellPrice, 2 * DailyOrder.QuantityPerOrder);
        if (!reward.HasValue) throw new InvalidOperationException("Daily order reward overflows.");
        _currentOrder = new DailyOrder(day, offer.Item.Type, reward.Value);
    }

    // Giao đủ đơn một lần; lỗi thanh toán phải hoàn lại cả hàng và trạng thái đơn.
    public void CompleteDailyOrder()
    {
        BeginTrade("giao đơn hàng");
        try
        {
            var order = _currentOrder;
            if (order == null || order.Day != _clock.Day || order.IsCompleted)
                throw new DailyOrderUnavailableException("Đơn không tồn tại, đã giao hoặc đã hết hạn.");
            var offer = _catalog.FindOffer(order.ItemType);
            if (offer == null || !offer.CanSell
                || Total(offer.SellPrice, 2 * order.RequiredQuantity) != order.RewardAmount)
                throw new DailyOrderUnavailableException("Nội dung đơn không còn phù hợp với danh mục chợ.");
            if (order.RewardAmount > int.MaxValue - _wallet.Balance)
                throw new InvalidActionException("giao đơn hàng", "Số dư sau khi nhận thưởng vượt giới hạn lưu trữ.");
            if (!_inventory.TryRemove(order.ItemType, order.RequiredQuantity))
                throw new InsufficientItemsException(order.ItemType, order.RequiredQuantity, _inventory.GetQuantity(order.ItemType));
            // Đánh dấu trước khi phát thay đổi số dư để không thể nhận thưởng lặp từ callback.
            var before = order.CaptureState();
            order.MarkCompleted();
            if (_wallet.TryEarn(order.RewardAmount)) return;
            order.RestoreState(before);
            RequireRollback(_inventory.TryAdd(order.ItemType, order.RequiredQuantity), "giao đơn hàng");
            throw new InvalidActionException("giao đơn hàng", "Ví không thể nhận tiền thưởng.");
        }
        finally { _trading = false; }
    }

    public void OnTimeElapsed(float elapsedGameHours)
    {
        if (float.IsNaN(elapsedGameHours) || float.IsInfinity(elapsedGameHours) || elapsedGameHours < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsedGameHours));
    }
    public void OnHourChanged(int day, int hour) { }
    public void OnDayChanged(int day) => GenerateDailyOrder(day);
    public DailyOrderSaveData CaptureState() => _currentOrder.CaptureState();

    public void RestoreState(DailyOrderSaveData data)
    {
        if (_trading) throw new InvalidOperationException("Cannot restore during a trade.");
        _currentOrder = PrepareRestoredOrder(data, _clock.Day);
    }

    // Kiểm tra theo ngày của bản lưu, không đổi đơn hiện tại hoặc dùng nhầm ngày của ván đang chơi.
    internal void ValidateState(DailyOrderSaveData data, int day) => PrepareRestoredOrder(data, day);

    private DailyOrder PrepareRestoredOrder(DailyOrderSaveData data, int day)
    {
        if (data == null || data.Day != day) throw new ArgumentException("Order does not match restored clock.");
        var offer = _catalog.FindOffer(data.ItemType);
        if (offer == null || !offer.CanSell || Total(offer.SellPrice, 2 * DailyOrder.QuantityPerOrder) != data.RewardAmount)
            throw new ArgumentException("Invalid restored order item or reward.");
        // Không bốc ngẫu nhiên và không phát giao dịch khi tải lại.
        var restored = new DailyOrder(data.Day, data.ItemType, data.RewardAmount);
        restored.RestoreState(data);
        return restored;
    }

    // Chặn giao dịch sau khi ván dừng và giao dịch lồng nhau từ callback thay đổi số dư.
    private void BeginTrade(string action)
    {
        if (_clock.IsStopped) throw new GameNotRunningException(action);
        if (_trading) throw new InvalidActionException(action, "Một giao dịch khác đang được xử lý.");
        _trading = true;
    }

    private static int? Total(int price, int quantity)
    {
        if (quantity <= 0) return null;
        long total = (long)price * quantity;
        return total > 0 && total <= int.MaxValue ? (int?)total : null;
    }

    // Không cho nghiệp vụ chạy tiếp nếu kho và ví không thể được hoàn nguyên đồng bộ.
    private void RequireRollback(bool restored, string operation)
    {
        if (restored) return;
        _clock.Stop();
        throw new TransactionRollbackException(operation);
    }
}
