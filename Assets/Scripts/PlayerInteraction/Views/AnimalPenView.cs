using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SecondSpring.UnityGame
{
    public sealed class AnimalPenView : BuildingView
    {
        [SerializeField] private string _title = "Khu chăn nuôi";

        private sealed class PenProfile
        {
            public readonly string ListTitle;
            public readonly string NamePrefix;
            public readonly string YoungLabel;
            public readonly string YoungIcon;
            public readonly string AdultIcon;
            public readonly int GrowthDays;
            public readonly int MaxAge;
            public readonly int ProduceCycleDays;
            public readonly string ProduceRowLabel;
            public readonly string ProduceActionLabel;
            public readonly string ProduceIcon;
            public readonly string HarvestOneLabel;
            public readonly string HarvestAllLabel;
            public readonly int HarvestYield;
            public readonly int SampleProduce;
            public readonly string[] Help;

            public bool HasProduce => ProduceCycleDays > 0;

            public PenProfile(string listTitle, string namePrefix, string youngLabel,
                string youngIcon, string adultIcon, int growthDays, int maxAge,
                int produceCycleDays, string produceRowLabel, string produceActionLabel, string produceIcon,
                string harvestOneLabel, string harvestAllLabel, int harvestYield, int sampleProduce,
                string[] help)
            {
                ListTitle = listTitle;
                NamePrefix = namePrefix;
                YoungLabel = youngLabel;
                YoungIcon = youngIcon;
                AdultIcon = adultIcon;
                GrowthDays = growthDays;
                MaxAge = maxAge;
                ProduceCycleDays = produceCycleDays;
                ProduceRowLabel = produceRowLabel;
                ProduceActionLabel = produceActionLabel;
                ProduceIcon = produceIcon;
                HarvestOneLabel = harvestOneLabel;
                HarvestAllLabel = harvestAllLabel;
                HarvestYield = harvestYield;
                SampleProduce = sampleProduce;
                Help = help;
            }
        }

        private sealed class AnimalPreview
        {
            public int Id;
            public int Age;
            public int GrowthDays;
            public int ProduceDays;
            public bool Adult;

            public AnimalPreview(int id, int age, int growthDays, bool adult, int produceDays = 0)
            {
                Id = id;
                Age = age;
                GrowthDays = growthDays;
                Adult = adult;
                ProduceDays = produceDays;
            }
        }

        private static readonly string[] CowHelp =
        {
            "Sức chứa tối đa 20 con (tính cả bê và bò trưởng thành).",
            "Cho ăn từ 14:00 đến trước 00:00 bằng Thức ăn gia súc (1 lần/ngày), tiêu tốn làm tròn lên (số con / 5) đơn vị.",
            "Bê cần tích lũy 7 ngày đủ ăn để trưởng thành; bỏ ăn chỉ tạm dừng tiến độ, không chết đói.",
            "Bò trưởng thành tạo 2 sữa mỗi 2 ngày đủ ăn; sữa tích tại chuồng không giới hạn cho đến khi thu vào kho.",
            "Tuổi tăng mỗi ngày (tối đa 35 ngày); đạt 35 ngày bò sẽ chết già và không thu được thịt.",
            "Chỉ thu thịt bò trưởng thành (8 thịt bò/con), có thể chọn từng con hoặc thu cả chuồng khi kho đủ chỗ."
        };

        private static readonly string[] ChickenHelp =
        {
            "Sức chứa tối đa 20 con (tính cả gà con và gà trưởng thành).",
            "Cho ăn từ 07:00 đến trước 00:00 bằng Thức ăn gia cầm (1 lần/ngày), cần làm tròn lên (số con / 5) đơn vị.",
            "Gà cần tích lũy 3 ngày đủ ăn để trưởng thành và đẻ 1 trứng/con mỗi ngày đủ ăn.",
            "Tuổi tối đa 18 ngày; hết tuổi thọ gà sẽ chết già (trứng đã tích vẫn giữ nguyên).",
            "Thu thịt gà trưởng thành cho 2 thịt gà/con theo ID tăng dần khi kho đủ chỗ."
        };

        private static readonly string[] DuckHelp =
        {
            "Sức chứa tối đa 20 con (tính cả vịt con và vịt trưởng thành).",
            "Cho ăn từ 09:00 đến trước 00:00 bằng Thức ăn gia cầm (1 lần/ngày), cần làm tròn lên (số con / 5) đơn vị.",
            "Vịt cần tích lũy 4 ngày đủ ăn để trưởng thành và đẻ 1 trứng/con mỗi 2 ngày đủ ăn.",
            "Tuổi tối đa 22 ngày; hết tuổi thọ vịt sẽ chết già (trứng đã tích vẫn giữ nguyên).",
            "Thu thịt vịt trưởng thành cho 3 thịt vịt/con theo ID tăng dần khi kho đủ chỗ."
        };

        private static readonly string[] PigHelp =
        {
            "Sức chứa tối đa 20 con (tính cả lợn con và lợn trưởng thành).",
            "Cho ăn từ 11:00 đến trước 00:00 bằng Thức ăn gia súc (1 lần/ngày), cần làm tròn lên (số con / 5) đơn vị.",
            "Lợn cần tích lũy 5 ngày đủ ăn để trưởng thành; tuổi tối đa 20 ngày, hết tuổi sẽ chết già.",
            "Thu thịt lợn trưởng thành cho 6 thịt lợn/con theo ID tăng dần khi kho đủ chỗ."
        };

        private static readonly string[] FishHelp =
        {
            "Ao cá chứa tối đa 20 con (tính cả cá giống và cá trưởng thành).",
            "Cho ăn từ 17:00 đến trước 00:00 bằng Thức ăn cho cá (1 lần/ngày), cần làm tròn lên (số con / 5) đơn vị.",
            "Cá cần tích lũy 4 ngày đủ ăn để trưởng thành; tuổi tối đa 15 ngày, hết tuổi sẽ chết già.",
            "Mỗi con cá trưởng thành cho 2 đơn vị thịt cá. Thu theo ID tăng dần khi kho đủ chỗ."
        };

        private static readonly PenProfile CowProfile = new PenProfile(
            "Danh sách bò", "Bò", "Bê", "Cow_Young", "Cow_Adult", 7, 35,
            2, "Tạo sữa", "Thu sữa", "Milk", "Thu thịt", "Thu thịt cả chuồng", 8, 2, CowHelp);

        private static readonly PenProfile ChickenProfile = new PenProfile(
            "Danh sách gà", "Gà", "Gà con", "Chicken_Young", "Chicken_Adult", 3, 18,
            1, "Đẻ trứng", "Thu trứng", "ChickenEgg", "Thu thịt", "Thu thịt cả chuồng", 2, 3, ChickenHelp);

        private static readonly PenProfile DuckProfile = new PenProfile(
            "Danh sách vịt", "Vịt", "Vịt con", "Duck_Young", "Duck_Adult", 4, 22,
            2, "Đẻ trứng", "Thu trứng", "DuckEgg", "Thu thịt", "Thu thịt cả chuồng", 3, 2, DuckHelp);

        private static readonly PenProfile PigProfile = new PenProfile(
            "Danh sách lợn", "Lợn", "Lợn con", "Pig_Young", "Pig_Adult", 5, 20,
            0, null, null, null, "Thu thịt", "Thu thịt cả chuồng", 6, 0, PigHelp);

        private static readonly PenProfile FishProfile = new PenProfile(
            "Danh sách cá", "Cá", "Cá giống", "Fish_Young", "Fish_Adult", 4, 15,
            0, null, null, null, "Thu thịt cá", "Thu thịt cá cả ao", 2, 0, FishHelp);

        private readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();
        private readonly List<AnimalPreview> _animals = new List<AnimalPreview>();
        private PenProfile _profile;
        private bool _initialized;

        private const int PenCapacity = 20;
        private const float RowHeight = 49;
        private const float ListWidth = 438;
        private const float ListTop = 58;
        private const float ListHeight = 204;
        private int _selected;
        private int _previewHarvested;
        private int _previewProduce;
        private float _scroll;
        private float _scrollTarget;
        private float _scrollVelocity;
        private bool _pointerDown;
        private bool _dragging;
        private bool _draggingThumb;
        private Vector2 _pressPoint;
        private float _startScroll;
        private float _thumbOffset;
        private float _noticeUntil;

        protected override string Title => _title;
        protected override string[] HelpItems => Profile.Help;

        private PenProfile Profile => _profile ??= ResolveProfile();

        private static Rect ListViewport => new Rect(FarmGuiTheme.ContentArea.x + 12,
            FarmGuiTheme.ContentArea.y + ListTop, ListWidth - 24, ListHeight);

        protected override void Awake()
        {
            base.Awake();
            EnsurePreviewData();
        }

        private PenProfile ResolveProfile()
        {
            return _title switch
            {
                "Chuồng gà" => ChickenProfile,
                "Chuồng vịt" => DuckProfile,
                "Chuồng lợn" => PigProfile,
                "Ao cá" => FishProfile,
                _ => CowProfile
            };
        }

        private void EnsurePreviewData()
        {
            if (_initialized) return;
            _initialized = true;
            _profile = ResolveProfile();
            _previewProduce = _profile.SampleProduce;
            _animals.Clear();

            // Dùng dữ liệu mẫu theo từng loài để xem trước bố cục. Sau này sẽ dùng dữ liệu thực của chuồng.
            int g = _profile.GrowthDays;
            int max = _profile.MaxAge;
            int cycle = _profile.ProduceCycleDays;
            _animals.Add(new AnimalPreview(1, max - 1, g, true, cycle > 1 ? cycle - 1 : 0));
            _animals.Add(new AnimalPreview(2, g + 3, g, true, 0));
            _animals.Add(new AnimalPreview(3, g + 1, g, true, cycle > 1 ? 1 : 0));
            _animals.Add(new AnimalPreview(4, Mathf.Max(1, g - 1), Mathf.Max(1, g - 1), false));
            _animals.Add(new AnimalPreview(5, Mathf.Max(1, g - 2), Mathf.Max(0, g - 2), false));
            _animals.Add(new AnimalPreview(6, 1, 0, false));
        }

        protected override void DrawContent(Rect area)
        {
            EnsurePreviewData();
            if (_icons.Count == 0)
                foreach (var sprite in Resources.LoadAll<Sprite>("Market"))
                    _icons[sprite.name] = sprite;

            var list = new Rect(area.x, area.y, ListWidth, area.height);
            var details = new Rect(list.xMax + 12, area.y, area.width - list.width - 12, area.height);
            DrawList(list);
            DrawDetails(details);
        }

        protected override void DrawHeader(Rect area)
        {
            EnsurePreviewData();

            const float barHeight = 20;
            float barX = area.x + 12;
            float barWidth = Mathf.Min(360, area.width - 28);
            var bar = new Rect(barX, area.center.y - barHeight / 2, barWidth, barHeight);
            float radius = barHeight / 2;

            FarmGuiTheme.Fill(bar, new Color32(193, 166, 132, 255), radius);
            var inner = new Rect(bar.x + 1, bar.y + 1, bar.width - 2, bar.height - 2);
            float innerRadius = inner.height / 2;
            FarmGuiTheme.Fill(inner, new Color32(228, 211, 187, 255), innerRadius);

            int count = Mathf.Clamp(_animals.Count, 0, PenCapacity);
            float ratio = PenCapacity > 0 ? (float)count / PenCapacity : 0f;
            float fillWidth = count > 0 ? Mathf.Max(inner.height, inner.width * ratio) : 0f;
            Color fillColor = ratio >= 1f
                ? new Color32(196, 98, 72, 255)
                : ratio >= 0.7f
                    ? new Color32(218, 157, 68, 255)
                    : new Color32(126, 173, 76, 255);

            if (fillWidth > 0f)
                FarmGuiTheme.Fill(new Rect(inner.x, inner.y, fillWidth, inner.height), fillColor, innerRadius);

            string currentText = count.ToString();
            string maxText = PenCapacity.ToString();
            const float badgeWidth = 28;
            float maxX = inner.xMax - badgeWidth - 6;

            bool nearFull = fillWidth >= inner.width - badgeWidth - 8;
            Color maxColor = nearFull && ratio >= 0.99f
                ? Color.white
                : new Color32(126, 101, 76, 255);
            if (!nearFull || count >= PenCapacity)
                FarmGuiTheme.ColoredLabel(new Rect(maxX, inner.y, badgeWidth, inner.height),
                    maxText, maxColor, 11, true, TextAnchor.MiddleRight);

            if (count > 0 && count < PenCapacity)
            {
                bool insideFill = fillWidth >= badgeWidth + 8;
                float currentX = insideFill
                    ? inner.x + fillWidth - badgeWidth - 6
                    : inner.x + fillWidth + 5;
                if (currentX + badgeWidth <= maxX + 4)
                {
                    Color currentColor = insideFill ? Color.white : new Color32(100, 76, 56, 255);
                    FarmGuiTheme.ColoredLabel(new Rect(currentX, inner.y, badgeWidth, inner.height),
                        currentText, currentColor, 11, true,
                        insideFill ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                }
            }
        }

        private void DrawList(Rect panel)
        {
            var profile = Profile;
            FarmGuiTheme.Surface(panel);
            FarmGuiTheme.Label(new Rect(panel.x + 12, panel.y + 8, 180, 24), profile.ListTitle, 15, true);
            FarmGuiTheme.Label(new Rect(panel.x + 20, panel.y + 34, 155, 20), "CÁ THỂ", 10, true,
                TextAnchor.MiddleLeft, true);
            FarmGuiTheme.Label(new Rect(panel.x + 210, panel.y + 34, 114, 20), "GIAI ĐOẠN", 10, true,
                TextAnchor.MiddleLeft, true);
            FarmGuiTheme.Label(new Rect(panel.x + 330, panel.y + 34, 68, 20), "TUỔI", 10, true,
                TextAnchor.MiddleCenter, true);

            var viewport = ListViewport;
            float contentHeight = _animals.Count * RowHeight;
            float limit = Mathf.Max(0, contentHeight - viewport.height);
            if (limit > 0)
            {
                var track = ListTrack(viewport);
                float thumbHeight = ThumbHeight(viewport, contentHeight);
                float thumbY = track.y + (track.height - thumbHeight) * _scroll / limit;
                FarmGuiTheme.Fill(new Rect(track.center.x - 2, track.y, 4, track.height),
                    new Color32(231, 214, 192, 255), 2);
                FarmGuiTheme.Fill(new Rect(track.center.x - 3, thumbY, 6, thumbHeight),
                    new Color32(175, 141, 102, 255), 3);
            }

            GUI.BeginGroup(new Rect(viewport.x, viewport.y, viewport.width - 18, viewport.height));
            try
            {
                for (int i = 0; i < _animals.Count; i++)
                {
                    var animal = _animals[i];
                    float y = i * RowHeight - _scroll;
                    if (y >= viewport.height || y + RowHeight <= 0) continue;
                    var row = new Rect(0, y, viewport.width - 20, RowHeight - 5);
                    FarmGuiTheme.Surface(row, _selected == i);
                    DrawIcon(new Rect(8, y + 4, 42, 36), animal.Adult ? profile.AdultIcon : profile.YoungIcon);
                    FarmGuiTheme.Label(new Rect(58, y + 5, 130, 34),
                        profile.NamePrefix + " " + animal.Id.ToString("00"), 13, true);
                    FarmGuiTheme.Label(new Rect(198, y + 5, 114, 34),
                        animal.Adult ? "Trưởng thành" : profile.YoungLabel, 11);
                    string ageText = animal.Age + " ngày";
                    if (profile.MaxAge - animal.Age <= 2)
                        FarmGuiTheme.ColoredLabel(new Rect(318, y + 5, 68, 34), ageText,
                            new Color32(196, 98, 72, 255), 11, true, TextAnchor.MiddleCenter);
                    else
                        FarmGuiTheme.Label(new Rect(318, y + 5, 68, 34), ageText, 11,
                            false, TextAnchor.MiddleCenter);
                }
            }
            finally { GUI.EndGroup(); }

            float footerTop = panel.yMax - 54;
            FarmGuiTheme.Fill(new Rect(panel.x + 12, footerTop, panel.width - 24, 1),
                new Color32(226, 206, 181, 255));

            const float btnGap = 8;
            const float btnHeight = 36;
            float btnY = panel.yMax - btnHeight - 9;
            float innerW = panel.width - 24;
            float btnX = panel.x + 12;

            if (profile.HasProduce)
            {
                float feedW = 116;
                float produceW = 144;
                float harvestW = innerW - feedW - produceW - btnGap * 2;

                if (FarmGuiTheme.ActionButton(new Rect(btnX, btnY, feedW, btnHeight), "Cho ăn", fontSize: 12))
                    ShowUnavailable();
                if (DrawProduceAction(new Rect(btnX + feedW + btnGap, btnY, produceW, btnHeight), profile))
                    ShowUnavailable();
                if (FarmGuiTheme.ActionButton(new Rect(btnX + feedW + produceW + btnGap * 2, btnY, harvestW, btnHeight),
                    profile.HarvestAllLabel, enabled: HasAdult(), fontSize: 12))
                    HarvestAll();
            }
            else
            {
                float halfW = (innerW - btnGap) / 2;
                if (FarmGuiTheme.ActionButton(new Rect(btnX, btnY, halfW, btnHeight), "Cho ăn", fontSize: 12))
                    ShowUnavailable();
                if (FarmGuiTheme.ActionButton(new Rect(btnX + halfW + btnGap, btnY, halfW, btnHeight),
                    profile.HarvestAllLabel, enabled: HasAdult(), fontSize: 12))
                    HarvestAll();
            }
        }

        private bool DrawProduceAction(Rect rect, PenProfile profile)
        {
            var mouse = Mouse.current;
            bool hover = mouse != null && rect.Contains(FarmGuiTheme.WindowPoint(mouse.position.ReadValue()));
            bool hasProduce = _previewProduce > 0;

            Color border = hasProduce ? new Color32(177, 148, 115, 255) : new Color32(215, 191, 161, 255);
            Color fill = hasProduce || hover
                ? new Color32(235, 214, 184, 255)
                : new Color32(249, 241, 229, 255);
            FarmGuiTheme.Fill(rect, border, 8);
            FarmGuiTheme.Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), fill, 7);

            DrawIcon(new Rect(rect.x + 8, rect.center.y - 10, 20, 20), profile.ProduceIcon);
            FarmGuiTheme.ColoredLabel(new Rect(rect.x + 30, rect.y, 26, rect.height),
                _previewProduce.ToString(), new Color32(143, 88, 34, 255), 13, true, TextAnchor.MiddleCenter);

            FarmGuiTheme.Fill(new Rect(rect.x + 59, rect.y + 7, 1, rect.height - 14),
                new Color32(215, 191, 161, 255));

            FarmGuiTheme.Label(new Rect(rect.x + 62, rect.y, rect.width - 66, rect.height),
                profile.ProduceActionLabel, 12, hasProduce, TextAnchor.MiddleCenter);

            return FarmGuiTheme.Pressed(rect);
        }

        private void DrawDetails(Rect card)
        {
            var profile = Profile;
            FarmGuiTheme.Surface(card);
            if (_animals.Count == 0)
            {
                FarmGuiTheme.Message(card, _title == "Ao cá" ? "Ao đang trống" : "Chuồng đang trống");
                return;
            }
            var animal = _animals[_selected];
            FarmGuiTheme.Label(new Rect(card.x + 10, card.y + 8, card.width - 20, 22), "Thông tin cá thể", 13, true,
                TextAnchor.MiddleCenter);
            DrawIcon(new Rect(card.center.x - 36, card.y + 34, 72, 54),
                animal.Adult ? profile.AdultIcon : profile.YoungIcon);
            FarmGuiTheme.Label(new Rect(card.x + 10, card.y + 92, card.width - 20, 22),
                profile.NamePrefix + " " + animal.Id.ToString("00"), 14, true, TextAnchor.MiddleCenter);

            DetailRow(card, 122, "Giai đoạn", animal.Adult ? "Trưởng thành" : profile.YoungLabel);
            DetailRow(card, 146, "Tuổi", animal.Age + " / " + profile.MaxAge + " ngày",
                profile.MaxAge - animal.Age <= 2 ? new Color32(196, 98, 72, 255) : (Color?)null);
            DetailRow(card, 170, "Phát triển", animal.GrowthDays + " / " + profile.GrowthDays + " ngày ăn");
            if (profile.HasProduce)
            {
                DetailRow(card, 194, profile.ProduceRowLabel,
                    animal.Adult ? animal.ProduceDays + " / " + profile.ProduceCycleDays + " ngày ăn" : "Chưa đủ tuổi");
            }

            FarmGuiTheme.Fill(new Rect(card.x + 10, card.y + 226, card.width - 20, 1),
                new Color32(226, 206, 181, 255));
            if (animal.Adult && FarmGuiTheme.ActionButton(new Rect(card.x + 10, card.y + 234,
                card.width - 20, 30), profile.HarvestOneLabel, fontSize: 12))
                HarvestSelected();
            if (Time.unscaledTime < _noticeUntil)
                FarmGuiTheme.Label(new Rect(card.x + 10, card.yMax - 36, card.width - 20, 26),
                    "Đang phát triển", 11, false, TextAnchor.MiddleCenter, true);
        }

        private static void DetailRow(Rect card, float y, string label, string value, Color? valueColor = null)
        {
            FarmGuiTheme.Label(new Rect(card.x + 10, card.y + y, 72, 20), label, 10,
                false, TextAnchor.MiddleLeft, true);
            var valueRect = new Rect(card.x + 82, card.y + y, card.width - 92, 20);
            if (valueColor.HasValue)
                FarmGuiTheme.ColoredLabel(valueRect, value, valueColor.Value, 10, true, TextAnchor.MiddleRight);
            else
                FarmGuiTheme.SingleLineFixedLabel(valueRect, value, 10, true, TextAnchor.MiddleRight);
        }

        private static Rect ListTrack(Rect viewport) => new Rect(viewport.xMax - 18, viewport.y, 18, viewport.height);
        private static float ThumbHeight(Rect viewport, float contentHeight) =>
            Mathf.Clamp(viewport.height * viewport.height / Mathf.Max(1, contentHeight), 32, viewport.height);

        public override void UpdateInput()
        {
            if (Mouse.current == null) return;
            EnsurePreviewData();
            var mouse = Mouse.current;
            var viewport = ListViewport;
            var point = FarmGuiTheme.WindowPoint(mouse.position.ReadValue());
            float contentHeight = _animals.Count * RowHeight;
            float limit = Mathf.Max(0, contentHeight - viewport.height);
            float thumbHeight = ThumbHeight(viewport, contentHeight);
            float travel = viewport.height - thumbHeight;

            if (FarmGuiTheme.Pressed(viewport))
            {
                _pointerDown = true;
                _dragging = false;
                _pressPoint = point;
                _startScroll = _scrollTarget = _scroll;
                _scrollVelocity = 0;
                _draggingThumb = limit > 0 && ListTrack(viewport).Contains(point);
                if (_draggingThumb)
                {
                    float offset = point.y - viewport.y - travel * _scroll / limit;
                    _thumbOffset = offset >= 0 && offset <= thumbHeight ? offset : thumbHeight / 2;
                }
            }
            if (_pointerDown)
            {
                if ((point - _pressPoint).sqrMagnitude > 16) _dragging = true;
                if (_draggingThumb && travel > 0)
                    _scroll = _scrollTarget = Mathf.Clamp01((point.y - viewport.y - _thumbOffset) / travel) * limit;
                else if (_dragging)
                    _scroll = _scrollTarget = Mathf.Clamp(_startScroll + _pressPoint.y - point.y, 0, limit);
                if (!mouse.leftButton.isPressed)
                {
                    if (!_dragging && !_draggingThumb && viewport.Contains(point))
                    {
                        int index = Mathf.FloorToInt((_pressPoint.y - viewport.y + _startScroll) / RowHeight);
                        if (index >= 0 && index < _animals.Count) _selected = index;
                    }
                    _pointerDown = _dragging = _draggingThumb = false;
                }
                return;
            }
            if (viewport.Contains(point))
            {
                float ticks = mouse.scroll.ReadValue().y;
                if (InputSystem.settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange
                    && Application.platform is RuntimePlatform.WindowsEditor or RuntimePlatform.WindowsPlayer)
                    ticks /= 120f;
                _scrollTarget = Mathf.Clamp(_scrollTarget - ticks * 48f, 0, limit);
            }
            _scroll = Mathf.SmoothDamp(_scroll, _scrollTarget, ref _scrollVelocity, 0.085f,
                Mathf.Infinity, Time.unscaledDeltaTime);
        }

        private void DrawIcon(Rect area, string name)
        {
            if (string.IsNullOrEmpty(name) || !_icons.TryGetValue(name, out var sprite) || sprite == null) return;
            Rect source = sprite.rect;
            Texture2D texture = sprite.texture;
            float scale = Mathf.Min(area.width / source.width, area.height / source.height);
            if (name == "Fish_Young")
                scale *= 0.68f;
            var destination = new Rect(area.center.x - source.width * scale / 2,
                area.center.y - source.height * scale / 2, source.width * scale, source.height * scale);
            var uv = new Rect(source.x / texture.width, source.y / texture.height,
                source.width / texture.width, source.height / texture.height);
            if (name == "Fish_Young")
            {
                uv.x += uv.width;
                uv.width = -uv.width;
            }
            GUI.DrawTextureWithTexCoords(destination, texture, uv, true);
        }

        private bool HasAdult()
        {
            foreach (var animal in _animals)
                if (animal.Adult) return true;
            return false;
        }

        private void HarvestSelected()
        {
            if (_selected < 0 || _selected >= _animals.Count || !_animals[_selected].Adult) return;
            _animals.RemoveAt(_selected);
            _previewHarvested += Profile.HarvestYield;
            ResetAfterHarvest();
        }

        private void HarvestAll()
        {
            int harvested = _animals.RemoveAll(animal => animal.Adult);
            _previewHarvested += harvested * Profile.HarvestYield;
            ResetAfterHarvest();
        }

        private void ResetAfterHarvest()
        {
            _selected = Mathf.Clamp(_selected, 0, Mathf.Max(0, _animals.Count - 1));
            float limit = Mathf.Max(0, _animals.Count * RowHeight - ListViewport.height);
            _scroll = Mathf.Clamp(_scroll, 0, limit);
            _scrollTarget = _scroll;
            _scrollVelocity = 0;
            _noticeUntil = 0;
        }

        private void ShowUnavailable() => _noticeUntil = Time.unscaledTime + 2.5f;

        public override void OnMenuClosed()
        {
            _noticeUntil = 0;
            _pointerDown = _dragging = _draggingThumb = false;
            _scrollTarget = _scroll;
            _scrollVelocity = 0;
        }
    }
}
