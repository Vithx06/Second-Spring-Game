using System.Collections.Generic;
using System.Linq;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Inventory;

namespace SecondSpring.Domain.Trading
{
    public sealed class ShopOffer
    {
        public ItemDefinition Item { get; }
        public int BuyPrice { get; }
        public int SellPrice { get; }
        public bool CanBuy => BuyPrice > 0;
        public bool CanSell => SellPrice > 0;

        public ShopOffer(ItemDefinition item, int buyPrice, int sellPrice)
        {
            Item = item;
            BuyPrice = buyPrice;
            SellPrice = sellPrice;
        }
    }

    public sealed class ShopCatalog
    {
        public static ShopCatalog CreateDefault(IItemCatalog items) => new ShopCatalog(
            new List<ShopOffer>
            {
                new ShopOffer(items.FindItem(ItemType.RiceSeed), 10, 0),
                new ShopOffer(items.FindItem(ItemType.CornSeed), 15, 0),
                new ShopOffer(items.FindItem(ItemType.SugarcaneSeed), 20, 0),
                new ShopOffer(items.FindItem(ItemType.StrawberrySeed), 60, 0),
                new ShopOffer(items.FindItem(ItemType.AppleSeed), 120, 0),
                new ShopOffer(items.FindItem(ItemType.OrangeSeed), 120, 0),
                new ShopOffer(items.FindItem(ItemType.RoseSeed), 20, 0),
                new ShopOffer(items.FindItem(ItemType.OrchidSeed), 35, 0),
                new ShopOffer(items.FindItem(ItemType.PoultryFeed), 5, 0),
                new ShopOffer(items.FindItem(ItemType.LivestockFeed), 5, 0),
                new ShopOffer(items.FindItem(ItemType.FishFeed), 5, 0),
                new ShopOffer(items.FindItem(ItemType.FertilizerYield), 5, 0),
                new ShopOffer(items.FindItem(ItemType.FertilizerSpeed), 5, 0),
                new ShopOffer(items.FindItem(ItemType.Rice), 0, 8),
                new ShopOffer(items.FindItem(ItemType.Corn), 0, 12),
                new ShopOffer(items.FindItem(ItemType.Sugarcane), 0, 16),
                new ShopOffer(items.FindItem(ItemType.Strawberry), 0, 14),
                new ShopOffer(items.FindItem(ItemType.Apple), 0, 20),
                new ShopOffer(items.FindItem(ItemType.Orange), 0, 20),
                new ShopOffer(items.FindItem(ItemType.Rose), 0, 18),
                new ShopOffer(items.FindItem(ItemType.Orchid), 0, 30),
                new ShopOffer(items.FindItem(ItemType.ChickenEgg), 0, 10),
                new ShopOffer(items.FindItem(ItemType.DuckEgg), 0, 22),
                new ShopOffer(items.FindItem(ItemType.Milk), 0, 30),
                new ShopOffer(items.FindItem(ItemType.ChickenMeat), 0, 70),
                new ShopOffer(items.FindItem(ItemType.DuckMeat), 0, 85),
                new ShopOffer(items.FindItem(ItemType.Beef), 0, 250),
                new ShopOffer(items.FindItem(ItemType.Pork), 0, 150),
                new ShopOffer(items.FindItem(ItemType.FishMeat), 0, 60),
            },
            new Dictionary<AnimalType, int>
            {
                [AnimalType.Chicken] = 20,
                [AnimalType.Duck] = 25,
                [AnimalType.Cow] = 200,
                [AnimalType.Pig] = 100,
                [AnimalType.Fish] = 10,
            });

        private readonly Dictionary<ItemType, ShopOffer> _offers;
        private readonly IReadOnlyDictionary<AnimalType, int> _animalPrices;
        private readonly IReadOnlyList<ShopOffer> _buy, _sell;

        public ShopCatalog(List<ShopOffer> offers, Dictionary<AnimalType, int> animalPrices)
        {
            _offers = offers.ToDictionary(o => o.Item.Type);
            _animalPrices = new System.Collections.ObjectModel.ReadOnlyDictionary<AnimalType, int>(
                new Dictionary<AnimalType, int>(animalPrices));
            _buy = offers.FindAll(o => o.CanBuy).AsReadOnly();
            _sell = offers.FindAll(o => o.CanSell).AsReadOnly();
        }

        public ShopOffer FindOffer(ItemType type) => _offers.TryGetValue(type, out var offer) ? offer : null;
        public IReadOnlyList<ShopOffer> GetBuyOffers() => _buy;
        public IReadOnlyList<ShopOffer> GetSellOffers() => _sell;
        public int? FindAnimalPrice(AnimalType type) => _animalPrices.TryGetValue(type, out int price) ? price : null;
        public IReadOnlyDictionary<AnimalType, int> GetAnimalPrices() => _animalPrices;
    }
}
