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
        public void RegrowingCropsYieldThreeHarvestsIncludingTheFirst()
        {
            AssertThreeHarvests(CropType.Strawberry, 24, 3);
            AssertThreeHarvests(CropType.Apple, 48, 4);
            AssertThreeHarvests(CropType.Orange, 48, 4);
        }

        private static void AssertThreeHarvests(CropType type, int regrowthHours, int yieldPerHarvest)
        {
            var crop = new RegrowingCrop(Seed(type));
            crop.Water();
            crop.UpdateGrowth(crop.Definition.Stage1Duration);
            crop.Water();
            crop.UpdateGrowth(crop.Definition.Stage2Duration);
            for (int harvest = 1; harvest <= 3; harvest++)
            {
                Assert.AreEqual(yieldPerHarvest, crop.Yield);
                Assert.IsTrue(crop.Harvest());
                Assert.IsFalse(crop.Harvest());
                Assert.AreEqual(harvest, crop.HarvestCount);
                if (harvest == 3) break;
                Assert.AreEqual(CropState.Regrowing, crop.State);
                Assert.AreEqual(0, crop.Waterings);
                Assert.AreEqual(regrowthHours, crop.HoursLeft);
                Assert.IsTrue(crop.Water());
                crop.UpdateGrowth(regrowthHours);
            }
            Assert.AreEqual(CropState.Residue, crop.State);
            Assert.IsFalse(crop.Water());
            crop.UpdateGrowth(regrowthHours);
            Assert.IsFalse(crop.Harvest());
        }
    }
}
