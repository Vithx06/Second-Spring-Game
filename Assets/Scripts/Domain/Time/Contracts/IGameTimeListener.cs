namespace SecondSpring.Domain.Time
{
    public interface IGameTimeListener
    {
        // Báo số giờ đã trôi qua trong game, kể cả phần lẻ.
        void OnTimeElapsed(float elapsedGameHours);

        // Báo từng mốc giờ đã đi qua.
        void OnHourChanged(int day, int hour);

        // Báo ngày mới trước khi báo mốc 0 giờ.
        void OnDayChanged(int day);
    }
}
