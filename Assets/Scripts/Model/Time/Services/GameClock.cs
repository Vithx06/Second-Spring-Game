using System;
using System.Collections.Generic;

public sealed class GameClock
{
    public const double RealSecondsPerDay=300;
    public const double GameSecondsPerDay=86400;
    public const double GameHoursPerDay=24;
    private readonly List<IGameTimeListener> _listeners=new List<IGameTimeListener>();
    private double _secondsOfDay=7*3600;
    public int Day { get; private set; }=1;
    public int Hour => (int)(_secondsOfDay/3600);
    public int Minute => (int)(_secondsOfDay/60)%60;
    public double MinuteOfDay => _secondsOfDay/60;
    public int SpeedMultiplier { get; private set; }=1;
    public bool IsStopped { get; private set; }
    public bool SetSpeed(int multiplier)
    {
        if(multiplier!=1 && multiplier!=2 && multiplier!=5)return false;
        SpeedMultiplier=multiplier;
        return true;
    }
    public void Stop() { IsStopped=true; }
    public void Subscribe(IGameTimeListener listener)
    { if(listener==null)throw new ArgumentNullException(nameof(listener));if(!_listeners.Contains(listener))_listeners.Add(listener); }
    public void Unsubscribe(IGameTimeListener listener) { _listeners.Remove(listener); }
    public void Advance(double realSeconds)
    {
        if(double.IsNaN(realSeconds) || double.IsInfinity(realSeconds) || realSeconds<0)
            throw new ArgumentOutOfRangeException(nameof(realSeconds));
        if(IsStopped)return;
        double remaining=realSeconds*(GameSecondsPerDay/RealSecondsPerDay)*SpeedMultiplier;
        double available=(int.MaxValue-(double)Day)*GameSecondsPerDay+GameSecondsPerDay-_secondsOfDay;
        if(double.IsInfinity(remaining) || (remaining>0 && remaining>=available))
            throw new ArgumentOutOfRangeException(nameof(realSeconds));
        // Deliver every elapsed hour/day in order, including when one frame spans midnight.
        while(remaining>0 && !IsStopped)
        {
            double nextHour=(Hour+1)*3600;
            double step=Math.Min(remaining,nextHour-_secondsOfDay);
            bool boundary=step>=nextHour-_secondsOfDay;
            _secondsOfDay+=step;remaining-=step;
            // Models receive game hours; only the clock converts real seconds.
            foreach(var listener in _listeners.ToArray())
            {
                if(IsStopped)break;
                listener.OnTimeElapsed((float)(step/3600));
            }
            if(!boundary)continue;
            _secondsOfDay=nextHour;
            if(_secondsOfDay>=GameSecondsPerDay)
            {
                _secondsOfDay=0;Day++;
                foreach(var listener in _listeners.ToArray())
                {
                    if(IsStopped)break;
                    listener.OnDayChanged(Day);
                }
            }
            foreach(var listener in _listeners.ToArray())
            {
                if(IsStopped)break;
                listener.OnHourChanged(Day,Hour);
            }
        }
    }
    public GameClockSaveData CaptureState() => new GameClockSaveData {
        CurrentDay=Day,CurrentHour=Hour,ElapsedSeconds=_secondsOfDay-Hour*3600,
        SpeedMultiplier=SpeedMultiplier
    };
    public void RestoreState(GameClockSaveData data)
    {
        if(data==null || data.CurrentDay<1 || data.CurrentHour<0 || data.CurrentHour>23
            || double.IsNaN(data.ElapsedSeconds) || double.IsInfinity(data.ElapsedSeconds)
            || data.ElapsedSeconds<0 || data.ElapsedSeconds>=3600
            || (data.SpeedMultiplier!=1 && data.SpeedMultiplier!=2 && data.SpeedMultiplier!=5))
            throw new ArgumentException("Invalid clock state.");
        Day=data.CurrentDay;
        _secondsOfDay=data.CurrentHour*3600+data.ElapsedSeconds;
        SpeedMultiplier=data.SpeedMultiplier;
        IsStopped=false;
    }
    public static string FormatDuration(double gameHours)
    {
        if(double.IsNaN(gameHours) || double.IsInfinity(gameHours) || gameHours<0 || gameHours>long.MaxValue/60d)
            throw new ArgumentOutOfRangeException(nameof(gameHours));
        long total=(long)Math.Ceiling(gameHours*60);
        long days=total/1440,hours=total/60%24,minutes=total%60;
        string text=days>0 ? days+" ngày" : "";
        if(hours>0)text+=(text.Length>0 ? " " : "")+hours+" giờ";
        if(minutes>0 || text.Length==0)text+=(text.Length>0 ? " " : "")+minutes+" phút";
        return text;
    }
}
