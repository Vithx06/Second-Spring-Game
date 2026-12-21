using System;
using System.IO;
using NUnit.Framework;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Minigames;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure.Persistence;
using SecondSpring.UnityGame;

namespace SecondSpring.Tests.Vinh.Integration
{
    [Category("Vinh"), Category("Integration")]
    public sealed class FarmSessionIntegrationTests
    {
        // Thay phần hiển thị ô đất bằng dữ liệu trong bộ nhớ để kiểm tra lưu và tải.
        private sealed class PlotStorage : IFarmPlotStorage
        {
            public FarmPlotSaveData Plot = new FarmPlotSaveData { Id = "A" };
            public int TotalPlotCount => 1;
            public int PlantedCropCount => Plot.Crop == null ? 0 : 1;
            public int MatureCropCount => Plot.Phase == 6 ? 1 : 0;
            public FarmPlotSaveData[] CapturePlots() => new[] { Plot };

            public bool TryRestorePlots(FarmPlotSaveData[] plots)
            {
                if (plots.Length != 1 || plots[0]?.Id != "A") return false;
                Plot = plots[0];
                return true;
            }
        }

        private PlotStorage _plots;
        private string _directory;
        private JsonSaveRepository _repository;
        private FarmSessionController _sessions;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SecondSpring-" + Guid.NewGuid().ToString("N"));
            _repository = new JsonSaveRepository(_directory);
            _plots = new PlotStorage();
            _sessions = new FarmSessionController(new GameClock(), _plots, _repository);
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
            Assert.AreEqual(AnimalPurchaseResult.Success, farm.Animals.Purchases.BuyAnimal(AnimalType.Chicken, 1, 20));
            Assert.IsTrue(farm.Store.BuyFeed("PoultryFeed", 1, 5));
            Assert.IsTrue(farm.Animals.Service.FeedPen(AnimalType.Chicken));
            farm.Clock.SetSpeed(2);
            farm.Clock.Advance(150.123);
            Assert.IsTrue(farm.Order.TryRestoreState(new DailyOrderSaveData
                { Day = 2, Item = "ChickenEgg", Reward = 100 }));
            Assert.AreEqual(13, farm.Store.StoreProducts(AnimalType.Chicken, 13));
            Assert.IsTrue(farm.Order.Deliver());
            _plots.Plot = new FarmPlotSaveData { Id = "A", Phase = 1, Duration = 1, HoursLeft = .5f };
            var savedTime = farm.Clock.MinuteOfDay;
            var savedBalance = farm.Store.Balance;
            Assert.AreEqual(SaveResult.Success, farm.House.SaveWithResult());
            _sessions.Dispose();
            _plots = new PlotStorage();
            _sessions = new FarmSessionController(new GameClock(), _plots, _repository);
            Assert.AreEqual(SaveResult.Success, _sessions.Current.House.LoadWithResult());
            var loaded = _sessions.Current;
            Assert.AreEqual(1, _plots.Plot.Phase);
            Assert.AreEqual(.5f, _plots.Plot.HoursLeft);
            Assert.AreEqual(2, loaded.Clock.Day);
            Assert.AreEqual(2, loaded.Clock.SpeedMultiplier);
            Assert.AreEqual(savedTime, loaded.Clock.MinuteOfDay, 0.000001);
            Assert.AreEqual(savedBalance, loaded.Store.Balance);
            Assert.AreEqual(3, loaded.Store.Count("ChickenEgg"));
            Assert.IsTrue(loaded.Order.Completed);
            Assert.IsFalse(loaded.Order.Deliver());
            Assert.AreEqual(1, loaded.Animals.Registry.GetPen(AnimalType.Chicken).Animals[0].Age);
            Assert.AreEqual(SaveResult.ConfirmationRequired, loaded.House.SaveWithResult());
        }

        [Test]
        public void FinalDaySaleStopsClockImmediatelyAndCancelsMinigame()
        {
            var farm = _sessions.Current;
            // Khôi phục số dư sát mục tiêu rồi bán đúng một quả trứng ở ngày cuối.
            Assert.AreEqual(SaveResult.Success, farm.House.SaveWithResult());
            var data = _repository.Read();
            data.Balance = 99995;
            Assert.IsTrue(_repository.Write(data, true));
            Assert.AreEqual(SaveResult.Success, farm.House.LoadWithResult());
            farm = _sessions.Current;
            Assert.AreEqual(1, farm.Store.StoreProducts(AnimalType.Chicken, 1));
            farm.Clock.Advance(364 * 300 + 137.5);
            Assert.AreEqual(1, farm.House.GetOverview().RemainingDays);
            Assert.IsTrue(farm.Minigames.AcceptInvitation());
            Assert.IsFalse(farm.Store.SellProduct("ChickenEgg", 2, 5));
            Assert.AreEqual(GameStatus.Playing, farm.Conditions.Status);
            Assert.IsTrue(farm.Store.SellProduct("ChickenEgg", 1, 5));
            Assert.AreEqual(GameStatus.Won, farm.Conditions.Status);
            Assert.IsTrue(farm.Clock.IsStopped);
            Assert.IsNull(farm.Minigames.Manager.ActiveMinigame);
            Assert.IsFalse(farm.Minigames.Manager.CanSave);
            farm.Clock.Advance(300);
            Assert.AreEqual(365, farm.Clock.Day);
        }

        [Test]
        public void FeedingProducesEggsThatCanBeCollectedInPartsAndSold()
        {
            var farm = _sessions.Current;
            var animals = farm.Animals.Service;
            const AnimalType type = AnimalType.Chicken;
            Assert.AreEqual(AnimalPurchaseResult.Success, farm.Animals.Purchases.BuyAnimal(type, 5, 20));
            Assert.IsTrue(farm.Store.BuyFeed("PoultryFeed", 4, 5));
            var pen = farm.Animals.Registry.GetPen(type);
            for (int day = 1; day <= 4; day++)
            {
                Assert.IsTrue(animals.FeedPen(type));
                Assert.IsFalse(animals.FeedPen(type));
                farm.Clock.Advance(GameClock.RealSecondsPerDay);
                Assert.AreEqual(day == 4 ? 5 : 0, pen.StoredProducts);
            }

            Assert.AreEqual(0, farm.Store.Count("PoultryFeed"));
            Assert.AreEqual(5, farm.House.GetOverview().AdultAnimalCount);
            Assert.IsTrue(animals.HarvestAllAdults(type));
            Assert.AreEqual(10, farm.Store.Count("ChickenMeat"));
            Assert.AreEqual(98, farm.Store.StoreProducts(AnimalType.Chicken, 98));
            Assert.AreEqual(2, animals.CollectProducts(type));
            Assert.AreEqual(3, pen.StoredProducts);
            Assert.AreEqual(0, animals.CollectProducts(type));
            Assert.IsTrue(farm.Store.SellProduct("ChickenEgg", 3, 5));
            Assert.AreEqual(3, animals.CollectProducts(type));
            Assert.AreEqual(0, pen.StoredProducts);
            Assert.AreEqual(100, farm.Store.Count("ChickenEgg"));
            Assert.AreEqual(895, farm.Store.Balance);
        }

        [Test]
        public void FullInventoryKeepsMinigameRewardAcrossReloadWithoutDuplication()
        {
            var farm = _sessions.Current;
            Assert.AreEqual(49, farm.Store.ReceiveReward(MinigameReward.FertilizerYield, 49));
            Assert.AreEqual(49, farm.Store.ReceiveReward(MinigameReward.FertilizerSpeed, 49));
            farm.Clock.Advance(11 * GameClock.RealSecondsPerDay / 24);
            var games = farm.Minigames;
            Assert.IsTrue(games.AcceptInvitation());
            Assert.AreEqual(SaveResult.Blocked, farm.House.SaveWithResult());

            var game = (WhackAMoleMinigame)games.Manager.ActiveMinigame;
            for (int i = 0; i < 20; i++)
            {
                if (i > 0) games.Step(1, -1, -1, false);
                int target = game.Target;
                Assert.GreaterOrEqual(target, 0);
                games.Step(0, (target % 3 + .5) / 3, (target / 3 + .5) / 3, true);
            }
            Assert.AreEqual(MinigameStatus.Won, game.Status);
            var item = games.Manager.LastResult.RewardItem.Value;
            Assert.AreEqual(50, farm.Store.Count(item.ToString()));
            Assert.AreEqual(2, games.Manager.PendingRewards[item]);
            Assert.AreEqual(SaveResult.Success, farm.House.SaveWithResult());
            Assert.AreEqual(SaveResult.Success, farm.House.LoadWithResult());

            var loaded = _sessions.Current;
            Assert.AreEqual(0, loaded.Minigames.ClaimAll());
            Assert.IsTrue(loaded.Store.UseSupply(item.ToString()));
            Assert.IsTrue(loaded.Store.UseSupply(item.ToString()));
            Assert.AreEqual(2, loaded.Minigames.ClaimAll());
            Assert.AreEqual(0, loaded.Minigames.ClaimAll());
            Assert.AreEqual(50, loaded.Store.Count(item.ToString()));
            Assert.IsEmpty(loaded.Minigames.Manager.PendingRewards);
        }

        private const string LegacyJson = @"{
                ""Version"":1, ""SavedAt"":""2026-12-22T08:00:00.0000000Z"", ""Status"":0, ""Balance"":750,
                ""Clock"":{""CurrentDay"":2,""CurrentHour"":6,""ElapsedSeconds"":12.5,""SpeedMultiplier"":2},
                ""InventoryItems"":{""Seed_Rice"":3,""Product_Apple"":4,""FishFeed"":2},
                ""Pens"":{""NextId"":2,""Pens"":[
                    {""Type"":0,""FedDay"":1,""StoredProducts"":0,""Animals"":[{""Id"":1,""Age"":1,""GrowthProgress"":1,""ProductionProgress"":0}]},
                    {""Type"":1,""FedDay"":0,""StoredProducts"":0,""Animals"":[]},
                    {""Type"":2,""FedDay"":0,""StoredProducts"":0,""Animals"":[]},
                    {""Type"":3,""FedDay"":0,""StoredProducts"":0,""Animals"":[]},
                    {""Type"":4,""FedDay"":0,""StoredProducts"":0,""Animals"":[]}]},
                ""Plots"":[{""Id"":""A"",""Phase"":6,""Duration"":48,""HoursLeft"":40,
                    ""Crop"":{""Species"":""Rice"",""Waterings"":0,""DryHours"":0,""DroughtLoss"":false,
                    ""Fertilizer"":1,""NextStageFactor"":1,""Yield"":4}}],
                ""DailyOrder"":{""Day"":2,""Item"":""Product_Rice"",""Reward"":160,""Completed"":false},
                ""Minigame"":{""Day"":2,""Hour"":6,""HasInvitation"":true,""Invitation"":1,
                    ""PendingRewards"":[{""Item"":2,""Quantity"":3}]}
            }";

        [Test]
        public void DuplicateRewardInSaveDoesNotReplaceCurrentSession()
        {
            var before = _sessions.Current;
            Directory.CreateDirectory(_directory);
            const string entry = @"{""Item"":2,""Quantity"":3}";
            var invalid = LegacyJson.Replace(entry, entry + "," + entry);
            Assert.AreNotEqual(LegacyJson, invalid);
            File.WriteAllText(Path.Combine(_directory, "second-spring.json"), invalid);
            Assert.AreEqual(SaveResult.InvalidData, _sessions.Saves.LoadWithResult());
            Assert.AreSame(before, _sessions.Current);

            // Bản lưu cùng phiên bản có đúng một phần thưởng vẫn phải tải được.
            File.WriteAllText(Path.Combine(_directory, "second-spring.json"), LegacyJson);
            Assert.AreEqual(SaveResult.Success, _sessions.Saves.LoadWithResult());
            Assert.AreEqual(3, _sessions.Current.Minigames.Manager.PendingRewards[MinigameReward.FishFeed]);
            Assert.AreEqual(4, _plots.Plot.Crop.Yield);
        }
    }
}
