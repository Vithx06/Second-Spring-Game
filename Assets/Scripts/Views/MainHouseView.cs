using UnityEngine;

namespace SecondSpring.UnityGame
{
    public sealed class MainHouseView : BuildingView
    {
        protected override string Title => "Nhà chính";

        protected override void DrawContent(Rect area)
        {
            FarmGuiTheme.Message(area, "Đang phát triển");
        }
    }
}
