using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using SecondSpring.Application.Data;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Farming;
using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure.Persistence;
using SecondSpring.UnityGame;

namespace SecondSpring.Tests.Vu.Integration
{
    [Category("Vu"), Category("Integration")]
    public sealed class FarmSaveIntegrationTests
    {
        private string _directory;
        private string SavePath => Path.Combine(_directory, "second-spring.json");

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SecondSpring-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (!Directory.Exists(_directory)) return;
            File.Delete(SavePath);
            Directory.Delete(_directory);
        }

        [Test]
        public void MainFarmHasDistinctPlotIdsAndRenderers()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/MainFarm.unity");
            try
            {
                var bootstrap = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<GameBootstrap>(true)).Single();
                var config = new UnityEditor.SerializedObject(bootstrap).FindProperty("_config").objectReferenceValue
                    as SecondSpring.Infrastructure.Configuration.GameConfig;
                Assert.IsNotNull(config);
                Assert.DoesNotThrow(() => config.CreateSettings());

                var view = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<PlantSystemView>(true)).Single();
                var tiles = view.GetComponentsInChildren<BoxCollider2D>();
                Assert.AreEqual(39, tiles.Length);
                var ids = view.PreparePlots();
                CollectionAssert.AreEquivalent(Enumerable.Range(1, 39).Select(i => $"Ô đất {i:00}"), ids);
                tiles[0].name = "Đổi tên GameObject";
                CollectionAssert.AreEqual(ids, view.PlotIds());
                foreach (var tile in tiles)
                {
                    Assert.IsNotNull(tile.GetComponent<SpriteRenderer>(), tile.name);
                    Assert.IsNotNull(tile.transform.GetChild(0).GetComponent<SpriteRenderer>(), tile.name);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void ThirdHarvestSurvivesReloadAndFullInventoryThenLeavesResidue()
        {
            var repository = new JsonSaveRepository(_directory);
            using var sessions = new FarmSessionController(new GameClock(TestSettings.Standard), new[] { "A" }, repository);
            var farm = sessions.Current;
            farm.Wallet.RestoreState(120);
            var seed = CropDefinition.All.Single(c => c.Type == CropType.Strawberry);
            var plot = farm.Farming.GetPlot("A");
            Assert.AreEqual(TradeResult.Success, farm.Shop.Buy(seed.SeedItem, 2));
            Assert.IsTrue(farm.Farming.Till(plot));
            farm.Farming.OnTimeElapsed(1);
            Assert.IsTrue(farm.Farming.Plant(plot, seed));
            foreach (int hours in new[] { 48, 48, 24 })
            {
                Assert.IsTrue(farm.Farming.Water(plot));
                farm.Farming.OnTimeElapsed(hours);
                if (plot.Status == FarmPlotStatus.Ripe) Assert.IsTrue(farm.Farming.Harvest(plot));
            }
            Assert.AreEqual(2, plot.CurrentCrop.HarvestCount);
            Assert.AreEqual(SaveResult.Success, farm.House.SaveWithResult());
            Assert.AreEqual(SaveResult.Success, sessions.Saves.LoadWithResult());
            farm = sessions.Current;
            plot = farm.Farming.GetPlot("A");
            Assert.AreEqual(2, plot.CurrentCrop.HarvestCount);
            Assert.IsTrue(farm.Farming.Water(plot));
            farm.Farming.OnTimeElapsed(24);
            Assert.AreEqual(6, farm.Inventory.GetQuantity(seed.ProductItem));
            Assert.IsTrue(farm.Inventory.TryAdd(seed.ProductItem, 94));
            Assert.IsFalse(farm.Farming.Harvest(plot));
            Assert.AreEqual(2, plot.CurrentCrop.HarvestCount);
            Assert.IsTrue(farm.Inventory.TryRemove(seed.ProductItem, 3));
            Assert.IsTrue(farm.Farming.Harvest(plot));
            Assert.AreEqual(100, farm.Inventory.GetQuantity(seed.ProductItem));
            Assert.AreEqual(FarmPlotStatus.Residue, plot.Status);
            Assert.IsNull(plot.CurrentCrop);
            Assert.AreEqual(SaveResult.Success, farm.House.SaveWithResult(true));
            Assert.AreEqual(SaveResult.Success, sessions.Saves.LoadWithResult());
            farm = sessions.Current;
            plot = farm.Farming.GetPlot("A");
            Assert.AreEqual(FarmPlotStatus.Residue, plot.Status);
            Assert.IsFalse(farm.Farming.Harvest(plot));
            Assert.IsTrue(farm.Farming.Till(plot));
            farm.Farming.OnTimeElapsed(1);
            Assert.IsTrue(farm.Farming.Plant(plot, seed));
            Assert.AreEqual(0, plot.CurrentCrop.HarvestCount);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LoadPreservesHarvestCountAndRejectsMissingOrInvalidCounts(bool regrowing)
        {
            var repository = new JsonSaveRepository(_directory);
            using var sessions = new FarmSessionController(new GameClock(TestSettings.Standard), new[] { "A" }, repository);
            var farm = sessions.Current;
            var seed = CropDefinition.All.Single(c => c.Type == CropType.Apple);
            var plot = farm.Farming.GetPlot("A");
            Assert.IsTrue(farm.Inventory.TryAdd(seed.SeedItem, 1));
            Assert.IsTrue(farm.Farming.Till(plot));
            farm.Farming.OnTimeElapsed(1);
            Assert.IsTrue(farm.Farming.Plant(plot, seed));
            if (regrowing)
            {
                Assert.IsTrue(farm.Farming.Water(plot));
                farm.Farming.OnTimeElapsed(seed.Stage1Duration);
                Assert.IsTrue(farm.Farming.Water(plot));
                farm.Farming.OnTimeElapsed(seed.Stage2Duration);
                Assert.IsTrue(farm.Farming.Harvest(plot));
                Assert.AreEqual(FarmPlotStatus.Regrowing, plot.Status);
            }
            Assert.AreEqual(SaveResult.Success, farm.House.SaveWithResult());
            Assert.AreEqual(SaveResult.Success, sessions.Saves.LoadWithResult());
            farm = sessions.Current;
            Assert.AreEqual(regrowing ? 1 : 0, farm.Farming.GetPlot("A").CurrentCrop.HarvestCount);
            var json = File.ReadAllText(SavePath);
            var missingCount = System.Text.RegularExpressions.Regex.Replace(
                json, @"""HarvestCount""\s*:\s*[01]\s*,", "");
            StringAssert.DoesNotContain("HarvestCount", missingCount);
            File.WriteAllText(SavePath, missingCount);
            Assert.AreEqual(SaveResult.InvalidData, sessions.Saves.LoadWithResult());
            Assert.AreSame(farm, sessions.Current);
            File.WriteAllText(SavePath, json);
            var save = repository.Read();
            foreach (int count in regrowing ? new[] { -1, 0, 3, 4 } : new[] { -1, 1, 3, 4 })
            {
                save.Plots.Single().Crop.HarvestCount = count;
                repository.Write(save, true);
                Assert.AreEqual(SaveResult.InvalidData, sessions.Saves.LoadWithResult());
                Assert.AreSame(farm, sessions.Current);
            }
        }

        [Test]
        public void LoadRestoresPlantedCropStockWalletAndDailyOrderTogether()
        {
            var repository = new JsonSaveRepository(_directory);
            using var sessions = new FarmSessionController(new GameClock(TestSettings.Standard), new[] { "A", "B" }, repository);
            var farm = sessions.Current;
            var seed = CropDefinition.All.Single(c => c.Type == CropType.Rice);
            Assert.AreEqual(TradeResult.Success, farm.Shop.Buy(seed.SeedItem, 2));
            var plot = farm.Farming.GetPlot("A");
            Assert.IsTrue(farm.Farming.Till(plot));
            farm.Clock.Update(12.5f);
            Assert.IsTrue(farm.Farming.Plant(plot, seed));
            var order = farm.Shop.GetDailyOrder().ItemType;
            Assert.AreEqual(SaveResult.Success, farm.House.SaveWithResult());
            Assert.AreEqual(TradeResult.Success, farm.Shop.Buy(seed.SeedItem, 1));
            Assert.AreEqual(SaveResult.Success, sessions.Saves.LoadWithResult());
            var loaded = sessions.Current;
            Assert.AreNotSame(farm, loaded);
            Assert.AreEqual(CropType.Rice, loaded.Farming.GetPlot("A").CurrentCrop.Definition.Type);
            Assert.IsNull(loaded.Farming.GetPlot("B").CurrentCrop);
            Assert.AreEqual(1, loaded.Inventory.GetQuantity(ItemType.RiceSeed));
            Assert.AreEqual(80, loaded.Wallet.Balance);
            Assert.AreEqual(order, loaded.Shop.GetDailyOrder().ItemType);
        }
    }
}
