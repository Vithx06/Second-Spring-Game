using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

// Danh mục dùng chung cho chợ và mua con giống; mọi mã hàng đều là enum.
public sealed class ShopCatalog
{
    private readonly Dictionary<ItemType, ShopOffer> _offers = new Dictionary<ItemType, ShopOffer>();
    private readonly IReadOnlyList<ShopOffer> _buyOffers;
    private readonly IReadOnlyList<ShopOffer> _sellOffers;
    private readonly IReadOnlyDictionary<AnimalType, int> _animalPrices;

    public ShopCatalog(IEnumerable<ShopOffer> offers, IDictionary<AnimalType, int> animalPrices = null)
    {
        if (offers == null) throw new ArgumentNullException(nameof(offers));
        var buy = new List<ShopOffer>();
        var sell = new List<ShopOffer>();
        foreach (var offer in offers)
        {
            if (offer == null) throw new ArgumentException("Null shop offer.");
            _offers.Add(offer.Item.Type, offer);
            if (offer.CanBuy) buy.Add(offer);
            if (offer.CanSell) sell.Add(offer);
        }
        _buyOffers = buy.AsReadOnly();
        _sellOffers = sell.AsReadOnly();
        var prices = new Dictionary<AnimalType, int>();
        if (animalPrices != null)
            foreach (var pair in animalPrices)
            {
                if (!Enum.IsDefined(typeof(AnimalType), pair.Key) || pair.Value <= 0)
                    throw new ArgumentException("Invalid animal price.");
                prices.Add(pair.Key, pair.Value);
            }
        _animalPrices = new ReadOnlyDictionary<AnimalType, int>(prices);
    }

    public ShopOffer FindOffer(ItemType type) => _offers.TryGetValue(type, out var offer) ? offer : null;
    public IReadOnlyList<ShopOffer> GetBuyOffers() => _buyOffers;
    public IReadOnlyList<ShopOffer> GetSellOffers() => _sellOffers;
    public int? GetAnimalPrice(AnimalType type) => _animalPrices.TryGetValue(type, out int price) ? (int?)price : null;
    public IReadOnlyDictionary<AnimalType, int> GetAnimalPrices() => _animalPrices;

    public static ShopCatalog CreateDefault(IItemCatalog items)
    {
        if (items == null) throw new ArgumentNullException(nameof(items));
        var offers = new List<ShopOffer>();
        void Add(ItemType type, int buy, int sell)
        {
            var item = items.FindItem(type);
            if (item == null) throw new ArgumentException("Missing default item: " + type);
            offers.Add(new ShopOffer(item, buy, sell, buy > 0, sell > 0));
        }
        // Giá một đơn vị theo v3. Giá 0 nghĩa là không hỗ trợ chiều giao dịch đó.
        Add(ItemType.RiceSeed, 10, 0);
        Add(ItemType.CornSeed, 15, 0);
        Add(ItemType.SugarcaneSeed, 20, 0);
        Add(ItemType.StrawberrySeed, 60, 0);
        Add(ItemType.AppleSeed, 120, 0);
        Add(ItemType.OrangeSeed, 120, 0);
        Add(ItemType.RoseSeed, 20, 0);
        Add(ItemType.OrchidSeed, 35, 0);
        Add(ItemType.Rice, 0, 8);
        Add(ItemType.Corn, 0, 12);
        Add(ItemType.Sugarcane, 0, 16);
        Add(ItemType.Strawberry, 0, 14);
        Add(ItemType.Apple, 0, 20);
        Add(ItemType.Orange, 0, 20);
        Add(ItemType.Rose, 0, 18);
        Add(ItemType.Orchid, 0, 30);
        Add(ItemType.ChickenEgg, 8, 5);
        Add(ItemType.DuckEgg, 10, 7);
        Add(ItemType.Milk, 25, 18);
        Add(ItemType.ChickenMeat, 100, 70);
        Add(ItemType.DuckMeat, 120, 85);
        Add(ItemType.CowMeat, 350, 250);
        Add(ItemType.PigMeat, 200, 150);
        Add(ItemType.Fish, 50, 35);
        Add(ItemType.PoultryFeed, 5, 0);
        Add(ItemType.LivestockFeed, 5, 0);
        Add(ItemType.FishFeed, 5, 0);
        Add(ItemType.YieldBoostFertilizer, 5, 0);
        Add(ItemType.GrowthBoostFertilizer, 5, 0);
        return new ShopCatalog(offers, new Dictionary<AnimalType, int> {
            { AnimalType.Chicken, 20 }, { AnimalType.Duck, 25 }, { AnimalType.Cow, 200 },
            { AnimalType.Pig, 100 }, { AnimalType.Fish, 10 }
        });
    }
}
