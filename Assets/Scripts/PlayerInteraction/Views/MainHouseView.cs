using SecondSpring.Application.Data;
using SecondSpring.Application.Services;
using UnityEngine;

namespace SecondSpring.UnityGame
{
    public sealed class MainHouseView : BuildingView
    {
        private MainHouseFacade _house;
        private FarmHud _hud;
        private System.Func<bool, SaveResult> _save;

        internal void Bind(MainHouseFacade house, FarmHud hud, System.Func<bool, SaveResult> save)
        {
            _house = house;
            _hud = hud;
            _save = save;
            var overview = house.GetOverview();
            _help = BuildHelp(overview.MoneyGoal, overview.MaxDay);
            _goalText = $"Đạt {overview.MoneyGoal:N0} $ trong {overview.MaxDay} ngày để hoàn thành mục tiêu.";
        }

        private enum Page { Overview, Save, Settings }
        private enum SettingsPage { Guide, About }
        private static readonly string[] Pages = { "Tổng quan", "Lưu tiến trình", "Cài đặt" };
        private static readonly string[] SettingsPages = { "Hướng dẫn", "Giới thiệu" };
        private static readonly (int Speed, string Label)[] TimeSpeeds =
        {
            (1, "×1"), (2, "×2"), (5, "×5")
        };
        private Page _page;
        private SettingsPage _settingsPage;
        private bool _confirmOverwrite;
        private string _notice;
        private (System.DateTime savedAt, int day, int balance)? _saveInfo;
        private float _noticeUntil;

        protected override string Title => "Nhà chính";

        private string _goalText;
        private string[] _help;
        private static string[] BuildHelp(int goal, int days) => new[]
        {
            "Xem cây trồng, vật nuôi, tổng số vật phẩm trong kho, số dư ví, mục tiêu và số ngày còn lại.",
            "Điều chỉnh tốc độ thời gian ×1, ×2, ×5; đồng hồ vẫn chạy khi mở nhà chính.",
            "Lưu tiến trình thủ công tại nhà chính (tiếp tục ván đã lưu từ màn hình bắt đầu).",
            $"Thắng ngay khi số dư hiện tại trong ví đạt tối thiểu {goal:N0} $ trong {days} ngày game.",
            $"Chưa đạt mục tiêu trước 00:00 ngày {days + 1} sẽ kết thúc thua và chặn mọi thao tác tiếp theo."
        };
        protected override string[] HelpItems => _help;

        protected override void DrawHeader(Rect area)
        {
            const float gap = 8;
            float width = (area.width - 2 * gap) / 3;
            for (int i = 0; i < Pages.Length; i++)
            {
                var rect = new Rect(area.x + i * (width + gap), area.y, width, area.height);
                if (FarmGuiTheme.ActionButton(rect, Pages[i], _page == (Page)i, fontSize: 15))
                {
                    _page = (Page)i;
                    if (_page == Page.Save) _saveInfo = _house.GetSaveInfo();
                    _confirmOverwrite = false;
                    _noticeUntil = 0;
                }
            }
        }

        protected override void DrawContent(Rect area)
        {
            switch (_page)
            {
                case Page.Overview: DrawOverview(area); break;
                case Page.Save: DrawSave(area); break;
                case Page.Settings: DrawSettings(area); break;
            }
        }

        private void DrawOverview(Rect area)
        {
            var overview = _house.GetOverview();
            const float gap = 12;
            float leftWidth = 262;
            var goal = new Rect(area.x, area.y, leftWidth, 177);
            var farm = new Rect(goal.xMax + gap, area.y, area.width - leftWidth - gap, 177);
            var time = new Rect(area.x, goal.yMax + gap, area.width, area.height - goal.height - gap);
            FarmGuiTheme.Surface(goal);
            FarmGuiTheme.Surface(farm);
            FarmGuiTheme.Surface(time);

            FarmGuiTheme.Label(new Rect(goal.x + 16, goal.y + 12, goal.width - 32, 26),
                "Mục tiêu khởi nghiệp", 16, true);
            FarmGuiTheme.Label(new Rect(goal.x + 16, goal.y + 47, goal.width - 32, 25),
                "Số dư hiện tại", 12, false, TextAnchor.MiddleLeft, true);
            FarmGuiTheme.Label(new Rect(goal.x + 16, goal.y + 73, goal.width - 32, 32),
                overview.Balance.ToString("N0") + " / " + overview.MoneyGoal.ToString("N0") + " $", 20, true);
            FarmGuiTheme.Fill(new Rect(goal.x + 16, goal.y + 118, goal.width - 32, 8),
                new Color32(227, 211, 188, 255), 4);
            FarmGuiTheme.Fill(new Rect(goal.x + 16, goal.y + 118,
                (goal.width - 32) * overview.MoneyProgress, 8), new Color32(156, 177, 107, 255), 4);
            FarmGuiTheme.Label(new Rect(goal.x + 16, goal.y + 137, goal.width - 32, 24),
                $"Còn lại: {overview.RemainingDays} / {overview.MaxDay} ngày", 12, false, TextAnchor.MiddleLeft, true);

            FarmGuiTheme.Label(new Rect(farm.x + 16, farm.y + 12, farm.width - 32, 26),
                "Nông trại của bạn", 16, true);
            var row = new Rect(farm.x + 16, farm.y + 40, farm.width - 32, 25);
            StatRow(row, "Ô đất có cây",
                $"{overview.PlantedCropCount} / {overview.TotalPlotCount}");
            row.y += row.height;
            StatRow(row, "Cây đã chín", overview.MatureCropCount.ToString());
            row.y += row.height;
            StatRow(row, "Tổng vật nuôi", overview.TotalAnimalCount.ToString());
            row.y += row.height;
            StatRow(row, "Đã trưởng thành", overview.AdultAnimalCount.ToString());
            row.y += row.height;
            StatRow(row, "Vật phẩm trong kho", overview.ItemCount.ToString("N0"));

            DrawTimeControls(time);
        }

        private void DrawTimeControls(Rect time)
        {
            FarmGuiTheme.Label(new Rect(time.x + 16, time.y + 12, 170, 25), "Thời gian", 16, true);
            FarmGuiTheme.Label(new Rect(time.x + 16, time.y + 42, 240, 25),
                _hud.TimeLabel, 15, true);
            FarmGuiTheme.Label(new Rect(time.x + 285, time.y + 12, 135, 23), "Tốc độ", 12, true);
            for (int i = 0; i < TimeSpeeds.Length; i++)
            {
                var option = TimeSpeeds[i];
                var button = new Rect(time.x + 285 + i * 68, time.y + 41, 58, 32);
                bool selected = _house.GetSpeedMultiplier() == option.Speed;
                if (!FarmGuiTheme.ActionButton(button, option.Label, selected)) continue;

                _house.SetSpeed(option.Speed);
            }
        }

        private static void StatRow(Rect row, string name, string value)
        {
            FarmGuiTheme.Label(new Rect(row.x, row.y, row.width - 70, row.height), name, 13);
            FarmGuiTheme.Label(new Rect(row.xMax - 70, row.y, 70, row.height), value,
                14, true, TextAnchor.MiddleRight);
        }

        private void DrawSave(Rect area)
        {
            var card = new Rect(area.center.x - 210, area.y + 24, 420, 258);
            FarmGuiTheme.Surface(card);
            FarmGuiTheme.Label(new Rect(card.x + 22, card.y + 20, card.width - 44, 28),
                "Lưu tiến trình nông trại", 18, true);
            bool exists = _house.HasSaveGame();
            string summary = !exists ? "Chưa có bản lưu" : "Không đọc được thông tin bản lưu";
            if (exists && _saveInfo.HasValue)
            {
                var info = _saveInfo.Value;
                summary = $"{info.savedAt.ToLocalTime():dd/MM/yyyy HH:mm} | Ngày {info.day} | {info.balance:N0} $";
            }
            string prompt = _confirmOverwrite
                ? "Ghi đè sẽ thay thế bản lưu trước đó."
                : "Lưu lại trạng thái nông trại hiện tại để tiếp tục lần sau.";
            FarmGuiTheme.Label(new Rect(card.x + 22, card.y + 57, card.width - 44, 45), prompt, 13);
            FarmGuiTheme.Label(new Rect(card.x + 22, card.y + 110, card.width - 44, 27),
                summary, 14, true);

            if (!_confirmOverwrite)
            {
                var saveButton = new Rect(card.center.x - 110, card.y + 160, 220, 42);
                if (FarmGuiTheme.ActionButton(saveButton, "Lưu tiến trình", fontSize: 14))
                {
                    if (exists) ConfirmOverwrite();
                    else Notify(_save(false));
                }
            }
            else
            {
                float width = (card.width - 54) / 2;
                var left = new Rect(card.x + 22, card.y + 160, width, 42);
                var right = new Rect(left.xMax + 10, left.y, width, 42);
                if (FarmGuiTheme.ActionButton(left, "Xác nhận ghi đè", fontSize: 14))
                    Notify(_save(true));
                else if (FarmGuiTheme.ActionButton(right, "Hủy", fontSize: 14))
                    _confirmOverwrite = false;
            }
            DrawNotice(new Rect(card.x + 22, card.y + 210, card.width - 44, 27));
        }

        private void DrawSettings(Rect area)
        {
            const float sidebarWidth = 136;
            for (int i = 0; i < SettingsPages.Length; i++)
            {
                if (FarmGuiTheme.ActionButton(new Rect(area.x, area.y + i * 45, sidebarWidth, 37),
                    SettingsPages[i], _settingsPage == (SettingsPage)i, fontSize: 13))
                {
                    _settingsPage = (SettingsPage)i;
                    _confirmOverwrite = false;
                    _noticeUntil = 0;
                }
            }

            var panel = new Rect(area.x + sidebarWidth + 12, area.y,
                area.width - sidebarWidth - 12, area.height);
            FarmGuiTheme.Surface(panel);
            switch (_settingsPage)
            {
                case SettingsPage.Guide: DrawGuide(panel); break;
                case SettingsPage.About: DrawAbout(panel); break;
            }
        }

        private void DrawGuide(Rect panel)
        {
            FarmGuiTheme.Label(new Rect(panel.x + 22, panel.y + 18, panel.width - 44, 28), "Hướng dẫn", 18, true);
            FarmGuiTheme.Label(new Rect(panel.x + 22, panel.y + 62, panel.width - 44, 34),
                "1. Chọn ô đất để trồng và chăm sóc cây.", 14);
            FarmGuiTheme.Label(new Rect(panel.x + 22, panel.y + 105, panel.width - 44, 34),
                "2. Chọn chuồng hoặc ao để chăm sóc vật nuôi.", 14);
            FarmGuiTheme.Label(new Rect(panel.x + 22, panel.y + 148, panel.width - 44, 34),
                "3. Ghé chợ để mua vật tư và bán sản phẩm.", 14);
            FarmGuiTheme.Label(new Rect(panel.x + 22, panel.y + 201, panel.width - 44, 48),
                _goalText, 14, true);
        }

        private static void DrawAbout(Rect panel)
        {
            FarmGuiTheme.Label(new Rect(panel.x + 22, panel.y + 22, panel.width - 44, 32),
                "Second Spring", 20, true);
            FarmGuiTheme.Label(new Rect(panel.x + 22, panel.y + 61, panel.width - 44, 30),
                "Game mô phỏng nông trại", 14);
            FarmGuiTheme.Label(new Rect(panel.x + 22, panel.y + 112, panel.width - 44, 24),
                "NHÓM PHÁT TRIỂN", 11, true, TextAnchor.MiddleLeft, true);
            FarmGuiTheme.Label(new Rect(panel.x + 22, panel.y + 145, panel.width - 44, 28),
                "Đinh Thế Vinh", 15, true);
            FarmGuiTheme.Label(new Rect(panel.x + 22, panel.y + 183, panel.width - 44, 28),
                "Phạm Đình Vũ", 15, true);
            FarmGuiTheme.Label(new Rect(panel.x + 22, panel.y + 243, panel.width - 44, 24),
                "Đồ án Lập trình hướng đối tượng - Nhóm 77", 12, false, TextAnchor.MiddleLeft, true);
        }

        private void ConfirmOverwrite()
        {
            _confirmOverwrite = true;
            _noticeUntil = 0;
        }

        internal static string StorageMessage(SaveResult result) => result switch
        {
            SaveResult.Blocked => "Không thể lưu hoặc tải vào lúc này.",
            SaveResult.Missing => "Không tìm thấy bản lưu.",
            SaveResult.InvalidData => "Bản lưu bị hỏng hoặc không tương thích.",
            _ => "Không thể truy cập tệp lưu."
        };

        private void Notify(SaveResult result)
        {
            if (result == SaveResult.ConfirmationRequired)
            {
                ConfirmOverwrite();
                return;
            }
            _confirmOverwrite = false;
            _saveInfo = _house.GetSaveInfo();
            _notice = result == SaveResult.Success
                ? "Đã lưu tiến trình."
                : StorageMessage(result);
            _noticeUntil = Time.unscaledTime + 2.5f;
        }

        private void DrawNotice(Rect area)
        {
            if (Time.unscaledTime < _noticeUntil)
                FarmGuiTheme.Label(area, _notice, 12, false, TextAnchor.MiddleLeft, true);
        }

        public override void OnMenuClosed()
        {
            _page = Page.Overview;
            _confirmOverwrite = false;
            _noticeUntil = 0;
        }
    }
}
