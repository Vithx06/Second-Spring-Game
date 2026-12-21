using UnityEngine;

namespace SecondSpring.UnityGame
{
    public sealed class WorkshopView : BuildingView
    {
        protected override string Title => "Xưởng chế biến";

        private static readonly string[] WorkshopHelp =
        {
            "Khu vực xưởng chế biến đang được phát triển để mở rộng quy trình xử lý nông sản và sản phẩm chăn nuôi.",
            "Hiện tại các sản phẩm thu hoạch được lưu tại Nhà kho và có thể bán trực tiếp hoặc giao đơn hàng ở Chợ."
        };
        protected override string[] HelpItems => WorkshopHelp;

        protected override void DrawContent(Rect area)
        {
            FarmGuiTheme.Message(area, "Đang phát triển");
        }
    }
}
