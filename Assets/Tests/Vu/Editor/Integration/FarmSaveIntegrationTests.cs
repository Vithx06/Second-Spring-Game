using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using SecondSpring.Application.Interfaces;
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
        [Test]
        public void MainFarmHasDistinctPlotIdsAndRenderers()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/MainFarm.unity");
            try
            {
                var view = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<PlantSystemView>(true)).Single();
                var tiles = view.GetComponentsInChildren<BoxCollider2D>();
                Assert.AreEqual(39, tiles.Length);
                Assert.AreEqual(tiles.Length, tiles.Select(tile => tile.name).Distinct().Count());
                foreach (var tile in tiles)
                {
                    Assert.IsNotNull(tile.GetComponent<SpriteRenderer>(), tile.name);
                    Assert.IsNotNull(tile.transform.GetChild(0).GetComponent<SpriteRenderer>(), tile.name);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void LoadRestoresPlantedCropStockWalletAndDailyOrderTogether()
        {
            var directory = Path.Combine(Path.GetTempPath(), "SecondSpring-" + Guid.NewGuid().ToString("N"));
            try
            {
                var repository = new JsonSaveRepository(directory);
                using var sessions = new FarmSessionController(new GameClock(), new[] { "A", "B" }, repository);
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
                Assert.AreEqual(SaveResult.Success, farm.House.LoadWithResult());
                var loaded = sessions.Current;
                Assert.AreNotSame(farm, loaded);
                Assert.AreEqual(CropType.Rice, loaded.Farming.GetPlot("A").CurrentCrop.Definition.Type);
                Assert.IsNull(loaded.Farming.GetPlot("B").CurrentCrop);
                Assert.AreEqual(1, loaded.Inventory.GetQuantity(ItemType.RiceSeed));
                Assert.AreEqual(980, loaded.Wallet.Balance);
                Assert.AreEqual(order, loaded.Shop.GetDailyOrder().ItemType);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    File.Delete(Path.Combine(directory, "second-spring.json"));
                    Directory.Delete(directory);
                }
            }
        }
    }
}
