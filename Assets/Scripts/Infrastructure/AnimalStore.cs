using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Wallet;
using System;
using System.Collections.Generic;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Minigames;

namespace SecondSpring.Infrastructure
{
    // Chuyển mã vật phẩm của chuồng và minigame sang kho chung của ván.
    public sealed class AnimalStore : IAnimalStore, IMinigameInventory, IBalanceSource
    {
        public const int SupplyCapacity = 50;
        public const int FeedCapacity = SupplyCapacity;
        public const int ProductCapacity = 100;
        public Inventory Inventory { get; } = new Inventory(Product.Items);
        public Wallet Wallet { get; } = new Wallet(1000);
        public int Balance => Wallet.Balance;
        public event Action<int> BalanceChanged
        {
            add => Wallet.BalanceChanged += value;
            remove => Wallet.BalanceChanged -= value;
        }
        public int Version => Inventory.Version;
        public int Count(string item) => Product.Find(item)?.Definition is ItemDefinition definition
            ? Inventory.GetQuantity(definition.Type) : 0;

        private bool Change(string item, int delta)
        {
            var definition = Product.Find(item)?.Definition;
            if (definition == null) return false;
            return delta > 0 ? Inventory.TryAdd(definition.Type, delta)
                : Inventory.TryRemove(definition.Type, -delta);
        }

        public bool TrySpend(int amount) => amount > 0 && Wallet.TrySpend(amount);

        public bool BuyFeed(string item, int quantity, int price)
        {
            if (item != "PoultryFeed" && item != "LivestockFeed" && item != "FishFeed") return false;
            if (quantity <= 0 || quantity > FeedCapacity - Count(item)
                || price <= 0 || price > Balance / quantity) return false;

            return Change(item, quantity) && TrySpend(price * quantity);
        }

        public bool BuySupply(Product item, int quantity)
        {
            if (item == null || item.Species.HasValue || item.Buy <= 0 || quantity <= 0
                || quantity > item.Capacity - Count(item.Icon) || item.Buy > Balance / quantity) return false;
            Change(item.Icon, quantity);
            return TrySpend(item.Buy * quantity);
        }

        public bool UseSupply(string key)
        {
            var item = Product.Find(key);
            if (item == null || item.Buy == 0 || Count(key) < 1) return false;
            Change(key, -1);
            return true;
        }

        public bool StoreCrop(string key, int quantity)
        {
            var item = Product.Find(key);
            if (item == null || item.Category != 4 || quantity <= 0 || quantity > item.Capacity - Count(key))
                return false;
            Change(key, quantity);
            return true;
        }

        public Dictionary<string, int> CaptureItems()
        {
            var items = new Dictionary<string, int>();
            foreach (var stack in Inventory.GetItems())
                items.Add(Product.Find(stack.Item.Type).Icon, stack.Quantity);
            return items;
        }

        // Kiểm tra toàn bộ kho trước khi thay dữ liệu. Không phát lại giao dịch đã lưu.
        internal bool TryRestore(int balance, Dictionary<string, int> items)
        {
            if (balance < 0 || items == null) return false;
            foreach (var pair in items)
            {
                var item = Product.Find(pair.Key);
                if (item == null || item.Species.HasValue || pair.Value <= 0 || pair.Value > item.Capacity)
                    return false;
            }

            var restored = new Dictionary<ItemType, int>();
            foreach (var pair in items) restored.Add(Product.Find(pair.Key).Definition.Type, pair.Value);
            Inventory.RestoreState(restored);
            Wallet.RestoreState(balance);
            return true;
        }

        public int ReceiveReward(MinigameReward item, int quantity)
        {
            if (quantity <= 0 || !Enum.IsDefined(typeof(MinigameReward), item)) return 0;

            // Dùng cùng mã vật phẩm với chợ và nhà kho.
            string key = item.ToString();
            int received = Math.Min(quantity, SupplyCapacity - Count(key));
            if (received > 0) Change(key, received);
            return received;
        }

        public bool SellProduct(string item, int quantity, int price)
        {
            if (Product.Find(item)?.Sell is not > 0 || quantity <= 0
                || quantity > Count(item) || price <= 0 || price > (int.MaxValue - Balance) / quantity)
                return false;

            return Change(item, -quantity) && Wallet.TryEarn(price * quantity);
        }

        public static string FeedKey(AnimalCategory category) => category switch
        {
            AnimalCategory.Poultry => "PoultryFeed",
            AnimalCategory.Livestock => "LivestockFeed",
            AnimalCategory.Fish => "FishFeed",
            _ => throw new ArgumentOutOfRangeException(nameof(category))
        };

        public bool TryConsumeFeed(AnimalCategory category, int quantity)
        {
            string item = FeedKey(category);
            if (quantity <= 0 || quantity > Count(item)) return false;
            Change(item, -quantity);
            return true;
        }

        public bool TryStoreMeat(AnimalType type, int quantity)
        {
            string item = type switch
            {
                AnimalType.Chicken => "ChickenMeat",
                AnimalType.Duck => "DuckMeat",
                AnimalType.Cow => "Beef",
                AnimalType.Pig => "Pork",
                AnimalType.Fish => "FishMeat",
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
            if (quantity <= 0 || quantity > ProductCapacity - Count(item)) return false;
            Change(item, quantity);
            return true;
        }

        public int StoreProducts(AnimalType type, int quantity)
        {
            string item = type switch
            {
                AnimalType.Chicken => "ChickenEgg",
                AnimalType.Duck => "DuckEgg",
                AnimalType.Cow => "Milk",
                _ => null
            };
            if (item == null || quantity <= 0) return 0;

            int received = Math.Min(quantity, ProductCapacity - Count(item));
            if (received > 0) Change(item, received);
            return received;
        }
    }
}
