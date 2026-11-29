public interface IGameTimeListener
{
    void OnTimeElapsed(float elapsedGameHours);
    void OnHourChanged(int day,int hour);
    void OnDayChanged(int day);
}
