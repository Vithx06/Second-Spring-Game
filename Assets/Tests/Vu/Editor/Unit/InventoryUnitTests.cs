using System;
using System.Collections.Generic;
using NUnit.Framework;
using SecondSpring.Domain.Inventory;

namespace SecondSpring.Tests.Vu.Unit
{
    [Category("Vu"), Category("Unit")]
    public sealed class InventoryUnitTests
    {
        private static Inventory CreateStock() => new Inventory(new ItemCatalog(new[]
        {
            new ItemDefinition(ItemType.RiceSeed, "Hạt lúa", ItemCategory.Seed),
            new ItemDefinition(ItemType.Rice, "Lúa", ItemCategory.CropProduct)
        }));

        [Test]
        public void SeedAndProduceLimitsAreIndependentAndRejectPartialAdds()
        {
            var stock = CreateStock();
            Assert.IsTrue(stock.TryAdd(ItemType.RiceSeed, 50));
            Assert.IsFalse(stock.TryAdd(ItemType.RiceSeed, 1));
            Assert.IsTrue(stock.TryAdd(ItemType.Rice, 96));
            Assert.IsFalse(stock.TryAdd(ItemType.Rice, 5));
            Assert.AreEqual(4, stock.GetRemainingCapacity(ItemType.Rice));
            Assert.IsTrue(stock.TryAdd(ItemType.Rice, 4));
            Assert.AreEqual(100, stock.GetQuantity(ItemType.Rice));
            Assert.AreEqual(50, stock.GetQuantity(ItemType.RiceSeed));
        }

        [Test]
        public void InvalidWithdrawalsDoNotChangeStockOrVersion()
        {
            var stock = CreateStock();
            Assert.IsTrue(stock.TryAdd(ItemType.Rice, 2));
            int version = stock.Version;
            Assert.IsFalse(stock.TryRemove(ItemType.Rice, -1));
            Assert.IsFalse(stock.TryRemove(ItemType.Rice, 3));
            Assert.AreEqual(version, stock.Version);
            Assert.AreEqual(2, stock.GetQuantity(ItemType.Rice));
            Assert.IsTrue(stock.TryRemove(ItemType.Rice, 2));
            Assert.IsEmpty(stock.GetItems());
        }

        [Test]
        public void InvalidEntryRejectsEntireInventoryRestore()
        {
            var stock = CreateStock();
            stock.TryAdd(ItemType.Rice, 8);
            var data = new Dictionary<ItemType, int>
            {
                [ItemType.Rice] = 12,
                [ItemType.RiceSeed] = 51
            };
            Assert.Throws<ArgumentException>(() => stock.RestoreState(data));
            Assert.AreEqual(8, stock.GetQuantity(ItemType.Rice));
            Assert.AreEqual(0, stock.GetQuantity(ItemType.RiceSeed));
        }
    }
}
