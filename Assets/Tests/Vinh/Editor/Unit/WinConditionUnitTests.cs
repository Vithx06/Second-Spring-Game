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
            using var rules = new WinConditionManager(new GameClock(), wallet);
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
            using var rules = new WinConditionManager(new GameClock(), wallet);
            rules.OnDayChanged(365);
            Assert.AreEqual(GameStatus.Playing, rules.Status);
            rules.OnDayChanged(366);
            Assert.IsTrue(wallet.TryEarn(100000 - wallet.Balance));
            Assert.AreEqual(GameStatus.Lost, rules.Status);
        }
    }
}
