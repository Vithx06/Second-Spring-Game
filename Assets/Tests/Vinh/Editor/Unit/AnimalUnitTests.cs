using NUnit.Framework;
using SecondSpring.Domain.Animals;

namespace SecondSpring.Tests.Vinh.Unit
{
    [Category("Vinh"), Category("Unit")]
    public sealed class AnimalUnitTests
    {
        [Test]
        public void ChickenOnlyLaysEggsAfterThreeFedDays()
        {
            var chicken = new PeriodicProductAnimal(1, AnimalDefinition.Get(AnimalType.Chicken));
            chicken.AdvanceOneDay(false);
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(0, chicken.AdvanceOneDay(true));

            Assert.AreEqual(4, chicken.Age);
            Assert.AreEqual(3, chicken.GrowthProgress);
            Assert.IsTrue(chicken.IsAdult());
            Assert.AreEqual(1, chicken.AdvanceOneDay(true));
        }

        [Test]
        public void CowKeepsMilkProgressThroughMissedMealAndRestore()
        {
            var cow = new PeriodicProductAnimal(1, AnimalDefinition.Get(AnimalType.Cow));
            for (int i = 0; i < 8; i++) Assert.AreEqual(0, cow.AdvanceOneDay(true));
            Assert.AreEqual(1, cow.ProductionProgress);
            Assert.AreEqual(0, cow.AdvanceOneDay(false));

            var restored = new PeriodicProductAnimal(1, cow.Definition);
            restored.RestoreState(cow.CaptureState());
            Assert.AreEqual(2, restored.AdvanceOneDay(true));
            Assert.AreEqual(0, restored.ProductionProgress);
        }

        [Test]
        public void PigOnlyYieldsMeatBetweenMaturityAndDeath()
        {
            var pig = new HarvestOnlyAnimal(1, AnimalDefinition.Get(AnimalType.Pig));
            for (int i = 0; i < 4; i++) pig.AdvanceOneDay(true);
            Assert.AreEqual(0, pig.GetHarvestYield());
            Assert.AreEqual(0, pig.AdvanceOneDay(true));
            Assert.AreEqual(6, pig.GetHarvestYield());

            for (int i = 5; i < 20; i++) pig.AdvanceOneDay(false);
            Assert.IsTrue(pig.IsDead());
            Assert.AreEqual(0, pig.GetHarvestYield());
        }

        [Test]
        public void DuckPenRoundsFeedUpAndAllowsOneMealFromNine()
        {
            var pen = new AnimalPenRegistry().GetPen(AnimalType.Duck);
            for (int id = 1; id <= 6; id++)
            {
                var duck = new PeriodicProductAnimal(id, pen.Definition);
                Assert.IsTrue(pen.AddAnimals(new[] { duck }));
                Assert.AreEqual(id <= 5 ? 1 : 2, pen.GetFeedRequired());
            }
            Assert.IsFalse(pen.CanFeed(1, 8));
            Assert.IsTrue(pen.CanFeed(1, 9));
            Assert.IsTrue(pen.Feed(1));
            Assert.IsFalse(pen.CanFeed(1, 10));
            Assert.IsFalse(pen.Feed(1));
        }
    }
}
