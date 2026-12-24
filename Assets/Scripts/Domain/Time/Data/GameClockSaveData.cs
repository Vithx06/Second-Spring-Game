using System;

namespace SecondSpring.Domain.Time
{
    [Serializable]
    public sealed class GameClockSaveData
    {
        public int CurrentDay;
        public int CurrentHour;

        // Số giây trong game tính từ đầu giờ hiện tại, kể cả phần lẻ.
        public double ElapsedSeconds;

        public int SpeedMultiplier;

        public static GameClockSaveData Capture(GameClock clock) => new GameClockSaveData
        {
            CurrentDay = clock.Day,
            CurrentHour = clock.Hour,
            ElapsedSeconds = clock.ElapsedSeconds,
            SpeedMultiplier = clock.SpeedMultiplier
        };

        public GameClock Restore(GameSettings settings) =>
            GameClock.FromState(settings, CurrentDay, CurrentHour, ElapsedSeconds, SpeedMultiplier);
    }
}
