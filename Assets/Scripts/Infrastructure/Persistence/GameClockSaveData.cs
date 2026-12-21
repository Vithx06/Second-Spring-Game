using System;

namespace SecondSpring.Infrastructure.Persistence
{
    [Serializable]
    public sealed class GameClockSaveData
    {
        public int CurrentDay;
        public int CurrentHour;

        // Số giây trong game tính từ đầu giờ hiện tại, kể cả phần lẻ.
        public double ElapsedSeconds;

        public int SpeedMultiplier;
    }
}
