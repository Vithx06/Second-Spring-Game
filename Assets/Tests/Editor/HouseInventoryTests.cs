using NUnit.Framework;
using SecondSpring.Application;
using SecondSpring.Application.Data;
using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure.Persistence;
using SecondSpring.UnityGame;
using System.IO;

namespace SecondSpring.Tests.Extensions
{
    [Category("Facade")]
    public sealed class HouseInventoryTests
    {
        [Test]
        public void OverviewCountsUnitsAcrossTypesAndTracksRemovals()
        {
            using var farm = new FarmSession(new GameClock(TestSettings.Standard), new[] { "A" });
            Assert.AreEqual(0, farm.House.GetOverview().ItemCount);
            Assert.IsTrue(farm.Inventory.TryAdd(ItemType.RiceSeed, 3));
            Assert.IsTrue(farm.Inventory.TryAdd(ItemType.ChickenEgg, 2));
            var before = farm.House.GetOverview();
            Assert.IsTrue(farm.Inventory.TryRemove(ItemType.ChickenEgg, 1));
            Assert.AreEqual(4, farm.House.GetOverview().ItemCount);
            Assert.AreEqual(5, before.ItemCount);
        }

        [Test]
        public void OverviewUsesRestoredInventoryAfterLoad()
        {
            var dir = Path.Combine(Path.GetTempPath(), System.Guid.NewGuid().ToString("N"));
            try
            {
                using var sessions = new FarmSessionController(new GameClock(TestSettings.Standard),
                    new[] { "A" }, new JsonSaveRepository(dir));
                Assert.IsTrue(sessions.Current.Inventory.TryAdd(ItemType.RiceSeed, 3));
                Assert.AreEqual(SaveResult.Success, sessions.Saves.SaveWithResult());
                Assert.IsTrue(sessions.Current.Inventory.TryRemove(ItemType.RiceSeed, 1));
                Assert.AreEqual(SaveResult.Success, sessions.Saves.LoadWithResult());
                Assert.AreEqual(3, sessions.Current.House.GetOverview().ItemCount);
            }
            finally
            {
                File.Delete(Path.Combine(dir, "second-spring.json"));
                if (Directory.Exists(dir)) Directory.Delete(dir);
            }
        }
    }
}
