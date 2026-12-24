using System.Collections.Generic;
using System;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Time;
using SecondSpring.Domain.Trading;
using SecondSpring.Domain.Wallet;

namespace SecondSpring.Application.Services
{
    public enum TradeResult
    {
        Success, InvalidQuantity, OfferNotFound, NotBuyable, NotSellable, NotEnoughMoney,
        NotEnoughItems, InventoryFull, PenFull, TransactionFailed, OrderUnavailable
    }

    public sealed class ShopFacade : IGameTimeListener, IDisposable
    {
        private readonly GameClock _clock;
        private readonly IInventory _inventory;
        private readonly IWallet _wallet;
        private readonly ShopCatalog _catalog;
        private readonly IAnimalPurchaseService _animalPurchase;
        private readonly Random _random = new Random();
        private DailyOrder _currentOrder;

        public ShopFacade(GameClock clock, IInventory inventory, IWallet wallet,
            ShopCatalog catalog, IAnimalPurchaseService animalPurchase)
        {
            _clock = clock;
            _inventory = inventory;
            _wallet = wallet;
            _catalog = catalog;
            _animalPurchase = animalPurchase;
            InitializeDailyOrder();
            _clock.Subscribe(this);
        }

        public ShopOffer FindOffer(ItemType type) => _catalog.FindOffer(type);
        public IReadOnlyList<ShopOffer> GetBuyOffers() => _catalog.GetBuyOffers();
        public IReadOnlyList<ShopOffer> GetSellOffers() => _catalog.GetSellOffers();
        public IReadOnlyDictionary<AnimalType, int> GetAnimalPrices() => _catalog.GetAnimalPrices();

        // Giá luôn lấy từ danh mục. Giao diện chỉ gửi mã hàng và số lượng.
        private static int? Total(int? price, int quantity) =>
            quantity > 0 && price > 0 && price <= int.MaxValue / quantity ? price * quantity : null;
        public int? GetBuyTotal(ItemType type, int quantity) => Total(_catalog.FindOffer(type)?.BuyPrice, quantity);
        public int? GetSellTotal(ItemType type, int quantity) => Total(_catalog.FindOffer(type)?.SellPrice, quantity);
        public int? GetAnimalBuyTotal(AnimalType type, int quantity) => Total(_catalog.FindAnimalPrice(type), quantity);

        public TradeResult BuyAnimal(AnimalType type, int quantity)
        {
            var price = _catalog.FindAnimalPrice(type);
            if (!price.HasValue) return TradeResult.OfferNotFound;
            return _animalPurchase.BuyAnimal(type, quantity, price.Value) switch
            {
                AnimalPurchaseResult.Success => TradeResult.Success,
                AnimalPurchaseResult.PenFull => TradeResult.PenFull,
                AnimalPurchaseResult.NotEnoughMoney => TradeResult.NotEnoughMoney,
                AnimalPurchaseResult.InvalidQuantity => TradeResult.InvalidQuantity,
                _ => TradeResult.TransactionFailed
            };
        }

        public TradeResult Buy(ItemType type, int quantity)
        {
            if (_clock.IsStopped) return TradeResult.TransactionFailed;
            var offer = _catalog.FindOffer(type);
            if (offer == null) return TradeResult.OfferNotFound;
            if (!offer.CanBuy) return TradeResult.NotBuyable;
            var total = GetBuyTotal(type, quantity);
            if (!total.HasValue) return TradeResult.InvalidQuantity;
            if (!_wallet.CanAfford(total.Value)) return TradeResult.NotEnoughMoney;
            if (!_inventory.TryAdd(type, quantity)) return TradeResult.InventoryFull;
            if (_wallet.TrySpend(total.Value)) return TradeResult.Success;
            _inventory.TryRemove(type, quantity);
            return TradeResult.TransactionFailed;
        }

        public TradeResult Sell(ItemType type, int quantity)
        {
            var offer = _catalog.FindOffer(type);
            if (offer == null) return TradeResult.OfferNotFound;
            if (!offer.CanSell) return TradeResult.NotSellable;
            var total = GetSellTotal(type, quantity);
            return total.HasValue ? Exchange(type, quantity, total.Value) : TradeResult.InvalidQuantity;
        }

        // Nếu ví không nhận được tiền thì trả lại hàng ngay trong cùng giao dịch.
        private TradeResult Exchange(ItemType type, int quantity, int amount)
        {
            if (_clock.IsStopped) return TradeResult.TransactionFailed;
            if (!_inventory.TryRemove(type, quantity)) return TradeResult.NotEnoughItems;
            if (_wallet.TryEarn(amount)) return TradeResult.Success;
            _inventory.TryAdd(type, quantity);
            return TradeResult.TransactionFailed;
        }

        public void InitializeDailyOrder()
        {
            if (_currentOrder == null) GenerateDailyOrder(_clock.Day);
        }

        private void GenerateDailyOrder(int day)
        {
            var offers = GetSellOffers();
            var item = offers[_random.Next(offers.Count)];
            _currentOrder = new DailyOrder(day, item.Item.Type, checked(DailyOrder.RequiredQuantity * 2 * item.SellPrice));
        }

        public DailyOrder GetDailyOrder() => _currentOrder;
        public void OnDayChanged(int day)
        {
            if (day > _currentOrder.Day && !_clock.IsStopped) GenerateDailyOrder(day);
        }
        public void OnHourChanged(int day, int hour) { }
        public void OnTimeElapsed(float elapsedGameHours) { }
        public void Dispose() => _clock.Unsubscribe(this);

        public TradeResult CompleteDailyOrder()
        {
            var order = _currentOrder;
            if (_clock.IsStopped || order.IsCompleted || order.Day != _clock.Day) return TradeResult.OrderUnavailable;
            if (!order.CanComplete(_clock.Day, _inventory.GetQuantity(order.ItemType))) return TradeResult.NotEnoughItems;

            // Khóa đơn trước khi ví thông báo thay đổi số dư, tránh nhận tiền lần nữa.
            order.MarkCompleted();
            var result = Exchange(order.ItemType, DailyOrder.RequiredQuantity, order.RewardAmount);
            if (result != TradeResult.Success) order.UndoCompletion();
            return result;
        }

        public DailyOrderSaveData CaptureState() => _currentOrder.CaptureState();

        public void RestoreState(DailyOrderSaveData data)
        {
            if (!TryRestoreState(data)) throw new ArgumentException("Đơn hàng đã hết hạn hoặc sai giá.");
        }

        public bool TryRestoreState(DailyOrderSaveData data)
        {
            if (data == null || data.Day != _clock.Day || !data.TryGetItem(out var type)) return false;
            var offer = _catalog.FindOffer(type);
            if (offer == null || !offer.CanSell || data.RewardAmount != DailyOrder.RequiredQuantity * 2 * offer.SellPrice)
                return false;
            _currentOrder = new DailyOrder(data.Day, type, data.RewardAmount, data.IsCompleted);
            return true;
        }
    }
}
