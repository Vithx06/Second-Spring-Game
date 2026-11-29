using System;

[Serializable]
public sealed class GameClockSaveData
{
    public int CurrentDay;
    public int CurrentHour;
    // Game seconds elapsed within CurrentHour, including its fractional part.
    public double ElapsedSeconds;
    public int SpeedMultiplier;
}
