using SecondSpring.Domain;

namespace SecondSpring.Tests
{
    // Mốc cố định cho các ca kiểm thử, độc lập với cấu hình đang dùng để chơi thử.
    internal static class TestSettings
    {
        internal static readonly GameSettings Standard = new GameSettings(
            startingMoney: 100, moneyGoal: 100000, lastPlayableDay: 365, realSecondsPerDay: 300, startHour: 7);
    }
}
