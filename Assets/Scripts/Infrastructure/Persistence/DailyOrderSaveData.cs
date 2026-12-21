using System;

namespace SecondSpring.Infrastructure.Persistence
{
    [Serializable]
    public sealed class DailyOrderSaveData
    {
        public int Day;
        public string Item;
        public int Reward;
        public bool Completed;
    }
}
