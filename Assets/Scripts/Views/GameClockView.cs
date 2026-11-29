using UnityEngine;

// Displays the shared clock; advancing time belongs to the controller.
[DisallowMultipleComponent]
public sealed class GameClockView : MonoBehaviour
{
    internal static readonly Rect InputArea=new Rect(12,12,300,52);
    private GameClock _clock;
    internal void Initialize(GameClock clock) { _clock=clock; }
    internal void Draw(FarmGui gui)
    {
        if(_clock==null)return;
        FarmGui.Board(new Rect(12,12,200,48));
        GUI.Label(new Rect(20,18,184,30),"Ngày "+_clock.Day+" · "+_clock.Hour.ToString("00")+":"+_clock.Minute.ToString("00"),gui.Text);
        GUI.Label(new Rect(220,20,80,31),"×"+_clock.SpeedMultiplier,gui.Text);
    }
}
