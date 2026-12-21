using System;
using System.Linq;
using NUnit.Framework;
using SecondSpring.Domain.Minigames;

namespace SecondSpring.Tests.Vinh.Unit
{
    [Category("Vinh"), Category("Unit")]
    public sealed class MinigameUnitTests
    {
        private static MinigameInput Point(int index, int size, bool click = false) =>
            new MinigameInput(index % size + 0.5, index / size + 0.5, click, boardSize: size);

        [Test]
        public void GrassBoardHasTenRocksAndOnePenaltyPerContact()
        {
            var game = new GrassCuttingMinigame(new Random(3));
            game.StartGame();
            var rocks = Enumerable.Range(0, 100).Where(game.IsRock).ToArray();
            Assert.AreEqual(10, rocks.Length);
            var rock = Point(rocks[0], 10);
            game.Step(0, rock);
            game.Step(0, rock);
            Assert.AreEqual(2, game.Lives);
            game.Step(0, new MinigameInput(-1, -1, false));
            game.Step(0, rock);
            game.Step(0, Point(rocks[1], 10));
            Assert.AreEqual(MinigameStatus.Lost, game.Status);
            Assert.AreEqual(0, game.Lives);
        }

        [Test]
        public void FastSweepIncludesEveryCrossedCellEvenFromOutside()
        {
            var game = new GrassCuttingMinigame(new Random(29));
            game.StartGame();
            int row = Enumerable.Range(0, 10).First(y => Enumerable.Range(y * 10, 10).Count(game.IsRock) <= 1);
            int rocks = Enumerable.Range(row * 10, 10).Count(game.IsRock);
            game.Step(0, new MinigameInput(11, row + 0.5, false, (-1, row + 0.5)));
            Assert.AreEqual(10 - rocks, game.Score);
            Assert.AreEqual(3 - rocks, game.Lives);
            game.Step(0, new MinigameInput(-1, row + 0.5, false, (11, row + 0.5)));
            Assert.AreEqual(10 - rocks, game.Score);
            Assert.AreEqual(3 - 2 * rocks, game.Lives);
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
