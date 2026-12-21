using NUnit.Framework;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Time;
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
