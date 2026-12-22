using System.Collections.Generic;
using NUnit.Framework;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Trading;

namespace SecondSpring.Tests.Vu.Unit
{
    [Category("Vu"), Category("Unit")]
    public sealed class TradingUnitTests
    {
        [Test]
        public void CatalogSeparatesSeedPurchasesFromProduceSales()
        {
            var seed = new ShopOffer(new ItemDefinition(ItemType.RiceSeed, "Hạt lúa", ItemCategory.Seed), 10, 0);
            var rice = new ShopOffer(new ItemDefinition(ItemType.Rice, "Lúa", ItemCategory.CropProduct), 0, 8);
            var catalog = new ShopCatalog(new List<ShopOffer> { seed, rice }, new Dictionary<AnimalType, int>());
            CollectionAssert.AreEqual(new[] { seed }, catalog.GetBuyOffers());
            CollectionAssert.AreEqual(new[] { rice }, catalog.GetSellOffers());
            Assert.IsNull(catalog.FindOffer(ItemType.FishFeed));
        }

        [Test]
        public void DailyOrderRequiresTenItemsOnItsOwnDay()
        {
            var order = new DailyOrder(5, ItemType.Rice, 160);
            Assert.IsFalse(order.CanComplete(5, 9));
            Assert.IsTrue(order.CanComplete(5, 10));
            Assert.IsFalse(order.CanComplete(4, 10));
            Assert.IsFalse(order.CanComplete(6, 11));
        }

        [Test]
        public void RestoredCompletedOrderCannotPayAgain()
        {
            var order = new DailyOrder(5, ItemType.Rice, 160, completed: true);
            Assert.IsFalse(order.CanComplete(5, 20));
            var state = order.CaptureState();
            Assert.IsTrue(state.IsCompleted);
            Assert.AreEqual(160, state.RewardAmount);
            Assert.AreEqual(ItemType.Rice, state.ItemType);
        }
    }
}
