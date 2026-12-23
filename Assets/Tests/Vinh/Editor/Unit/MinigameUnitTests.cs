using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Minigames;

namespace SecondSpring.Tests.Vinh.Unit
{
    [Category("Vinh"), Category("Unit")]
    public sealed class MinigameUnitTests
    {
        private static MinigameInput Point(int index, int size, bool click = false) =>
            new MinigameInput(index % size + 0.5, index / size + 0.5, click, boardSize: size);

        [Test]
        public void OnlyFeedAndFertilizerAreEligibleForTheirRespectiveGames()
        {
            foreach (ItemType item in Enum.GetValues(typeof(ItemType)))
            {
                bool feed = item == ItemType.PoultryFeed || item == ItemType.LivestockFeed || item == ItemType.FishFeed;
                bool fertilizer = item == ItemType.FertilizerYield || item == ItemType.FertilizerSpeed;
                Assert.AreEqual(feed, GrassCuttingMinigame.CanReward(item), item.ToString());
                Assert.AreEqual(fertilizer, WhackAMoleMinigame.CanReward(item), item.ToString());
            }
        }

        [Test]
        public void WinningGrassCuttingAwardsThreeFeedItems()
        {
            var game = new GrassCuttingMinigame(new Random(7));
            game.StartGame();
            for (int i = 0; i < 100 && game.IsRunning; i++)
                if (!game.IsRock(i)) game.Step(0, Point(i, 10));
            Assert.AreEqual(MinigameStatus.Won, game.Status);
            Assert.IsTrue(GrassCuttingMinigame.CanReward(game.Result.RewardItem.Value));
            Assert.AreEqual(3, game.Result.RewardQuantity);
        }

        [Test]
        public void GrassBoardHasTenRocksAndOnePenaltyPerContact()
        {
            var game = new GrassCuttingMinigame(new Random(3));
            game.StartGame();
            var rocks = Enumerable.Range(0, 100).Where(game.IsRock).ToArray();
            Assert.AreEqual(10, rocks.Length);
            var rock = Point(rocks[0], 10);
            var contacts = new List<int>();
            game.RockTouched += contacts.Add;
            game.Step(0, rock);
            game.Step(0, rock);
            Assert.AreEqual(2, game.Lives);
            game.Step(0, new MinigameInput(-1, -1, false));
            game.Step(0, rock);
            game.Step(0, Point(rocks[1], 10));
            Assert.AreEqual(MinigameStatus.Lost, game.Status);
            Assert.AreEqual(0, game.Lives);
            CollectionAssert.AreEqual(new[] { rocks[0], rocks[0], rocks[1] }, contacts);
        }

        [Test]
        public void FastSweepIncludesEveryCrossedCellEvenFromOutside()
        {
            var game = new GrassCuttingMinigame(new Random(29));
            game.StartGame();
            var contacts = new List<int>();
            game.RockTouched += contacts.Add;
            int row = Enumerable.Range(0, 10).First(y => Enumerable.Range(y * 10, 10).Count(game.IsRock) == 1);
            int rock = Enumerable.Range(row * 10, 10).Single(game.IsRock);
            int rocks = Enumerable.Range(row * 10, 10).Count(game.IsRock);
            game.Step(0, new MinigameInput(11, row + 0.5, false, (-1, row + 0.5)));
            Assert.AreEqual(10 - rocks, game.Score);
            Assert.AreEqual(3 - rocks, game.Lives);
            game.Step(0, new MinigameInput(-1, row + 0.5, false, (11, row + 0.5)));
            Assert.AreEqual(10 - rocks, game.Score);
            Assert.AreEqual(3 - 2 * rocks, game.Lives);
            CollectionAssert.AreEqual(new[] { rock, rock }, contacts);
        }

        [Test]
        public void MoleDisappearsAtHalfSecondAndEmptyClicksAreFree()
        {
            var game = new WhackAMoleMinigame(new Random(1));
            game.StartGame();
            int first = game.Target;
            game.Step(0.25, Point((first + 1) % 9, 3, true));
            Assert.AreEqual(3, game.Lives);
            game.Step(0.25, Point(first, 3, true));
            Assert.AreEqual(2, game.Lives);
            Assert.AreEqual(-1, game.Target);
            Assert.AreEqual(0, game.Score);
            game.Step(0.5);
            var hit = Point(game.Target, 3, true);
            game.Step(0, hit);
            game.Step(0, hit);
            game.Step(0.5);
            Assert.AreEqual(1, game.Score);
            Assert.AreEqual(2, game.Lives);
        }

        [Test]
        public void MoleFeedbackIdentifiesTheClickedCellAndIgnoresHoverAndOutsideClicks()
        {
            var game = new WhackAMoleMinigame(new Random(11));
            var events = new List<(int, WhackAMoleMinigame.Outcome)>();
            game.CellResolved += (cell, outcome) => events.Add((cell, outcome));
            game.StartGame();
            int target = game.Target;
            int empty = (target + 1) % 9;
            game.Step(0, Point(target, 3));
            game.Step(0, new MinigameInput(-1, 0, true, boardSize: 3));
            game.Step(0, Point(empty, 3, true));
            game.Step(0, Point(target, 3, true));
            game.Step(0, Point(target, 3, true));

            CollectionAssert.AreEqual(new[]
            {
                (empty, WhackAMoleMinigame.Outcome.Miss),
                (target, WhackAMoleMinigame.Outcome.Hit),
                (target, WhackAMoleMinigame.Outcome.Miss)
            }, events);
            Assert.AreEqual(1, game.Score);
            Assert.AreEqual(3, game.Lives);
        }

        [Test]
        public void EscapesIdentifyTheOldCellEvenOnTheLastLife()
        {
            var game = new WhackAMoleMinigame(new Random(17));
            var events = new List<(int, WhackAMoleMinigame.Outcome)>();
            game.CellResolved += (cell, outcome) => events.Add((cell, outcome));
            game.StartGame();
            for (int i = 0; i < 3; i++)
            {
                int target = game.Target;
                game.Tick(.5f);
                Assert.AreEqual((target, WhackAMoleMinigame.Outcome.Escaped), events[i]);
                game.Tick(.5f);
            }
            game.Step(0, Point(0, 3, true));
            Assert.AreEqual(3, events.Count);
            Assert.AreEqual(MinigameStatus.Lost, game.Status);
        }

        [Test]
        public void StartGameDoesNotResetAnExistingRound()
        {
            Minigame game = new WhackAMoleMinigame(new Random(2));
            Assert.AreEqual(MinigameStatus.Ready, game.Status);
            game.StartGame();
            game.Tick(.5f);
            game.StartGame();
            Assert.AreEqual(2, game.Lives);
            Assert.AreEqual(29.5f, game.RemainingSeconds);
            game.Tick(3);
            Assert.AreEqual(MinigameStatus.Lost, game.Result.Status);
            Assert.IsNull(game.Result.RewardItem);
            game.StartGame();
            Assert.AreEqual(MinigameStatus.Lost, game.Status);
        }
    }
}
