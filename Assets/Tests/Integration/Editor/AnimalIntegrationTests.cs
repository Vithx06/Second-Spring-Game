using System.Linq;
using NUnit.Framework;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Time;
using SecondSpring.UnityGame;

namespace SecondSpring.Tests
{
    public sealed class AnimalIntegrationTests
    {
        private GameClock _clock;
        private AnimalController _farm;
        private AnimalPenRegistry Pens => _farm.Registry;

        [SetUp]
        public void SetUp()
        {
            _clock = new GameClock();
            _farm = new AnimalController(_clock);
        }

        [TearDown]
        public void TearDown() => _farm.Dispose();

        private void Buy(AnimalType type, int quantity, int price)
        {
            Assert.AreEqual(AnimalPurchaseResult.Success, _farm.Purchases.BuyAnimal(type, quantity, price));
        }

        private void FeedAndAdvance(AnimalType type, int days)
        {
            for (int i = 0; i < days; i++)
            {
                Assert.IsTrue(_farm.Service.FeedPen(type));
                _clock.Advance(GameClock.RealSecondsPerDay);
            }
        }

        [Test]
        public void FailedPurchasesKeepBalanceHerdAndNextId()
        {
            var shop = _farm.Purchases;
            Buy(AnimalType.Chicken, 19, 20);
            Assert.AreEqual(AnimalPurchaseResult.PenFull, shop.BuyAnimal(AnimalType.Chicken, 2, 20));
            Assert.AreEqual(AnimalPurchaseResult.NotEnoughMoney, shop.BuyAnimal(AnimalType.Cow, 4, 200));
            Assert.AreEqual(AnimalPurchaseResult.InvalidQuantity, shop.BuyAnimal(AnimalType.Fish, 0, 10));
            Assert.AreEqual(AnimalPurchaseResult.TransactionFailed, shop.BuyAnimal(AnimalType.Fish, 2, int.MaxValue));
            Assert.AreEqual(620, _farm.Store.Balance);
            Assert.AreEqual(19, Pens.GetTotalAnimalCount());
            Assert.AreEqual(20, Pens.NextId);
        }

        [Test]
        public void NewAnimalsShareTheMealAndNextDayUsesTheNewCount()
        {
            const AnimalType type = AnimalType.Chicken;
            Assert.IsTrue(_farm.Store.BuyFeed("PoultryFeed", 2, 5));
            Assert.IsFalse(_farm.Service.FeedPen(type));
            Buy(type, 5, 20);
            Assert.IsTrue(_farm.Service.FeedPen(type));
            Buy(type, 5, 20);
            Assert.IsFalse(_farm.Service.FeedPen(type));
            _clock.Advance(300);
            Assert.IsTrue(Pens.GetPen(type).Animals.All(a => a.GrowthProgress == 1));
            Assert.IsFalse(_farm.Service.FeedPen(type));
            Assert.AreEqual(1, _farm.Store.Count("PoultryFeed"));
            Assert.IsTrue(_farm.Store.BuyFeed("PoultryFeed", 1, 5));
            Assert.IsTrue(_farm.Service.FeedPen(type));
            Assert.AreEqual(0, _farm.Store.Count("PoultryFeed"));
        }

        [Test]
        public void EggsRemainAfterHarvestAndPartialCollection()
        {
            const AnimalType type = AnimalType.Chicken;
            Buy(type, 5, 20);
            Assert.IsTrue(_farm.Store.BuyFeed("PoultryFeed", 4, 5));
            FeedAndAdvance(type, 3);
            Assert.AreEqual(0, Pens.GetPen(type).StoredProducts);
            FeedAndAdvance(type, 1);
            Assert.IsTrue(_farm.Service.HarvestAllAdults(type));
            Assert.AreEqual(0, Pens.GetOwnedCount(type));
            Assert.AreEqual(10, _farm.Store.Count("ChickenMeat"));
            _farm.Store.StoreProducts(type, 98);
            Assert.AreEqual(2, _farm.Service.CollectProducts(type));
            Assert.AreEqual(3, Pens.GetPen(type).StoredProducts);
            Assert.AreEqual(0, _farm.Service.CollectProducts(type));
            Assert.IsFalse(_farm.Store.SellProduct("ChickenEgg", 101, 5));
            Assert.IsTrue(_farm.Store.SellProduct("ChickenEgg", 3, 5));
            Assert.AreEqual(3, _farm.Service.CollectProducts(type));
            Assert.AreEqual(100, _farm.Store.Count("ChickenEgg"));
            Assert.AreEqual(895, _farm.Store.Balance);
        }

        [Test]
        public void FishHarvestNeedsEnoughSpaceAndKeepsYoungFish()
        {
            const AnimalType type = AnimalType.Fish;
            Buy(type, 2, 10);
            Assert.IsTrue(_farm.Store.BuyFeed("FishFeed", 4, 5));
            Assert.IsFalse(_farm.Service.FeedPen(type));
            _clock.Advance(125);
            FeedAndAdvance(type, 4);
            Buy(type, 1, 10);
            CollectionAssert.AreEqual(new[] { 1, 2 }, Pens.GetAdultIds(type));
            Assert.IsFalse(_farm.Service.HarvestAnimal(type, 3));
            Assert.IsFalse(_farm.Service.HarvestAnimal(AnimalType.Pig, 1));
            Assert.IsTrue(_farm.Store.TryStoreMeat(type, 97));
            Assert.IsFalse(_farm.Service.HarvestAllAdults(type));
            Assert.AreEqual(97, _farm.Store.Count("FishMeat"));
            Assert.AreEqual(3, Pens.GetOwnedCount(type));
            Assert.IsTrue(_farm.Service.HarvestAnimal(type, 1));
            Assert.IsFalse(_farm.Service.HarvestAnimal(type, 1));
            Assert.IsTrue(_farm.Store.SellProduct("FishMeat", 1, 20));
            Assert.IsTrue(_farm.Service.HarvestAllAdults(type));
            Assert.AreEqual(100, _farm.Store.Count("FishMeat"));
            Assert.AreEqual(3, Pens.GetPen(type).Animals[0].Id);
        }

        [Test]
        public void OldAgePrecedesProductionAndKeepsPreviousEggs()
        {
            const AnimalType type = AnimalType.Chicken;
            Buy(type, 1, 20);
            Assert.IsTrue(_farm.Store.BuyFeed("PoultryFeed", 7, 5));
            FeedAndAdvance(type, 6);
            _clock.Advance(11 * 300);
            Assert.AreEqual(17, Pens.GetPen(type).Animals[0].Age);
            FeedAndAdvance(type, 1);
            Assert.AreEqual(0, Pens.GetOwnedCount(type));
            Assert.AreEqual(3, Pens.GetPen(type).StoredProducts);
            Assert.AreEqual(0, _farm.Store.Count("ChickenMeat"));
        }

        [Test]
        public void ReloadPreservesFeedingAndPartialMilkCycle()
        {
            const AnimalType type = AnimalType.Cow;
            Buy(type, 1, 200);
            Assert.IsTrue(_farm.Store.BuyFeed("LivestockFeed", 10, 5));
            _clock.Advance(87.5);
            FeedAndAdvance(type, 8);
            _clock.Advance(300);
            Assert.IsTrue(_farm.Service.FeedPen(type));
            var saved = _farm.CaptureHerd();
            Buy(type, 1, 200);
            Assert.IsTrue(_farm.TryRestoreHerd(saved));
            Assert.IsFalse(_farm.Service.FeedPen(type));
            Assert.AreEqual(1, _farm.Store.Count("LivestockFeed"));
            _clock.Advance(300);
            Assert.AreEqual(2, _farm.Service.CollectProducts(type));
            Assert.AreEqual(2, _farm.Store.Count("Milk"));
            Buy(type, 1, 200);
            Assert.AreEqual(2, Pens.GetPen(type).Animals[1].Id);
        }

        [Test]
        public void DucksStartAtNineAndKeepEggProgressThroughMissedMeals()
        {
            const AnimalType type = AnimalType.Duck;
            Buy(type, 1, 25);
            Assert.IsTrue(_farm.Store.BuyFeed("PoultryFeed", 6, 5));
            _clock.Advance(24);
            Assert.IsFalse(_farm.Service.FeedPen(type));
            _clock.Advance(1);
            FeedAndAdvance(type, 5);
            Assert.AreEqual(0, Pens.GetPen(type).StoredProducts);
            _clock.Advance(300);
            FeedAndAdvance(type, 1);
            Assert.AreEqual(1, _farm.Service.CollectProducts(type));
            Assert.AreEqual(1, _farm.Store.Count("DuckEgg"));
        }

        [Test]
        public void PigMeatRequiresRoomForAllSixUnits()
        {
            const AnimalType type = AnimalType.Pig;
            Buy(type, 1, 100);
            Assert.IsTrue(_farm.Store.BuyFeed("LivestockFeed", 5, 5));
            Assert.IsFalse(_farm.Service.FeedPen(type));
            _clock.Advance(50);
            FeedAndAdvance(type, 5);
            Assert.AreEqual(0, Pens.GetPen(type).StoredProducts);
            Assert.IsTrue(_farm.Store.TryStoreMeat(type, 95));
            Assert.IsFalse(_farm.Service.HarvestAnimal(type, 1));
            Assert.IsTrue(_farm.Store.SellProduct("Pork", 1, 150));
            Assert.IsTrue(_farm.Service.HarvestAnimal(type, 1));
            Assert.AreEqual(100, _farm.Store.Count("Pork"));
            Assert.IsTrue(_farm.TryRestoreHerd(_farm.CaptureHerd()));
            Buy(type, 1, 100);
            Assert.AreEqual(2, Pens.GetPen(type).Animals[0].Id);
        }

        [Test]
        public void DeadlinePreventsDailyUpdateAndNewPurchases()
        {
            _clock.SetSpeed(5);
            _clock.Advance(364 * 60);
            Buy(AnimalType.Chicken, 1, 20);
            _clock.Advance(42.5);
            Assert.AreEqual(366, _clock.Day);
            Assert.AreEqual(0, Pens.GetPen(AnimalType.Chicken).Animals[0].Age);
            Assert.AreEqual(AnimalPurchaseResult.TransactionFailed,
                _farm.Purchases.BuyAnimal(AnimalType.Chicken, 1, 20));
            Assert.AreEqual(980, _farm.Store.Balance);
        }

        [Test]
        public void FeedingAfterReloadAtTenUsesTheRestoredDay()
        {
            const AnimalType type = AnimalType.Chicken;
            Buy(type, 1, 20);
            _clock.Advance(37.5);
            Assert.AreEqual(10, _clock.Hour);
            Assert.IsTrue(_farm.Store.BuyFeed("PoultryFeed", 50, 5));
            Assert.IsFalse(_farm.Store.BuyFeed("PoultryFeed", 1, 5));
            Assert.AreEqual(730, _farm.Store.Balance);
            Assert.IsTrue(_farm.TryRestoreHerd(_farm.CaptureHerd()));
            Assert.IsTrue(_farm.Service.FeedPen(type));
            Assert.IsTrue(_farm.TryRestoreHerd(_farm.CaptureHerd()));
            Assert.IsFalse(_farm.Service.FeedPen(type));
            Assert.AreEqual(49, _farm.Store.Count("PoultryFeed"));
            _clock.Advance(300);
            Assert.AreEqual(1, Pens.GetPen(type).Animals[0].GrowthProgress);
        }

        [Test]
        public void UnfedYoungAnimalsAgeAndReleaseAllTwentySlots()
        {
            const AnimalType type = AnimalType.Fish;
            Buy(type, 20, 10);
            Assert.AreEqual(20, Pens.GetOwnedCount(type));
            _clock.SetSpeed(5);
            _clock.Advance(14 * 60);
            Assert.AreEqual(0, Pens.GetAdultCount(type));
            Assert.AreEqual(14, Pens.GetPen(type).Animals[0].Age);
            _clock.Advance(60);
            Assert.AreEqual(0, Pens.GetOwnedCount(type));
            Assert.AreEqual(0, _farm.Store.Count("FishMeat"));
            Buy(type, 20, 10);
            Assert.AreEqual(21, Pens.GetPen(type).Animals[0].Id);
        }

        [Test]
        public void InvalidSaveDoesNotReplaceAnyPen()
        {
            Buy(AnimalType.Chicken, 1, 20);
            Buy(AnimalType.Fish, 1, 10);
            var original = Pens.GetPen(AnimalType.Chicken);
            var saved = _farm.CaptureHerd();
            var fish = saved.Pens.Single(x => x.Type == AnimalType.Fish).Animals[0];
            fish.Id = 1;
            Assert.IsFalse(_farm.TryRestoreHerd(saved));
            fish.Id = 2;
            fish.ProductionProgress = 1;
            Assert.IsFalse(_farm.TryRestoreHerd(saved));
            Assert.AreSame(original, Pens.GetPen(AnimalType.Chicken));
            Assert.AreEqual(3, Pens.NextId);
        }
    }
}
