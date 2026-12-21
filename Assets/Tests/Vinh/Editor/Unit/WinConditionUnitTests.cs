using System;
using SecondSpring.Application.Interfaces;
using NUnit.Framework;
using SecondSpring.Application.Services;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Time;

namespace SecondSpring.Tests.Vinh.Unit
{
    [Category("Vinh"), Category("Unit")]
    public sealed class WinConditionUnitTests
    {
        // Chỉ phát số dư cho bộ xét thắng, không thực hiện giao dịch thật.
        private sealed class BalanceSource : IBalanceSource
        {
            public int Balance { get; private set; }
            public event Action<int> BalanceChanged;
            public void Notify(int amount)
            {
                Balance = amount;
                BalanceChanged?.Invoke(amount);
            }
        }

        [Test]
        public void OnlyCurrentBalanceCountsAndVictoryIsFinal()
        {
            var wallet = new BalanceSource();
            using var rules = new WinConditionManager(new GameClock(), wallet);
            int events = 0;
            rules.Finished += () => events++;
            wallet.Notify(60000);
            wallet.Notify(50000);
            Assert.AreEqual(GameStatus.Playing, rules.Status);
            Assert.AreEqual(.5f, rules.GetMoneyProgress());
            wallet.Notify(100000);
            rules.OnDayChanged(366);
            Assert.AreEqual(GameStatus.Won, rules.Status);
            Assert.AreEqual(1, events);
        }

        [Test]
        public void Day365IsPlayableButLateMoneyCannotReverseLoss()
        {
            var wallet = new BalanceSource();
            using var rules = new WinConditionManager(new GameClock(), wallet);
            rules.OnDayChanged(365);
            Assert.AreEqual(GameStatus.Playing, rules.Status);
            rules.OnDayChanged(366);
            wallet.Notify(100000);
            Assert.AreEqual(GameStatus.Lost, rules.Status);
        }
    }
}
