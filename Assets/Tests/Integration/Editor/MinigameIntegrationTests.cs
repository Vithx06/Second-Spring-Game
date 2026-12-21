using System;
using System.Linq;
using NUnit.Framework;
using SecondSpring.Domain.Minigames;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure;
using SecondSpring.Infrastructure.Persistence;
using SecondSpring.UnityGame;

namespace SecondSpring.Tests
{
    public sealed class MinigameIntegrationTests
    {
        private GameClock _clock;
        private AnimalStore _store;
        private MinigameController _games;
        private const double Hour = GameClock.RealSecondsPerDay / 24;

        // Cố định vị trí đá ở hàng cuối và phần thưởng cắt cỏ là thức ăn cá.
        private sealed class LastChoiceRandom : Random
        {
            public override int Next(int maxValue) => maxValue - 1;
        }

        [SetUp]
        public void SetUp()
        {
            _clock = new GameClock();
            _store = new AnimalStore();
            _games = new MinigameController(_clock, _store, new Random(42));
        }

        [TearDown]
        public void TearDown() => _games.Dispose();

        private void BeginMoles()
        {
            _clock.Advance(11 * Hour);
            Assert.IsTrue(_games.AcceptInvitation());
        }

        private static MinigameInput Point(int index, int size, bool click = false) =>
            new MinigameInput(index % size + 0.5, index / size + 0.5, click);

        private void WinMoles()
        {
            var game = (WhackAMoleMinigame)_games.Manager.ActiveMinigame;
            for (int i = 0; i < 20; i++)
            {
                if (i > 0) _games.Step(1, -1, -1, false);
                int target = game.Target;
                _games.Step(0, (target % 3 + 0.5) / 3, (target / 3 + 0.5) / 3, true);
            }
            Assert.AreEqual(MinigameStatus.Won, game.Status);
        }

        [Test]
        public void OnlyScheduledInvitationsCanStartAndTheyExpireAfterOneHour()
        {
            var manager = _games.Manager;
            Assert.IsFalse(_games.AcceptInvitation());
            _clock.Advance(11 * Hour);
            Assert.AreEqual(MinigameType.WhackAMole, manager.CurrentInvitation);
            Assert.IsFalse(manager.StartSelected(MinigameType.GrassCutting));
            _clock.Advance(Hour);
            Assert.IsNull(manager.CurrentInvitation);
            _clock.Advance(11 * Hour);
            Assert.AreEqual(MinigameType.GrassCutting, manager.CurrentInvitation);
            manager.DeclineInvitation();
            manager.OnHourChanged(2, 6);
            Assert.IsFalse(_games.AcceptInvitation());
        }

        [Test]
        public void ActiveRoundSkipsOtherInvitationsAndCannotBeSaved()
        {
            BeginMoles();
            Assert.IsFalse(_games.AcceptInvitation());
            Assert.Throws<InvalidOperationException>(() => _games.CaptureState());
            _clock.Advance(12 * Hour);
            Assert.IsNull(_games.Manager.CurrentInvitation);
            var game = _games.Manager.ActiveMinigame;
            _games.Manager.CancelActiveGame();
            Assert.AreEqual(MinigameStatus.Cancelled, game.Status);
            Assert.IsNull(_games.Manager.LastResult);
            Assert.IsFalse(_games.AcceptInvitation());
            Assert.AreEqual(0, _games.Manager.PendingRewards.Count);
        }

        [Test]
        public void ThirtyRealSecondsAreIndependentOfFarmSpeed()
        {
            foreach (int speed in new[] { 1, 2, 5 })
            {
                var clock = new GameClock();
                using var games = new MinigameController(clock, _store);
                clock.Advance(23 * Hour);
                Assert.IsTrue(games.AcceptInvitation());
                clock.SetSpeed(speed);
                clock.Advance(29.75);
                games.Step(29.75, -1, -1, false);
                Assert.AreEqual(0.25, games.Manager.ActiveMinigame.Remaining);
                Assert.AreEqual(6 + (int)(29.75 * speed / Hour), clock.Hour);
                games.Step(0.25, 0.5, 0.5, false);
                Assert.AreEqual(MinigameStatus.Lost, games.Manager.LastResult.Status);
                Assert.AreEqual(0, games.Manager.LastResult.Score);
                Assert.AreEqual(0, games.Manager.PendingRewards.Count);
            }
        }

        [Test]
        public void GrassBoardHasTenRocksAndOnePenaltyPerContact()
        {
            var game = new GrassCuttingMinigame(new Random(3));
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
        public void CornerCrossingOnlyTouchesDiagonalCells()
        {
            var game = new GrassCuttingMinigame(new Random(23));
            game.Step(0, new MinigameInput(2.5, 2.5, false, (0.5, 0.5)));
            Assert.AreEqual(3, game.Score + 3 - game.Lives);
            Assert.IsFalse(game.IsCut(1));
            Assert.IsFalse(game.IsCut(10));
        }

        [Test]
        public void GrassWinAwardsThreeUnitsOfOneFeedOnlyOnce()
        {
            _clock.Advance(23 * Hour);
            Assert.IsTrue(_games.AcceptInvitation());
            var manager = _games.Manager;
            var game = (GrassCuttingMinigame)manager.ActiveMinigame;
            foreach (int cell in Enumerable.Range(0, 100).Where(i => !game.IsRock(i)).Take(72))
                manager.Step(0.01, Point(cell, 10));

            Assert.AreEqual(72, game.Score);
            Assert.AreEqual(MinigameStatus.Won, game.Status);
            Assert.IsNull(manager.ActiveMinigame);
            manager.Step(1);
            var reward = manager.PendingRewards.Single();
            Assert.IsTrue(reward.Key == MinigameReward.PoultryFeed || reward.Key == MinigameReward.LivestockFeed
                || reward.Key == MinigameReward.FishFeed);
            Assert.AreEqual(3, reward.Value);
            Assert.AreEqual(3, _games.ClaimAll());
            Assert.AreEqual(0, _games.ClaimAll());
            Assert.AreEqual(3, _store.Count(reward.Key.ToString()));
        }

        [Test]
        public void MoleDisappearsAtHalfSecondAndEmptyClicksAreFree()
        {
            var game = new WhackAMoleMinigame(new Random(1));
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
        public void SlowFrameCountsMissesWithoutTakingMoneyOrGivingRewards()
        {
            BeginMoles();
            _games.Step(4, double.NegativeInfinity, double.NegativeInfinity, false);
            Assert.AreEqual(MinigameStatus.Lost, _games.Manager.LastResult.Status);
            Assert.AreEqual(0, _games.Manager.LastResult.RewardQuantity);
            Assert.AreEqual(0, _games.Manager.PendingRewards.Count);
            Assert.AreEqual(1000, _store.Balance);
        }

        [Test]
        public void TwentiethHitDepositsFertilizerImmediately()
        {
            BeginMoles();
            WinMoles();
            var result = _games.Manager.LastResult;
            Assert.AreEqual(20, result.Score);
            Assert.IsTrue(result.RewardItem == MinigameReward.FertilizerYield
                || result.RewardItem == MinigameReward.FertilizerSpeed);
            string key = result.RewardItem.Value.ToString();
            _games.Step(1, 0, 0, false);
            Assert.AreEqual(3, _store.Count(key));
            Assert.IsFalse(_store.SellProduct(key, 1, 5));
            Assert.AreEqual(0, _games.ClaimAll());
        }

        [Test]
        public void FullWarehouseKeepsUnclaimedFertilizerAcrossReload()
        {
            _store.ReceiveReward(MinigameReward.FertilizerYield, 49);
            _store.ReceiveReward(MinigameReward.FertilizerSpeed, 49);
            BeginMoles();
            WinMoles();
            var item = _games.Manager.LastResult.RewardItem.Value;
            Assert.AreEqual(50, _store.Count(item.ToString()));
            var saved = _games.CaptureState();
            Assert.AreEqual(2, saved.PendingRewards.Single().Quantity);
            Assert.IsTrue(_games.TryRestoreState(saved));
            Assert.AreEqual(0, _games.ClaimAll());
            Assert.AreEqual(2, _games.Manager.PendingRewards[item]);
            Assert.IsNull(_games.Manager.LastResult);
        }

        [Test]
        public void FishFeedCanBeClaimedInPartsWithoutDuplicatingItems()
        {
            _clock.Advance(23 * Hour);
            var saved = _games.CaptureState();
            saved.PendingRewards = new[]
            {
                new MinigameSaveData.RewardEntry { Item = MinigameReward.FishFeed, Quantity = 3 }
            };
            Assert.IsTrue(_games.TryRestoreState(saved));
            Assert.IsTrue(_store.BuyFeed("FishFeed", 49, 5));
            Assert.AreEqual(1, _games.ClaimAll());
            var remainder = _games.CaptureState();
            Assert.IsTrue(_games.TryRestoreState(remainder));
            Assert.AreEqual(2, _games.Manager.PendingRewards[MinigameReward.FishFeed]);
            Assert.IsTrue(_store.TryConsumeFeed(SecondSpring.Domain.Animals.AnimalCategory.Fish, 2));
            Assert.AreEqual(2, _games.ClaimAll());
            Assert.IsTrue(_games.TryRestoreState(_games.CaptureState()));
            Assert.AreEqual(0, _games.ClaimAll());
            Assert.AreEqual(50, _store.Count("FishFeed"));
        }

        [Test]
        public void ReloadPreservesInvitationButDoesNotReissueDeclinedOne()
        {
            _clock.Advance(11 * Hour);
            var invited = _games.CaptureState();
            _games.Manager.DeclineInvitation();
            var declined = _games.CaptureState();
            Assert.IsTrue(_games.TryRestoreState(invited));
            Assert.IsTrue(_games.AcceptInvitation());
            Assert.IsFalse(_games.TryRestoreState(declined));
            _games.Manager.CancelActiveGame();
            Assert.IsTrue(_games.TryRestoreState(declined));
            _games.Manager.OnHourChanged(1, 18);
            Assert.IsNull(_games.Manager.CurrentInvitation);
            _clock.Advance(Hour);
            Assert.IsFalse(_games.TryRestoreState(invited));
        }

        [Test]
        public void InvalidSaveLeavesTheOriginalInvitationUntouched()
        {
            _clock.Advance(11 * Hour);
            var data = _games.CaptureState();
            data.Invitation = MinigameType.GrassCutting;
            Assert.IsFalse(_games.TryRestoreState(data));
            data.HasInvitation = false;
            var reward = new MinigameSaveData.RewardEntry { Item = MinigameReward.FishFeed, Quantity = 1 };
            data.PendingRewards = new[] { reward, reward };
            Assert.IsFalse(_games.TryRestoreState(data));
            Assert.AreEqual(MinigameType.WhackAMole, _games.Manager.CurrentInvitation);
            Assert.AreEqual(0, _games.Manager.PendingRewards.Count);
        }

        [Test]
        public void TwoGrassWinsAccumulateWithoutLosingThePartialReward()
        {
            using var games = new MinigameController(_clock, _store, new LastChoiceRandom());
            Assert.IsTrue(_store.BuyFeed("FishFeed", 49, 5));
            for (int round = 0; round < 2; round++)
            {
                _clock.Advance((round == 0 ? 23 : 24) * Hour);
                Assert.IsTrue(games.AcceptInvitation());

                // Đi zíc zắc qua từng hàng. Lượt phải kết thúc ngay ở ô thứ 72.
                for (int row = 0; row < 8; row++)
                {
                    double start = row % 2 == 0 ? 0.05 : 0.95;
                    double y = (row + 0.5) / 10;
                    games.Step(0.1, start, y, false);
                    games.Step(0.1, 1 - start, y, false);
                }
                Assert.AreEqual(72, games.Manager.LastResult.Score);
                Assert.AreEqual(50, _store.Count("FishFeed"));
                Assert.AreEqual(2 + round * 3, games.Manager.PendingRewards[MinigameReward.FishFeed]);
            }

            var saved = games.CaptureState();
            using var restored = new MinigameController(_clock, _store);
            Assert.IsTrue(restored.TryRestoreState(saved));
            Assert.IsTrue(_store.TryConsumeFeed(SecondSpring.Domain.Animals.AnimalCategory.Fish, 5));
            Assert.AreEqual(5, restored.ClaimAll());
            Assert.AreEqual(0, restored.ClaimAll());
            Assert.AreEqual(50, _store.Count("FishFeed"));
        }

        [Test]
        public void WinningTheFarmCancelsAnActiveGameAndPreventsFutureInvitations()
        {
            BeginMoles();
            var game = _games.Manager.ActiveMinigame;
            _games.Manager.EndFarm();
            _clock.Advance(12 * Hour);
            Assert.AreEqual(MinigameStatus.Cancelled, game.Status);
            Assert.IsFalse(_games.AcceptInvitation());
            Assert.AreEqual(0, _games.Manager.PendingRewards.Count);
        }

        [Test]
        public void InvalidTimeDoesNotChangeTheRound()
        {
            var game = new WhackAMoleMinigame(new Random(5));
            int target = game.Target;
            foreach (double seconds in new[] { -1.0, double.NaN, double.PositiveInfinity })
                Assert.Throws<ArgumentOutOfRangeException>(() => game.Step(seconds));

            Assert.AreEqual(30, game.Remaining);
            Assert.AreEqual(3, game.Lives);
            Assert.AreEqual(target, game.Target);
        }

        [Test]
        public void FarmDeadlineCancelsTheRoundWithoutReward()
        {
            _clock.Advance(364 * 300 + 11 * Hour);
            Assert.IsTrue(_games.AcceptInvitation());
            var game = _games.Manager.ActiveMinigame;
            _clock.Advance(6 * Hour);
            Assert.AreEqual(MinigameStatus.Cancelled, game.Status);
            Assert.IsNull(_games.Manager.ActiveMinigame);
            Assert.IsFalse(_games.Manager.CanSave);
            Assert.AreEqual(0, _games.ClaimAll());
        }
    }
}
