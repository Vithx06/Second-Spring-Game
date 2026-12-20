using UnityEngine;

namespace SecondSpring.UnityGame
{
    public sealed class AnimalPenView : BuildingView
    {
        [SerializeField] private string _title = "Khu chăn nuôi";
        protected override string Title => _title;

        protected override void DrawContent(Rect area)
        {
            FarmGuiTheme.Message(area, "Đang phát triển");
        }
    }
}
