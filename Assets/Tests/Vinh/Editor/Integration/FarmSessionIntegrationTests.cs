using System;
using System.IO;
using NUnit.Framework;
using SecondSpring.Application.Data;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Farming;
using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Trading;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Minigames;
using SecondSpring.Domain.Time;
using SecondSpring.Exceptions;
using SecondSpring.Infrastructure.Persistence;
using SecondSpring.UnityGame;

namespace SecondSpring.Tests.Vinh.Integration
{
    [Category("Vinh"), Category("Integration")]
    public sealed class FarmSessionIntegrationTests
    {
        private string _directory;
        private JsonSaveRepository _repository;
        private FarmSessionController _sessions;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SecondSpring-" + Guid.NewGuid().ToString("N"));
            _repository = new JsonSaveRepository(_directory);
            _sessions = new FarmSessionController(new GameClock(TestSettings.Standard), new[] { "A" }, _repository);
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
        public void ControllersSwitchOnlyAfterSuccessfulLoad()
        {
            var settings = new SecondSpring.Domain.GameSettings(250, 5000, 12, 120, 9);
            _sessions.Dispose();
            _sessions = new FarmSessionController(new GameClock(settings), new[] { "A" }, _repository);
            var original = _sessions.Current;
            Assert.AreEqual(250, original.Wallet.Balance);
            Assert.AreEqual(9, original.Clock.Hour);
            Assert.AreEqual(12, original.Conditions.GetMaxDay());
            original.Clock.Advance(5);
            Assert.AreEqual(10, original.Clock.Hour);
            var animals = _sessions.Animals;
            var games = _sessions.Minigames;
            Assert.AreEqual(SaveResult.Success, original.House.SaveWithResult());
            var data = _repository.Read();
            data.Minigame.Day++;
            Assert.IsTrue(_repository.Write(data, true));
            Assert.AreEqual(SaveResult.InvalidData, _sessions.Saves.LoadWithResult());
            Assert.AreSame(original, _sessions.Current);
            Assert.AreSame(animals, _sessions.Animals);
            Assert.AreSame(games, _sessions.Minigames);

            data.Minigame.Day--;
            foreach (var status in new[] { GameStatus.Lost, GameStatus.Won, (GameStatus)99 })
            {
                data.Status = status;
                Assert.IsTrue(_repository.Write(data, true));
                Assert.IsNull(_sessions.Saves.GetSaveInfo());
                Assert.AreEqual(SaveResult.InvalidData, _sessions.Saves.LoadWithResult());
                Assert.AreSame(original, _sessions.Current);
                Assert.IsFalse(original.Clock.IsStopped);
            }

            data.Status = GameStatus.Playing;
            data.Minigame.PendingRewards.Add(ItemType.FertilizerSpeed, 1);
            Assert.IsTrue(_repository.Write(data, true));
            Assert.AreEqual(SaveResult.InvalidData, _sessions.Saves.LoadWithResult());
            Assert.AreSame(original, _sessions.Current);

            data.Minigame.PendingRewards.Clear();
            Assert.IsTrue(_repository.Write(data, true));
            Assert.AreEqual(SaveResult.Success, _sessions.Saves.LoadWithResult());
            var loaded = _sessions.Current;
            Assert.AreNotSame(original, loaded);
            Assert.AreSame(settings, loaded.Clock.Settings);
            Assert.AreEqual(10, loaded.Clock.Hour);
            Assert.AreEqual(5000, loaded.Conditions.MoneyGoal);
            Assert.AreSame(loaded.Pens.GetPen(AnimalType.Chicken).Animals,
                _sessions.Animals.GetAnimals(AnimalType.Chicken));
            Assert.AreNotSame(animals, _sessions.Animals);
            Assert.AreSame(loaded.Minigames, _sessions.Minigames.Manager);
            Assert.IsFalse(original.Minigames.CanSave);
            Assert.IsTrue(loaded.Minigames.CanSave);

            data.Balance = loaded.Conditions.MoneyGoal;
            Assert.IsTrue(_repository.Write(data, true));
            Assert.AreEqual(SaveResult.Success, _sessions.Saves.LoadWithResult());
            Assert.AreEqual(GameStatus.Won, _sessions.Current.Conditions.Status);
            Assert.IsTrue(_sessions.Current.Clock.IsStopped);
        }

        [Test]
        public void EveryItemTypeHasAMarketIconWithTheSameName()
        {
            var icons = UnityEngine.Resources.LoadAll<UnityEngine.Sprite>("Items");
            foreach (var name in Enum.GetNames(typeof(ItemType)))
                Assert.AreEqual(1, Array.FindAll(icons, icon => icon.name == name).Length, name);
        }

        [Test]
        public void EveryCatalogItemSurvivesSaveAndUnknownKeysLeaveTheSessionIntact()
        {
            var farm = _sessions.Current;
            foreach (ItemType type in Enum.GetValues(typeof(ItemType)))
            {
                Assert.AreEqual(type, farm.Shop.FindOffer(type).Item.Type);
                Assert.IsTrue(farm.Inventory.TryAdd(type, farm.Inventory.GetMaxQuantity(type)), type.ToString());
            }
            var expected = farm.Inventory.CaptureState();
            Assert.AreEqual(SaveResult.Success, farm.House.SaveWithResult());
            Assert.AreEqual(SaveResult.Success, _sessions.Saves.LoadWithResult());
            var loaded = _sessions.Current;
            CollectionAssert.AreEquivalent(expected, loaded.Inventory.CaptureState());

            var data = _repository.Read();
            Assert.AreEqual(50, data.InventoryItems[ItemType.RiceSeed]);
            Assert.AreEqual(100, data.InventoryItems[ItemType.Apple]);
            var path = Path.Combine(_directory, "second-spring.json");
            var json = File.ReadAllText(path);
            StringAssert.Contains("\"RiceSeed\"", json);
            StringAssert.Contains("\"Apple\"", json);

            data.InventoryItems[ItemType.RiceSeed] = 51;
            Assert.IsTrue(_repository.Write(data, true));
            Assert.AreEqual(SaveResult.InvalidData, _sessions.Saves.LoadWithResult());
            Assert.AreSame(loaded, _sessions.Current);

            File.WriteAllText(path, json.Replace("\"RiceSeed\"", "\"Chicken_Young\""));
            Assert.Throws<InvalidSaveDataException>(() => _repository.Read());
            Assert.AreEqual(SaveResult.InvalidData, _sessions.Saves.LoadWithResult());
            Assert.AreSame(loaded, _sessions.Current);
            CollectionAssert.AreEquivalent(expected, loaded.Inventory.CaptureState());
        }

        [Test]
        public void InvalidPlotDoesNotReplaceTheCurrentFarm()
        {
            var farm = _sessions.Current;
            var plot = farm.Farming.GetPlot("A");
            Assert.IsTrue(farm.Farming.Till(plot));
            Assert.AreEqual(SaveResult.Success, farm.House.SaveWithResult());
            var data = _repository.Read();
            data.Plots[0].HoursLeft = -1;
            Assert.IsTrue(_repository.Write(data, true));

            Assert.AreEqual(SaveResult.InvalidData, _sessions.Saves.LoadWithResult());
            Assert.AreSame(farm, _sessions.Current);
            Assert.AreSame(plot, farm.Farming.GetPlot("A"));
            Assert.AreEqual(FarmPlotStatus.Tilling, plot.Status);
            Assert.AreEqual(1f, plot.TillingTimeRemaining);
        }

        [Test]
        public void FreshSessionLoadsTimeOrdersAnimalsStockAndPlots()
        {
            var farm = _sessions.Current;
            Assert.AreEqual(TradeResult.Success, farm.Shop.BuyAnimal(AnimalType.Chicken, 1));
            Assert.AreEqual(TradeResult.Success, farm.Shop.Buy(ItemType.PoultryFeed, 1));
            Assert.IsTrue(farm.Animals.FeedPen(AnimalType.Chicken));
            farm.Clock.SetSpeed(2);
            farm.Clock.Advance(150.123);
            Assert.IsTrue(farm.Shop.TryRestoreState(new DailyOrderSaveData
                { Day = 2, Item = "ChickenEgg", RewardAmount = 200 }));
            Assert.IsTrue(farm.Inventory.TryAdd(ItemType.ChickenEgg, 13));
            Assert.AreEqual(TradeResult.Success, farm.Shop.CompleteDailyOrder());
            Assert.IsTrue(farm.Farming.Till(farm.Farming.GetPlot("A")));
            farm.Clock.Advance(TestSettings.Standard.RealSecondsPerDay / 48 / farm.Clock.SpeedMultiplier);
            var savedTime = farm.Clock.MinuteOfDay;
            var savedBalance = farm.Wallet.Balance;
            Assert.AreEqual(SaveResult.Success, farm.House.SaveWithResult());
            var json = File.ReadAllText(Path.Combine(_directory, "second-spring.json"));
            StringAssert.Contains("\n  \"Clock\"", json);
            StringAssert.Contains("\n    \"CurrentDay\"", json);
            var path = Path.Combine(_directory, "second-spring.json");
            var missingCompleted = json.Replace("\"Completed\": true,", "");
            StringAssert.DoesNotContain("\"Completed\"", missingCompleted);
            File.WriteAllText(path, missingCompleted);
            Assert.AreEqual(SaveResult.InvalidData, _sessions.Saves.LoadWithResult());
            Assert.AreSame(farm, _sessions.Current);
            Assert.IsTrue(farm.Shop.GetDailyOrder().IsCompleted);
            File.WriteAllText(path, json);
            _sessions.Dispose();
            _sessions = new FarmSessionController(new GameClock(TestSettings.Standard), new[] { "A" }, _repository);
            Assert.AreEqual(SaveResult.Success, _sessions.Saves.LoadWithResult());
            var loaded = _sessions.Current;
            var plot = loaded.Farming.GetPlot("A");
            Assert.AreEqual(FarmPlotStatus.Tilling, plot.Status);
            Assert.AreEqual(.5f, plot.TillingTimeRemaining, .000001f);
            Assert.AreEqual(2, loaded.Clock.Day);
            Assert.AreEqual(2, loaded.Clock.SpeedMultiplier);
            Assert.AreEqual(savedTime, loaded.Clock.MinuteOfDay, 0.000001);
            Assert.AreEqual(savedBalance, loaded.Wallet.Balance);
            Assert.AreEqual(3, loaded.Inventory.GetQuantity(ItemType.ChickenEgg));
            Assert.IsTrue(loaded.Shop.GetDailyOrder().IsCompleted);
            Assert.AreEqual(TradeResult.OrderUnavailable, loaded.Shop.CompleteDailyOrder());
            Assert.AreEqual(savedBalance, loaded.Wallet.Balance);
            Assert.AreEqual(1, loaded.Pens.GetPen(AnimalType.Chicken).Animals[0].Age);
            Assert.AreEqual(SaveResult.ConfirmationRequired, loaded.House.SaveWithResult());
        }

        [Test]
        public void FinalDaySaleStopsClockImmediatelyAndCancelsMinigame()
        {
            var farm = _sessions.Current;
            // Khôi phục số dư sát mục tiêu rồi bán đúng một quả trứng ở ngày cuối.
            Assert.AreEqual(SaveResult.Success, farm.House.SaveWithResult());
            var data = _repository.Read();
            data.Balance = 99990;
            Assert.IsTrue(_repository.Write(data, true));
            Assert.AreEqual(SaveResult.Success, _sessions.Saves.LoadWithResult());
            farm = _sessions.Current;
            Assert.IsTrue(farm.Inventory.TryAdd(ItemType.ChickenEgg, 1));
            farm.Clock.Advance(364 * 300 + 137.5);
            Assert.AreEqual(1, farm.House.GetOverview().RemainingDays);
            Assert.IsTrue(_sessions.Minigames.AcceptInvitation());
            Assert.AreEqual(TradeResult.NotEnoughItems, farm.Shop.Sell(ItemType.ChickenEgg, 2));
            Assert.AreEqual(GameStatus.Playing, farm.Conditions.Status);
            Assert.AreEqual(TradeResult.Success, farm.Shop.Sell(ItemType.ChickenEgg, 1));
            Assert.AreEqual(GameStatus.Won, farm.Conditions.Status);
            Assert.IsTrue(farm.Clock.IsStopped);
            Assert.IsNull(farm.Minigames.ActiveMinigame);
            Assert.IsFalse(farm.Minigames.CanSave);
            farm.Clock.Advance(300);
            Assert.AreEqual(365, farm.Clock.Day);
        }

        [Test]
        public void FeedingProducesEggsThatCanBeCollectedInPartsAndSold()
        {
            var farm = _sessions.Current;
            var animals = _sessions.Animals;
            const AnimalType type = AnimalType.Chicken;
            farm.Wallet.RestoreState(130);
            Assert.AreEqual(TradeResult.Success, farm.Shop.BuyAnimal(type, 5));
            Assert.AreEqual(TradeResult.Success, farm.Shop.Buy(ItemType.PoultryFeed, 6));
            var pen = farm.Pens.GetPen(type);
            for (int day = 1; day <= 6; day++)
            {
                Assert.IsTrue(animals.FeedPen(type));
                Assert.IsFalse(animals.FeedPen(type));
                farm.Clock.Advance(TestSettings.Standard.RealSecondsPerDay);
                Assert.AreEqual(day == 6 ? 5 : 0, pen.StoredProducts);
            }

            Assert.AreEqual(0, farm.Inventory.GetQuantity(ItemType.PoultryFeed));
            Assert.AreEqual(5, farm.House.GetOverview().AdultAnimalCount);
            Assert.AreEqual(5, animals.GetAdultCount(type));
            Assert.IsTrue(animals.HarvestAnimal(type, pen.Animals[0].Id));
            Assert.IsTrue(animals.HarvestAllAdults(type));
            Assert.AreEqual(10, farm.Inventory.GetQuantity(ItemType.ChickenMeat));
            Assert.IsTrue(farm.Inventory.TryAdd(ItemType.ChickenEgg, 98));
            Assert.AreEqual(2, animals.CollectProducts(type));
            Assert.AreEqual(3, pen.StoredProducts);
            Assert.AreEqual(0, animals.CollectProducts(type));
            Assert.AreEqual(TradeResult.Success, farm.Shop.Sell(ItemType.ChickenEgg, 3));
            Assert.AreEqual(3, animals.CollectProducts(type));
            Assert.AreEqual(0, pen.StoredProducts);
            Assert.AreEqual(100, farm.Inventory.GetQuantity(ItemType.ChickenEgg));
            Assert.AreEqual(30, farm.Wallet.Balance);
        }

        [Test]
        public void FullInventoryKeepsPendingRewardAcrossReloadWithoutDuplication()
        {
            var farm = _sessions.Current;
            Assert.IsTrue(farm.Inventory.TryAdd(ItemType.FertilizerYield, 49));
            Assert.IsTrue(farm.Inventory.TryAdd(ItemType.FertilizerSpeed, 49));
            farm.Clock.Advance(11 * TestSettings.Standard.RealSecondsPerDay / 24);
            var games = _sessions.Minigames;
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
            Assert.That(item, Is.EqualTo(ItemType.FertilizerYield).Or.EqualTo(ItemType.FertilizerSpeed));
            Assert.AreEqual(50, farm.Inventory.GetQuantity(item));
            Assert.AreEqual(2, games.Manager.PendingRewards[item]);
            Assert.AreEqual(SaveResult.Success, farm.House.SaveWithResult());
            Assert.AreEqual(SaveResult.Success, _sessions.Saves.LoadWithResult());

            var loaded = _sessions.Current;
            Assert.AreEqual(0, _sessions.Minigames.ClaimAll());
            Assert.IsTrue(loaded.Inventory.TryRemove(item, 1));
            Assert.IsTrue(loaded.Inventory.TryRemove(item, 1));
            Assert.AreEqual(2, _sessions.Minigames.ClaimAll());
            Assert.AreEqual(0, _sessions.Minigames.ClaimAll());
            Assert.AreEqual(50, loaded.Inventory.GetQuantity(item));
            Assert.IsEmpty(loaded.Minigames.PendingRewards);
        }

        private const string ValidSaveJson = @"{
                ""SavedAt"":""2026-12-22T08:00:00.0000000Z"", ""Status"":0, ""Balance"":750,
                ""Clock"":{""CurrentDay"":2,""CurrentHour"":6,""ElapsedSeconds"":12.5,""SpeedMultiplier"":2},
                ""InventoryItems"":{""RiceSeed"":3,""Apple"":4,""FishFeed"":2},
                ""Herd"":{""NextId"":2,""Pens"":[
                    {""Type"":0,""FedDay"":1,""StoredProducts"":0,""Animals"":[{""Id"":1,""Age"":1,""GrowthProgress"":1,""ProductionProgress"":0}]},
                    {""Type"":1,""FedDay"":0,""StoredProducts"":0,""Animals"":[]},
                    {""Type"":2,""FedDay"":0,""StoredProducts"":0,""Animals"":[]},
                    {""Type"":3,""FedDay"":0,""StoredProducts"":0,""Animals"":[]},
                    {""Type"":4,""FedDay"":0,""StoredProducts"":0,""Animals"":[]}]},
                ""Plots"":[{""Id"":""A"",""Phase"":6,""Duration"":48,""HoursLeft"":40,
                    ""Crop"":{""Species"":""Rice"",""Waterings"":0,""DryHours"":0,""DroughtLoss"":false,
                    ""Fertilizer"":1,""NextStageFactor"":1,""Yield"":5,""HarvestCount"":0}}],
                ""DailyOrder"":{""Day"":2,""Item"":""Rice"",""Reward"":160,""Completed"":false},
                ""Minigame"":{""Day"":2,""Hour"":6,""HasInvitation"":true,""Invitation"":1,
                    ""PendingRewards"":[{""Item"":3,""Quantity"":3}]}
            }";

        [TestCase(ItemType.RiceSeed)]
        [TestCase(ItemType.Beef)]
        public void InventoryItemsOutsideRewardListsCannotBeLoadedAsRewards(ItemType item)
        {
            var before = _sessions.Current;
            Assert.AreEqual(SaveResult.Success, before.House.SaveWithResult());
            var data = _repository.Read();
            data.Minigame.PendingRewards.Add(item, 1);
            Assert.IsTrue(_repository.Write(data, true));
            Assert.AreEqual(SaveResult.InvalidData, _sessions.Saves.LoadWithResult());
            Assert.AreSame(before, _sessions.Current);
            Assert.IsEmpty(before.Minigames.PendingRewards);
        }

        [Test]
        public void InvalidRewardsInSaveDoNotReplaceCurrentSession()
        {
            var before = _sessions.Current;
            Directory.CreateDirectory(_directory);
            const string entry = @"{""Item"":3,""Quantity"":3}";
            var invalid = ValidSaveJson.Replace(entry, entry + "," + entry);
            Assert.AreNotEqual(ValidSaveJson, invalid);
            File.WriteAllText(Path.Combine(_directory, "second-spring.json"), invalid);
            var error = Assert.Throws<InvalidSaveDataException>(() => _repository.Read());
            Assert.IsNotNull(error.InnerException);
            Assert.AreEqual(SaveResult.InvalidData, _sessions.Saves.LoadWithResult());
            Assert.AreSame(before, _sessions.Current);

            // 06:00 ngày 2 còn lời mời cắt cỏ đầu tiên. Chỉ lượt đập chuột tối qua có thể đã thắng.
            var path = Path.Combine(_directory, "second-spring.json");
            foreach (string bad in new[]
            {
                ValidSaveJson.Replace(entry, @"{""Item"":3,""Quantity"":4}"),
                ValidSaveJson.Replace(entry, @"{""Item"":2,""Quantity"":1}"),
                ValidSaveJson.Replace(entry, @"{""Item"":3,""Quantity"":1},{""Item"":4,""Quantity"":1}"),
                ValidSaveJson.Replace(@"""HasInvitation"":true,", ""),
                ValidSaveJson.Replace(@"""Invitation"":1,", "")
            })
            {
                Assert.AreNotEqual(ValidSaveJson, bad);
                File.WriteAllText(path, bad);
                Assert.AreEqual(SaveResult.InvalidData, _sessions.Saves.LoadWithResult(), bad);
                Assert.AreSame(before, _sessions.Current);
            }

            // Một phần thưởng hợp lệ phải được khôi phục đúng một lần.
            File.WriteAllText(Path.Combine(_directory, "second-spring.json"), ValidSaveJson);
            Assert.AreEqual(SaveResult.Success, _sessions.Saves.LoadWithResult());
            Assert.AreEqual(3, _sessions.Current.Inventory.GetQuantity(ItemType.RiceSeed));
            Assert.AreEqual(4, _sessions.Current.Inventory.GetQuantity(ItemType.Apple));
            Assert.AreEqual(2, _sessions.Current.Inventory.GetQuantity(ItemType.FishFeed));
            Assert.AreEqual(MinigameType.GrassCutting, _sessions.Current.Minigames.CurrentInvitation);
            Assert.AreEqual(3, _sessions.Current.Minigames.PendingRewards[ItemType.FertilizerYield]);
            var loaded = _sessions.Current;
            Assert.AreEqual(5, loaded.Farming.GetPlot("A").CurrentCrop.Yield);
            Assert.AreEqual(SaveResult.Success, loaded.House.SaveWithResult(true));
            var rewritten = File.ReadAllText(Path.Combine(_directory, "second-spring.json"));
            StringAssert.Contains("\"RiceSeed\"", rewritten);
            StringAssert.Contains("\"Rice\"", rewritten);
            StringAssert.Contains("\"Herd\"", rewritten);
            Assert.AreEqual(2, _repository.Read().Herd.NextId);
            var overview = loaded.House.GetOverview();
            Assert.AreEqual(1, overview.TotalPlotCount);
            Assert.AreEqual(1, overview.PlantedCropCount);
            Assert.AreEqual(1, overview.MatureCropCount);

            // Sau khi lời mời đã được dùng, phần thưởng hai trò có thể cùng tồn tại.
            var data = _repository.Read();
            data.Minigame.CurrentInvitation = null;
            data.Minigame.PendingRewards.Add(ItemType.FishFeed, 2);
            Assert.IsTrue(_repository.Write(data, true));
            Assert.AreEqual(SaveResult.Success, _sessions.Saves.LoadWithResult());
            Assert.AreEqual(5, _sessions.Minigames.ClaimAll());
            Assert.AreEqual(0, _sessions.Minigames.ClaimAll());
        }
    }
}
