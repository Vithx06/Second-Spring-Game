using UnityEngine;

namespace SecondSpring.UnityGame
{
    public sealed class WorkshopView : BuildingView
    {
        protected override string Title => "Xưởng chế biến";

        protected override void DrawContent(Rect area)
        {
            FarmGuiTheme.Message(area, "Đang phát triển");
        }
    }
}
