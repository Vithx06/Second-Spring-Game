using UnityEngine;

namespace SecondSpring.UnityGame
{
    public sealed class WarehouseView : BuildingView
    {
        protected override string Title => "Nhà kho";

        protected override void DrawContent(Rect area)
        {
            FarmGuiTheme.Message(area, "Đang phát triển");
        }
    }
}
