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
