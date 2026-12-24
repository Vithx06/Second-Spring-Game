using SecondSpring.Domain.Wallet;
using NUnit.Framework;
using SecondSpring.Application.Services;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Time;

namespace SecondSpring.Tests.Vinh.Unit
{
    [Category("Vinh"), Category("Unit")]
    public sealed class WinConditionUnitTests
    {
        [Test]
        public void OnlyCurrentBalanceCountsAndVictoryIsFinal()
        {
            var wallet = new Wallet(0);
            using var rules = new WinConditionManager(new GameClock(TestSettings.Standard), wallet);
            int events = 0;
            rules.Finished += () => events++;
            Assert.IsTrue(wallet.TryEarn(60000));
            Assert.IsTrue(wallet.TrySpend(10000));
            Assert.AreEqual(GameStatus.Playing, rules.Status);
            Assert.AreEqual(.5f, rules.GetMoneyProgress());
            Assert.IsTrue(wallet.TryEarn(100000 - wallet.Balance));
            rules.OnDayChanged(366);
            Assert.AreEqual(GameStatus.Won, rules.Status);
            Assert.AreEqual(1, events);
        }

        [Test]
        public void Day365IsPlayableButLateMoneyCannotReverseLoss()
        {
            var wallet = new Wallet(0);
            var clock = new GameClock(TestSettings.Standard);
            using var rules = new WinConditionManager(clock, wallet);

            clock.Advance(364 * TestSettings.Standard.RealSecondsPerDay);
            Assert.AreEqual(365, clock.Day);
            Assert.AreEqual(GameStatus.Playing, rules.Status);
            Assert.AreEqual(1, rules.GetRemainingDays());

            clock.Advance(TestSettings.Standard.RealSecondsPerDay);
            Assert.AreEqual(366, clock.Day);
            Assert.AreEqual(0, clock.Hour);
            Assert.IsTrue(clock.IsStopped);
            Assert.AreEqual(0, rules.GetRemainingDays());
            Assert.AreEqual(GameStatus.Lost, rules.Status);
            Assert.IsTrue(wallet.TryEarn(100000 - wallet.Balance));
            Assert.AreEqual(GameStatus.Lost, rules.Status);
        }
    }
}
