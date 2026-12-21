using NUnit.Framework;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure;
using SecondSpring.Infrastructure.Persistence;
using SecondSpring.UnityGame;

namespace SecondSpring.Tests
{
    public sealed class HouseIntegrationTests : IFarmingQuery
    {
        public int TotalPlotCount => 12;
        public int PlantedCropCount => 4;
        public int MatureCropCount => 2;
        private FarmSession _farm;

        [SetUp]
        public void SetUp() => _farm = new FarmSession(new GameClock(), this);

        [TearDown]
        public void TearDown() => _farm.Dispose();

        [Test]
        public void OverviewReadsCurrentPlotsAnimalsBalanceAndTime()
        {
            var house = _farm.House;
            Assert.IsTrue(house.SetSpeed(5));
            Assert.IsFalse(house.SetSpeed(3));
            _farm.Animals.Purchases.BuyAnimal(AnimalType.Chicken, 2, 20);
            _farm.Clock.Advance(60);
            var data = house.GetOverview();
            Assert.AreEqual(364, data.RemainingDays);
            Assert.AreEqual(960, data.Balance);
            Assert.AreEqual(2, data.TotalAnimalCount);
            Assert.AreEqual(0, data.AdultAnimalCount);
            Assert.AreEqual(4, data.PlantedCropCount);
            Assert.AreEqual(2, data.MatureCropCount);
        }

        [Test]
        public void FinalDaySaleStopsClockImmediatelyAndCancelsMinigame()
        {
            _farm.Clock.Advance(364 * 300 + 137.5);
            Assert.AreEqual(1, _farm.House.GetOverview().RemainingDays);
            Assert.IsTrue(_farm.Minigames.AcceptInvitation());
            _farm.Store.StoreProducts(AnimalType.Chicken, 1);
            Assert.IsFalse(_farm.Store.SellProduct("ChickenEgg", 2, 99000));
            Assert.AreEqual(GameStatus.InProgress, _farm.Conditions.Status);
            Assert.IsTrue(_farm.Store.SellProduct("ChickenEgg", 1, 99000));
            Assert.AreEqual(GameStatus.Won, _farm.Conditions.Status);
            Assert.IsTrue(_farm.Clock.IsStopped);
            Assert.IsNull(_farm.Minigames.Manager.ActiveMinigame);
            Assert.IsFalse(_farm.Minigames.Manager.CanSave);
            _farm.Clock.Advance(300);
            Assert.AreEqual(365, _farm.Clock.Day);
        }

        [Test]
        public void DailyOrderCannotBeDeliveredTwiceOrAfterMidnight()
        {
            var order = _farm.Order;
            var data = new DailyOrderSaveData { Day = 1, Item = "ChickenEgg", Reward = 100 };
            Assert.IsTrue(order.TryRestoreState(data));
            _farm.Store.StoreProducts(AnimalType.Chicken, 9);
            Assert.IsFalse(order.Deliver());
            Assert.AreEqual(9, _farm.Store.Count("ChickenEgg"));
            _farm.Store.StoreProducts(AnimalType.Chicken, 11);
            Assert.IsTrue(order.Deliver());
            var completed = order.CaptureState();
            Assert.IsTrue(order.TryRestoreState(completed));
            Assert.IsFalse(order.Deliver());
            Assert.AreEqual(10, _farm.Store.Count("ChickenEgg"));
            Assert.AreEqual(1100, _farm.Store.Balance);
            _farm.Clock.Advance(300);
            Assert.IsFalse(order.Completed);
            Assert.IsFalse(order.TryRestoreState(completed));
        }

        [Test]
        public void PlantSuppliesAndProduceUseRealInventoryLimits()
        {
            var store = _farm.Store;
            Assert.AreEqual(0, store.CaptureItems().Count);
            Assert.IsFalse(store.BuySupply(Product.Find("Cow_Young"), 1));
            Assert.IsTrue(store.BuySupply(Product.Find("Seed_Rice"), 50));
            Assert.IsFalse(store.BuySupply(Product.Find("Seed_Rice"), 1));
            Assert.AreEqual(500, store.Balance);
            Assert.IsTrue(store.UseSupply("Seed_Rice"));
            Assert.AreEqual(49, store.Count("Seed_Rice"));
            Assert.IsTrue(store.StoreCrop("Product_Rice", 96));
            Assert.IsFalse(store.StoreCrop("Product_Rice", 5));
            Assert.AreEqual(96, store.Count("Product_Rice"));
        }

        [Test]
        public void LostBeforeNewDayUpdates()
        {
            _farm.Clock.Advance(364 * 300);
            _farm.Animals.Purchases.BuyAnimal(AnimalType.Fish, 1, 10);
            _farm.Clock.Advance(600);
            Assert.AreEqual(GameStatus.Lost, _farm.Conditions.Status);
            Assert.AreEqual(366, _farm.Clock.Day);
            Assert.AreEqual(0, _farm.Clock.Hour);
            Assert.AreEqual(0, _farm.Animals.Registry.GetPen(AnimalType.Fish).Animals[0].Age);
            Assert.IsFalse(_farm.House.SetSpeed(2));
        }
    }
}
