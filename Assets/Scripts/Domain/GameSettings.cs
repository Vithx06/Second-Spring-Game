using System;

namespace SecondSpring.Domain
{
    // Một bộ thông số bất biến cho cả phiên, kể cả khi khôi phục từ tệp.
    public sealed class GameSettings
    {
        public int StartingMoney { get; }
        public int MoneyGoal { get; }
        public int LastPlayableDay { get; }
        public double RealSecondsPerDay { get; }
        public int StartHour { get; }

        public GameSettings(int startingMoney, int moneyGoal, int lastPlayableDay,
            double realSecondsPerDay, int startHour)
        {
            if (startingMoney < 0) throw new ArgumentOutOfRangeException(nameof(startingMoney));
            if (moneyGoal <= startingMoney)
                throw new ArgumentException("Mục tiêu phải lớn hơn vốn ban đầu.", nameof(moneyGoal));
            if (lastPlayableDay < 1 || lastPlayableDay == int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(lastPlayableDay));
            if (!(realSecondsPerDay > 0) || double.IsInfinity(realSecondsPerDay))
                throw new ArgumentOutOfRangeException(nameof(realSecondsPerDay));
            if (startHour < 0 || startHour >= 24) throw new ArgumentOutOfRangeException(nameof(startHour));

            StartingMoney = startingMoney;
            MoneyGoal = moneyGoal;
            LastPlayableDay = lastPlayableDay;
            RealSecondsPerDay = realSecondsPerDay;
            StartHour = startHour;
        }
    }
}
