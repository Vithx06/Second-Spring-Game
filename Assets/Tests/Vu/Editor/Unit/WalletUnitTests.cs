using System;
using System.Collections.Generic;
using NUnit.Framework;
using SecondSpring.Domain.Wallet;

namespace SecondSpring.Tests.Vu.Unit
{
    [Category("Vu"), Category("Unit")]
    public sealed class WalletUnitTests
    {
        [Test]
        public void SpendingLastCoinIsAllowedButOverdraftAndNegativeCostsAreRejected()
        {
            var wallet = new Wallet(100);
            var changes = new List<int>();
            wallet.BalanceChanged += changes.Add;
            Assert.IsFalse(wallet.TrySpend(-1));
            Assert.IsFalse(wallet.TrySpend(101));
            Assert.IsTrue(wallet.TrySpend(100));
            Assert.AreEqual(0, wallet.Balance);
            CollectionAssert.AreEqual(new[] { 0 }, changes);
        }

        [Test]
        public void IncomeCannotOverflowOrReduceBalance()
        {
            var wallet = new Wallet(int.MaxValue - 1);
            int events = 0;
            wallet.BalanceChanged += amount => events++;
            Assert.IsFalse(wallet.TryEarn(2));
            Assert.IsFalse(wallet.TryEarn(-1));
            Assert.IsTrue(wallet.TryEarn(1));
            Assert.AreEqual(int.MaxValue, wallet.Balance);
            Assert.AreEqual(1, events);
        }

        [Test]
        public void RestoringBalanceIsSilentAndRejectsNegativeValues()
        {
            var wallet = new Wallet(100);
            wallet.BalanceChanged += amount => Assert.Fail("Tải ví không được phát sự kiện giao dịch.");
            wallet.RestoreState(200);
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.RestoreState(-1));
            Assert.AreEqual(200, wallet.CaptureState());
        }
    }
}
