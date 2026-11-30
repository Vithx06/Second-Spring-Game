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

    public TradeResult Buy(ItemType itemType, int quantity)
    {
        if (!BeginTrade()) return TradeResult.TransactionFailed;
        try
        {
            if (quantity <= 0) return TradeResult.InvalidQuantity;
            var offer = _catalog.FindOffer(itemType);
            if (offer == null) return TradeResult.OfferNotFound;
            if (!offer.CanBuy) return TradeResult.NotBuyable;
            var total = Total(offer.BuyPrice, quantity);
            if (!total.HasValue) return TradeResult.TransactionFailed;
            if (!_wallet.CanAfford(total.Value)) return TradeResult.NotEnoughMoney;
            if (!_inventory.CanAdd(itemType, quantity)) return TradeResult.InventoryFull;
            if (!_inventory.TryAdd(itemType, quantity)) return TradeResult.TransactionFailed;
            // Đổi kho trước, ví sau: khi BalanceChanged phát ra, người đọc thấy giao dịch đầy đủ.
            if (_wallet.TrySpend(total.Value)) return TradeResult.Success;
            RequireRollback(_inventory.TryRemove(itemType, quantity));
            return TradeResult.TransactionFailed;
        }
        finally { _trading = false; }
    }

    public TradeResult Sell(ItemType itemType, int quantity)
    {
        if (!BeginTrade()) return TradeResult.TransactionFailed;
        try
        {
            if (quantity <= 0) return TradeResult.InvalidQuantity;
            var offer = _catalog.FindOffer(itemType);
            if (offer == null) return TradeResult.OfferNotFound;
            if (!offer.CanSell) return TradeResult.NotSellable;
            var total = Total(offer.SellPrice, quantity);
            if (!total.HasValue || total.Value > int.MaxValue - _wallet.Balance)
                return TradeResult.TransactionFailed;
            if (_inventory.GetQuantity(itemType) < quantity) return TradeResult.NotEnoughItems;
            if (!_inventory.TryRemove(itemType, quantity)) return TradeResult.TransactionFailed;
            if (_wallet.TryEarn(total.Value)) return TradeResult.Success;
            RequireRollback(_inventory.TryAdd(itemType, quantity));
            return TradeResult.TransactionFailed;
        }
        finally { _trading = false; }
    }

    // Chuyển yêu cầu mua con giống sang AnimalPurchaseService sau khi kiểm tra giao dịch tại chợ.
    public TradeResult BuyAnimal(AnimalType type, int quantity)
    {
        if (!BeginTrade()) return TradeResult.TransactionFailed;
        try
        {
            if (quantity <= 0) return TradeResult.InvalidQuantity;
            if (!_catalog.GetAnimalPrice(type).HasValue) return TradeResult.OfferNotFound;
            var total = GetAnimalBuyTotal(type, quantity);
            if (!total.HasValue) return TradeResult.TransactionFailed;
            if (!_wallet.CanAfford(total.Value)) return TradeResult.NotEnoughMoney;
            // Service xử lý cả tiền và đàn; ShopFacade không trừ tiền lần nữa hoặc thêm con giống vào kho.
            return _animalPurchaseService.BuyAnimal(type, quantity);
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

    public TradeResult CompleteDailyOrder()
    {
        if (!BeginTrade()) return TradeResult.TransactionFailed;
        try
        {
            var order = _currentOrder;
            if (order == null || order.Day != _clock.Day || order.IsCompleted)
                return TradeResult.OrderUnavailable;
            var offer = _catalog.FindOffer(order.ItemType);
            if (offer == null || !offer.CanSell
                || Total(offer.SellPrice, 2 * order.RequiredQuantity) != order.RewardAmount)
                return TradeResult.OrderUnavailable;
            if (_inventory.GetQuantity(order.ItemType) < order.RequiredQuantity)
                return TradeResult.NotEnoughItems;
            if (order.RewardAmount > int.MaxValue - _wallet.Balance) return TradeResult.TransactionFailed;
            if (!_inventory.TryRemove(order.ItemType, order.RequiredQuantity)) return TradeResult.TransactionFailed;
            // Đánh dấu trước khi phát thay đổi số dư để không thể nhận thưởng lặp từ callback.
            var before = order.CaptureState();
            order.MarkCompleted();
            if (_wallet.TryEarn(order.RewardAmount)) return TradeResult.Success;
            order.RestoreState(before);
            RequireRollback(_inventory.TryAdd(order.ItemType, order.RequiredQuantity));
            return TradeResult.TransactionFailed;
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

    private bool BeginTrade()
    {
        if (_trading || _clock.IsStopped) return false;
        _trading = true;
        return true;
    }

    private static int? Total(int price, int quantity)
    {
        if (quantity <= 0) return null;
        long total = (long)price * quantity;
        return total > 0 && total <= int.MaxValue ? (int?)total : null;
    }

    private static void RequireRollback(bool restored)
    {
        if (!restored) throw new InvalidOperationException("Trade rollback failed: shared model contract violated.");
    }
}
