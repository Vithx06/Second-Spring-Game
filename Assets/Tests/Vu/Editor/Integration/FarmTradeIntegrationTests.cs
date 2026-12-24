using System.Linq;
using NUnit.Framework;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Farming;
using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Time;
using SecondSpring.Domain.Trading;
using SecondSpring.Application;

namespace SecondSpring.Tests.Vu.Integration
{
    [Category("Vu"), Category("Integration")]
    public sealed class FarmTradeIntegrationTests
    {
        private FarmSession _farm;
        private FarmingService Fields => _farm.Farming;
        private FarmPlot Plot => Fields.GetPlot("A");
        private Inventory Stock => _farm.Inventory;

        [SetUp]
        public void SetUp() => _farm = new FarmSession(new GameClock(TestSettings.Standard), new[] { "A", "B" });

        [TearDown]
        public void TearDown() => _farm.Dispose();

        [Test]
        public void BuyingWithoutEnoughMoneyLeavesStockAndBalanceUnchanged()
        {
            _farm.Wallet.RestoreState(9);
            int version = Stock.Version;
            Assert.AreEqual(TradeResult.NotEnoughMoney, _farm.Shop.Buy(ItemType.RiceSeed, 1));
            Assert.AreEqual(9, _farm.Wallet.Balance);
            Assert.AreEqual(0, Stock.GetQuantity(ItemType.RiceSeed));
            Assert.AreEqual(version, Stock.Version);
        }

        [Test]
        public void PlantingWithoutSeedsPreservesReadySoilAndOtherItems()
        {
            Assert.IsTrue(Stock.TryAdd(ItemType.FertilizerYield, 1));
            Assert.IsTrue(Fields.Till(Plot));
            Fields.OnTimeElapsed(1);
            var seed = CropDefinition.All.Single(c => c.Type == CropType.Rice);
            int version = Stock.Version;
            Assert.IsFalse(Fields.Plant(Plot, seed));
            Assert.AreEqual(FarmPlotStatus.Ready, Plot.Status);
            Assert.IsNull(Plot.CurrentCrop);
            Assert.AreEqual(1, Stock.GetQuantity(ItemType.FertilizerYield));
            Assert.AreEqual(version, Stock.Version);
        }

        [Test]
        public void StoppedFarmRejectsPlantingAndTradeWithoutChangingResources()
        {
            var seed = CropDefinition.All.Single(c => c.Type == CropType.Rice);
            Assert.IsTrue(Stock.TryAdd(seed.SeedItem, 1));
            Assert.IsTrue(Stock.TryAdd(ItemType.Rice, 1));
            Assert.IsTrue(Fields.Till(Plot));
            Fields.OnTimeElapsed(1);
            _farm.Clock.Stop();
            int balance = _farm.Wallet.Balance;
            int version = Stock.Version;
            Assert.IsFalse(Fields.Plant(Plot, seed));
            Assert.AreEqual(TradeResult.TransactionFailed, _farm.Shop.Buy(seed.SeedItem, 1));
            Assert.AreEqual(TradeResult.TransactionFailed, _farm.Shop.Sell(ItemType.Rice, 1));
            Assert.AreEqual(balance, _farm.Wallet.Balance);
            Assert.AreEqual(version, Stock.Version);
            Assert.AreEqual(FarmPlotStatus.Ready, Plot.Status);
            Assert.IsNull(Plot.CurrentCrop);
        }
        private void Sow(CropType type)
        {
            var seed = CropDefinition.All.Single(c => c.Type == type);
            Assert.AreEqual(TradeResult.Success, _farm.Shop.Buy(seed.SeedItem, 1));
            Assert.IsTrue(Fields.Till(Plot));
            _farm.Clock.Update(12.5f);
            Assert.IsTrue(Fields.Plant(Plot, seed));
            Assert.AreEqual(0, Stock.GetQuantity(seed.SeedItem));
        }

        [Test]
        public void HalfRoundsUpAndFullHarvestSurvivesRestore()
        {
            Sow(CropType.Rice);
            Assert.IsInstanceOf<SingleHarvestCrop>(Plot.CurrentCrop);
            Stock.TryAdd(ItemType.FertilizerYield, 2);
            Assert.IsTrue(Fields.Fertilize(Plot, ItemType.FertilizerYield));
            Assert.IsFalse(Fields.Fertilize(Plot, ItemType.FertilizerYield));
            Assert.AreEqual(1, Stock.GetQuantity(ItemType.FertilizerYield));
            Fields.Water(Plot);
            _farm.Clock.Update(300);
            Fields.Water(Plot);
            _farm.Clock.Update(300);
            Assert.AreEqual(5, Plot.CurrentCrop.Yield);
            Assert.AreEqual(1, Fields.GetMatureCropCount());
            Stock.TryAdd(ItemType.Rice, 96);
            var previous = Plot;
            Fields.RestoreState(Fields.CaptureState());
            Assert.IsFalse(Fields.Harvest(previous));
            Assert.IsFalse(Fields.Harvest(Plot));
            Assert.AreEqual(96, Stock.GetQuantity(ItemType.Rice));
            Assert.AreEqual(5, Plot.CurrentCrop.Yield);
            Assert.AreEqual(TradeResult.Success, _farm.Shop.Sell(ItemType.Rice, 1));
            Assert.AreEqual(98, _farm.Wallet.Balance);
            Assert.IsTrue(Fields.Harvest(Plot));
            Assert.AreEqual(100, Stock.GetQuantity(ItemType.Rice));
            Assert.AreEqual(FarmPlotStatus.Residue, Plot.Status);
            Assert.IsNull(Plot.CurrentCrop);
            Fields.RestoreState(Fields.CaptureState());
            Assert.AreEqual(FarmPlotStatus.Residue, Plot.Status);
            Assert.IsNull(Plot.CurrentCrop);
            Assert.IsTrue(Fields.Till(Plot));
        }

        [Test]
        public void InvalidOrRepeatedPlantingDoesNotConsumeSeeds()
        {
            var seed = CropDefinition.All.First();
            Assert.IsTrue(Stock.TryAdd(seed.SeedItem, 2));
            Assert.IsFalse(Fields.Plant(Plot, seed));
            // Bắt đầu ở phút lẻ để đồng hồ chia một giờ xới thành hai đợt cập nhật.
            Assert.IsTrue(_farm.House.SetSpeed(2));
            _farm.Clock.Advance(150.123);
            Assert.IsTrue(Fields.Till(Plot));
            _farm.Clock.Advance(6.25);
            Assert.AreEqual(FarmPlotStatus.Ready, Plot.Status);
            Assert.IsTrue(Fields.Plant(Plot, seed));
            Assert.IsFalse(Fields.Plant(Plot, seed));
            Assert.AreEqual(1, Stock.GetQuantity(seed.SeedItem));
            Assert.AreEqual(1, _farm.House.GetOverview().PlantedCropCount);
        }

        [Test]
        public void ShopUsesCatalogPricesAndProtectsWalletWhenFull()
        {
            _farm.Wallet.RestoreState(1000);
            var shop = _farm.Shop;
            Assert.AreEqual(TradeResult.Success, shop.BuyAnimal(AnimalType.Duck, 2));
            Assert.AreEqual(950, _farm.Wallet.Balance);
            Assert.AreEqual(TradeResult.NotBuyable, shop.Buy(ItemType.Rice, 1));
            Assert.AreEqual(TradeResult.NotSellable, shop.Sell(ItemType.RiceSeed, 1));
            Assert.AreEqual(TradeResult.InvalidQuantity, shop.Buy(ItemType.RiceSeed, int.MaxValue));
            Assert.AreEqual(TradeResult.Success, shop.Buy(ItemType.RiceSeed, 50));
            Assert.AreEqual(TradeResult.InventoryFull, shop.Buy(ItemType.RiceSeed, 1));
            Assert.AreEqual(450, _farm.Wallet.Balance);
            Assert.AreEqual(2, _farm.House.GetOverview().AnimalCounts[AnimalType.Duck]);
        }

        [Test]
        public void SaleRollsBackIfWalletCannotReceiveMoney()
        {
            Stock.TryAdd(ItemType.Rice, 1);
            _farm.Wallet.RestoreState(int.MaxValue);
            Assert.AreEqual(TradeResult.TransactionFailed, _farm.Shop.Sell(ItemType.Rice, 1));
            Assert.AreEqual(1, Stock.GetQuantity(ItemType.Rice));
            Assert.AreEqual(int.MaxValue, _farm.Wallet.Balance);
        }

        [Test]
        public void DailyOrderCannotBeDeliveredTwiceOrAfterMidnight()
        {
            var order = _farm.Shop;
            var data = new DailyOrderSaveData { Day = 1, Item = "ChickenEgg", RewardAmount = 200 };
            Assert.IsTrue(order.TryRestoreState(data));
            _farm.Inventory.TryAdd(ItemType.ChickenEgg, 9);
            Assert.AreEqual(TradeResult.NotEnoughItems, order.CompleteDailyOrder());
            Assert.AreEqual(9, _farm.Inventory.GetQuantity(ItemType.ChickenEgg));
            _farm.Inventory.TryAdd(ItemType.ChickenEgg, 11);
            Assert.AreEqual(TradeResult.Success, order.CompleteDailyOrder());
            var completed = order.CaptureState();
            Assert.IsTrue(order.TryRestoreState(completed));
            Assert.AreEqual(TradeResult.OrderUnavailable, order.CompleteDailyOrder());
            Assert.AreEqual(10, _farm.Inventory.GetQuantity(ItemType.ChickenEgg));
            Assert.AreEqual(300, _farm.Wallet.Balance);
            _farm.Clock.Advance(300);
            Assert.AreEqual(2, order.GetDailyOrder().Day);
            Assert.IsFalse(order.GetDailyOrder().IsCompleted);
            Assert.IsFalse(order.TryRestoreState(completed));
        }
    }
}
