using System.Linq;
using NUnit.Framework;
using SecondSpring.Domain.Farming;
using SecondSpring.Domain.Inventory;

namespace SecondSpring.Tests.Vu.Unit
{
    [Category("Vu"), Category("Unit")]
    public sealed class FarmingUnitTests
    {
        private static CropDefinition Seed(CropType type) =>
            CropDefinition.All.Single(c => c.Type == type);

        private static SingleHarvestCrop Rice() => new SingleHarvestCrop(Seed(CropType.Rice));

        [Test]
        public void PlotNeedsOneHourOfTillingAndAcceptsOnlyOneCrop()
        {
            var plot = new FarmPlot("A");
            var rice = Rice();
            Assert.IsFalse(plot.Plant(rice));
            Assert.IsTrue(plot.StartTilling());
            plot.UpdateTilling(.5f);
            Assert.IsFalse(plot.StartTilling());
            Assert.IsFalse(plot.Plant(rice));
            plot.UpdateTilling(.5f);
            Assert.IsTrue(plot.Plant(rice));
            Assert.IsFalse(plot.Plant(Rice()));
            Assert.AreSame(rice, plot.CurrentCrop);
        }

        [Test]
        public void DroughtAcrossTwoStagesReducesYieldOnlyOnce()
        {
            var apple = new RegrowingCrop(Seed(CropType.Apple));
            for (int stage = 0; stage < 2; stage++)
            {
                apple.UpdateGrowth(12);
                Assert.AreEqual(96, apple.HoursLeft);
                Assert.IsTrue(apple.Water());
                apple.UpdateGrowth(96);
            }
            Assert.AreEqual(CropState.Ripe, apple.State);
            Assert.AreEqual(3, apple.Yield);
            apple.UpdateGrowth(48);
            Assert.AreEqual(CropState.Rotten, apple.State);
            Assert.IsFalse(apple.Harvest());
        }

        [Test]
        public void OverflowHoursCountTowardsNextStageDrought()
        {
            var rice = Rice();
            rice.Water();
            rice.UpdateGrowth(47);
            Assert.AreEqual(CropState.Growing, rice.State);
            Assert.AreEqual(23, rice.DryHours);
            rice.UpdateGrowth(1);
            Assert.AreEqual(CropState.Rotten, rice.State);
            Assert.IsFalse(rice.Water());
        }

        [Test]
        public void FifthWateringKillsCropBeforeHarvest()
        {
            var rice = Rice();
            for (int i = 0; i < 4; i++) Assert.IsTrue(rice.Water());
            Assert.AreEqual(CropState.Seedling, rice.State);
            Assert.IsTrue(rice.Water());
            Assert.AreEqual(CropState.Rotten, rice.State);
            Assert.IsFalse(rice.Harvest());
        }

        [Test]
        public void SpeedFertilizerShortensRemainingTimeAndNextStageOnlyOnce()
        {
            var rice = Rice();
            rice.Water();
            rice.UpdateGrowth(4);
            Assert.IsTrue(rice.Fertilize(new FertilizerDefinition(ItemType.FertilizerSpeed)));
            Assert.IsFalse(rice.Fertilize(new FertilizerDefinition(ItemType.FertilizerYield)));
            Assert.AreEqual(15, rice.HoursLeft);
            rice.UpdateGrowth(15);
            Assert.AreEqual(18, rice.HoursLeft);
            Assert.AreEqual(3, rice.CalculateYield());
        }

        [Test]
        public void StrawberryRegrowsWithoutAnotherSeed()
        {
            var berry = new RegrowingCrop(Seed(CropType.Strawberry));
            for (int i = 0; i < 2; i++)
            {
                berry.Water();
                berry.UpdateGrowth(48);
            }
            Assert.IsTrue(berry.Harvest());
            Assert.AreEqual(CropState.Regrowing, berry.State);
            Assert.IsFalse(berry.Harvest());
            berry.Water();
            berry.UpdateGrowth(24);
            Assert.AreEqual(3, berry.Yield);
            Assert.IsTrue(berry.Harvest());
        }
    }
}
