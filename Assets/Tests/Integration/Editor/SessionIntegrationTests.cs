using System;
using System.IO;
using NUnit.Framework;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure.Persistence;
using SecondSpring.UnityGame;

namespace SecondSpring.Tests
{
    public sealed class SessionIntegrationTests : IFarmPlotStorage
    {
        public int TotalPlotCount => 1;
        public int PlantedCropCount => 0;
        public int MatureCropCount => 0;
        private string _directory;
        private JsonSaveRepository _repository;
        private FarmSessionController _sessions;
        private int _phase;

        public FarmPlotSaveData[] CapturePlots() =>
            new[] { new FarmPlotSaveData { Id = "A", Phase = _phase } };

        public bool TryRestorePlots(FarmPlotSaveData[] plots)
        {
            if (plots.Length != 1 || plots[0]?.Id != "A") return false;
            _phase = plots[0].Phase;
            return true;
        }

        [SetUp]
        public void SetUp()
        {
            _phase = 0;
            _directory = Path.Combine(Path.GetTempPath(), "SecondSpring-" + Guid.NewGuid().ToString("N"));
            _repository = new JsonSaveRepository(_directory);
            _sessions = new FarmSessionController(new GameClock(), this, _repository);
        }

        [TearDown]
        public void TearDown()
        {
            _sessions.Dispose();
            if (!Directory.Exists(_directory)) return;
            File.Delete(Path.Combine(_directory, "second-spring.json"));
            Directory.Delete(_directory);
        }

        [Test]
        public void FreshSessionLoadsTimeOrdersAnimalsStockAndPlots()
        {
            var farm = _sessions.Current;
            farm.Animals.Purchases.BuyAnimal(AnimalType.Chicken, 1, 20);
            Assert.IsTrue(farm.Store.BuyFeed("PoultryFeed", 1, 5));
            Assert.IsTrue(farm.Animals.Service.FeedPen(AnimalType.Chicken));
            farm.Clock.SetSpeed(2);
            farm.Clock.Advance(150.123);
            Assert.IsTrue(farm.Order.TryRestoreState(new DailyOrderSaveData
                { Day = 2, Item = "ChickenEgg", Reward = 100 }));
            farm.Store.StoreProducts(AnimalType.Chicken, 13);
            Assert.IsTrue(farm.Order.Deliver());
            _phase = 2;
            Assert.AreEqual(SaveResult.Success, farm.House.SaveGame());
            _sessions.Dispose();
            _phase = 0;
            _sessions = new FarmSessionController(new GameClock(), this, _repository);
            Assert.AreEqual(SaveResult.Success, _sessions.Current.House.LoadGame());
            var loaded = _sessions.Current;
            Assert.AreEqual(2, _phase);
            Assert.AreEqual(2, loaded.Clock.Day);
            Assert.AreEqual(2, loaded.Clock.SpeedMultiplier);
            Assert.AreEqual(farm.Clock.MinuteOfDay, loaded.Clock.MinuteOfDay, 0.000001);
            Assert.AreEqual(farm.Store.Balance, loaded.Store.Balance);
            Assert.AreEqual(3, loaded.Store.Count("ChickenEgg"));
            Assert.IsTrue(loaded.Order.Completed);
            Assert.IsFalse(loaded.Order.Deliver());
            Assert.AreEqual(1, loaded.Animals.Registry.GetPen(AnimalType.Chicken).Animals[0].Age);
            Assert.AreEqual(SaveResult.ConfirmationRequired, loaded.House.SaveGame());
        }

        [Test]
        public void InvalidLastPlotPreservesCurrentSession()
        {
            var farm = _sessions.Current;
            Assert.AreEqual(SaveResult.Success, farm.House.SaveGame());
            var data = _repository.Read();
            data.Plots[0].Id = "B";
            _repository.Write(data, true);
            farm.Clock.Advance(300);
            _phase = 2;
            Assert.AreEqual(SaveResult.InvalidData, farm.House.LoadGame());
            Assert.AreSame(farm, _sessions.Current);
            Assert.AreEqual(2, _phase);
            Assert.AreEqual(2, farm.Clock.Day);
            Assert.AreEqual(SaveResult.Success, farm.House.SaveGame(true));
        }

        [Test]
        public void ActiveMinigameBlocksSaveAndLoad()
        {
            var farm = _sessions.Current;
            Assert.AreEqual(SaveResult.Success, farm.House.SaveGame());
            farm.Clock.Advance(137.5);
            Assert.IsTrue(farm.Minigames.AcceptInvitation());
            Assert.AreEqual(SaveResult.Blocked, farm.House.SaveGame(true));
            Assert.AreEqual(SaveResult.Blocked, farm.House.LoadGame());
        }

        [Test]
        public void RestoredBalanceTriggersWinAndStopsSaving()
        {
            Assert.AreEqual(SaveResult.Success, _sessions.Saves.SaveGame());
            var data = _repository.Read();
            data.Balance = 100000;
            _repository.Write(data, true);
            Assert.AreEqual(SaveResult.Success, _sessions.Saves.LoadGame());
            Assert.AreEqual(GameStatus.Won, _sessions.Current.Conditions.Status);
            Assert.IsTrue(_sessions.Current.Clock.IsStopped);
            Assert.AreEqual(SaveResult.Blocked, _sessions.Saves.SaveGame(true));
        }
    }
}
