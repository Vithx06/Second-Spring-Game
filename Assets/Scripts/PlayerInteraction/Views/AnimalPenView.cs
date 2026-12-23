using System.Collections.Generic;
using SecondSpring.Domain.Animals;
using UnityEngine.InputSystem;
using UnityEngine;

namespace SecondSpring.UnityGame
{
    public sealed class AnimalPenView : BuildingView
    {
        [SerializeField] private string _title = "Khu chăn nuôi";
        [Header("Hiển thị động vật trong chuồng (0 = mặc định)")]
        [SerializeField] private Vector2 _adultAnchor;
        [SerializeField] private float _adultHeightRatio;
        [SerializeField] private Vector2 _youngAnchor;
        [SerializeField] private float _youngHeightRatio;

        private sealed class PenProfile
        {
            public readonly string ListTitle;
            public readonly string NamePrefix;
            public readonly string YoungLabel;
            public readonly string YoungIcon;
            public readonly string AdultIcon;
            public readonly AnimalType Type;
            public readonly string ProduceRowLabel;
            public readonly string ProduceActionLabel;
            public readonly string ProduceIcon;
            public readonly string HarvestOneLabel;
            public readonly string HarvestAllLabel;
            public readonly string[] Help;

            public bool HasProduce => AnimalDefinition.Get(Type).IsPeriodicProducer;

            public PenProfile(AnimalType type, string listTitle, string namePrefix, string youngLabel,
                string youngIcon, string adultIcon, string produceRowLabel, string produceActionLabel,
                string produceIcon, string harvestOneLabel, string harvestAllLabel, string[] help)
            {
                Type = type;
                ListTitle = listTitle;
                NamePrefix = namePrefix;
                YoungLabel = youngLabel;
                YoungIcon = youngIcon;
                AdultIcon = adultIcon;
                ProduceRowLabel = produceRowLabel;
                ProduceActionLabel = produceActionLabel;
                ProduceIcon = produceIcon;
                HarvestOneLabel = harvestOneLabel;
                HarvestAllLabel = harvestAllLabel;
                Help = help;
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

        private static readonly PenProfile CowProfile = new PenProfile(AnimalType.Cow,
            "Danh sách bò", "Bò", "Bê", "Cow_Young", "Cow_Adult",
            "Tạo sữa", "Thu sữa", "Milk", "Thu thịt", "Thu thịt cả chuồng", CowHelp);

        private static readonly PenProfile ChickenProfile = new PenProfile(AnimalType.Chicken,
            "Danh sách gà", "Gà", "Gà con", "Chicken_Young", "Chicken_Adult",
            "Đẻ trứng", "Thu trứng", "ChickenEgg", "Thu thịt", "Thu thịt cả chuồng", ChickenHelp);

        private static readonly PenProfile DuckProfile = new PenProfile(AnimalType.Duck,
            "Danh sách vịt", "Vịt", "Vịt con", "Duck_Young", "Duck_Adult",
            "Đẻ trứng", "Thu trứng", "DuckEgg", "Thu thịt", "Thu thịt cả chuồng", DuckHelp);

        private static readonly PenProfile PigProfile = new PenProfile(AnimalType.Pig,
            "Danh sách lợn", "Lợn", "Lợn con", "Pig_Young", "Pig_Adult",
            null, null, null, "Thu thịt", "Thu thịt cả chuồng", PigHelp);

        private static readonly PenProfile FishProfile = new PenProfile(AnimalType.Fish,
            "Danh sách cá", "Cá", "Cá giống", "Fish_Young", "Fish_Adult",
            null, null, null, "Thu thịt cá", "Thu thịt cá cả ao", FishHelp);

        private readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();
        private SpriteRenderer _adultWorldSprite;
        private SpriteRenderer _youngWorldSprite;
        private bool _worldSpritesReady;
        private AnimalController Farm => FarmHud.Instance.Animals;
        private AnimalPen Pen => Farm.Registry.GetPen(Profile.Type);
        private IReadOnlyList<Animal> Animals => Pen.Animals;
        private PenProfile _profile;
        private string _notice;
        private int _selectedId;
        private const int PenCapacity = AnimalPen.Capacity;
        private const float RowHeight = 49;
        private const float ListWidth = 438;
        private const float ListTop = 58;
        private const float ListHeight = 204;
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

        private void LateUpdate()
        {
            if (Profile.Type == AnimalType.Fish || FarmHud.Instance == null
                || FarmHud.Instance.Animals == null || Sprite == null)
                return;

            EnsureWorldSprites();
            UpdateWorldSpriteTransform(_adultWorldSprite, true);
            UpdateWorldSpriteTransform(_youngWorldSprite, false);
            int adultCount = Pen.AdultCount;
            bool hasAdult = adultCount > 0;
            bool hasYoung = Pen.Animals.Count > adultCount;
            if (_adultWorldSprite != null) _adultWorldSprite.enabled = hasAdult;
            if (_youngWorldSprite != null) _youngWorldSprite.enabled = hasYoung;
        }

        private void EnsureWorldSprites()
        {
            if (_worldSpritesReady) return;
            _worldSpritesReady = true;

            if (_icons.Count == 0)
                foreach (var sprite in Resources.LoadAll<Sprite>("Items"))
                    _icons[sprite.name] = sprite;

            var profile = Profile;
            _adultWorldSprite = CreateWorldAnimal("AdultPreview", profile.AdultIcon);
            _youngWorldSprite = CreateWorldAnimal("YoungPreview", profile.YoungIcon);
        }

        private (Vector2 anchor, float heightRatio) GetWorldAnimalLayout(bool adult)
        {
            var (defAdultAnchor, defYoungAnchor, defAdultH, defYoungH) = Profile.Type switch
            {
                AnimalType.Cow => (new Vector2(0.20f, 0.20f), new Vector2(0.37f, 0.17f), 0.25f, 0.25f),
                AnimalType.Pig => (new Vector2(0.20f, 0.20f), new Vector2(0.37f, 0.17f), 0.23f, 0.23f),
                AnimalType.Chicken => (new Vector2(0.20f, 0.20f), new Vector2(0.37f, 0.17f), 0.24f, 0.23f),
                AnimalType.Duck => (new Vector2(0.36f, 0.32f), new Vector2(0.64f, 0.29f), 0.26f, 0.24f),
                _ => (new Vector2(0.20f, 0.20f), new Vector2(0.37f, 0.17f), 0.25f, 0.25f)
            };

            if (adult)
                return (_adultAnchor.sqrMagnitude > 0f ? _adultAnchor : defAdultAnchor,
                    _adultHeightRatio > 0f ? _adultHeightRatio : defAdultH);
            return (_youngAnchor.sqrMagnitude > 0f ? _youngAnchor : defYoungAnchor,
                _youngHeightRatio > 0f ? _youngHeightRatio : defYoungH);
        }

        private SpriteRenderer CreateWorldAnimal(string objectName, string iconName)
        {
            if (!_icons.TryGetValue(iconName, out var sprite) || sprite == null)
                return null;

            var child = new GameObject(objectName);
            child.transform.SetParent(transform, false);

            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerID = Sprite.sortingLayerID;
            renderer.sortingOrder = Sprite.sortingOrder + 1;
            renderer.enabled = false;
            return renderer;
        }

        private void UpdateWorldSpriteTransform(SpriteRenderer renderer, bool adult)
        {
            if (renderer == null || renderer.sprite == null) return;
            var (anchor, heightRatio) = GetWorldAnimalLayout(adult);
            var bounds = Sprite.bounds;
            renderer.transform.position = new Vector3(
                bounds.min.x + bounds.size.x * anchor.x,
                bounds.min.y + bounds.size.y * anchor.y,
                bounds.center.z);

            float targetHeight = bounds.size.y * heightRatio;
            float spriteHeight = Mathf.Max(0.001f, renderer.sprite.bounds.size.y);
            float worldScale = targetHeight / spriteHeight;
            var parentScale = transform.lossyScale;
            renderer.transform.localScale = new Vector3(
                worldScale / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)),
                worldScale / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)),
                1f);
        }

        internal void DrawFeedReminder(Camera camera)
        {
            if (!Farm.Service.NeedsFeed(Profile.Type)) return;
            // Đặt ngay bên trong chuồng/ao, tránh che con vật ngoài sân.
            var anchor = Profile.Type switch
            {
                AnimalType.Cow => new Vector2(0.66f, 0.33f),
                AnimalType.Pig => new Vector2(0.66f, 0.33f),
                AnimalType.Chicken => new Vector2(0.66f, 0.32f),
                AnimalType.Duck => new Vector2(0.50f, 0.54f),
                AnimalType.Fish => new Vector2(0.50f, 0.52f),
                _ => new Vector2(0.50f, 0.45f)
            };
            var bounds = Sprite.bounds;
            var point = camera.WorldToScreenPoint(new Vector3(
                bounds.min.x + bounds.size.x * anchor.x,
                bounds.min.y + bounds.size.y * anchor.y, bounds.center.z));
            if (point.z <= 0) return;

            const float width = 92;
            const float height = 32;
            var badge = new Rect(
                Mathf.Clamp(point.x - width / 2, 0, Screen.width - width),
                Mathf.Clamp(Screen.height - point.y - height / 2, 0, Screen.height - height),
                width, height);
            FarmGuiTheme.Fill(badge, new Color32(177, 148, 115, 140), 9);
            FarmGuiTheme.Fill(new Rect(badge.x + 1, badge.y + 1, badge.width - 2, badge.height - 2),
                new Color32(242, 225, 199, 125), 8);
            FarmGuiTheme.Label(badge, "Cho ăn", 14, true, TextAnchor.MiddleCenter);
        }

        protected override void DrawContent(Rect area)
        {
            SyncSelection();
            var list = new Rect(area.x, area.y, ListWidth, area.height);
            var details = new Rect(list.xMax + 12, area.y, area.width - list.width - 12, area.height);
            DrawList(list);
            DrawDetails(details);
        }

        protected override void DrawHeader(Rect area)
        {

            const float barHeight = 20;
            float barX = area.x + 12;
            float barWidth = Mathf.Min(360, area.width - 28);
            var bar = new Rect(barX, area.center.y - barHeight / 2, barWidth, barHeight);
            float radius = barHeight / 2;

            FarmGuiTheme.Fill(bar, new Color32(193, 166, 132, 255), radius);
            var inner = new Rect(bar.x + 1, bar.y + 1, bar.width - 2, bar.height - 2);
            float innerRadius = inner.height / 2;
            FarmGuiTheme.Fill(inner, new Color32(228, 211, 187, 255), innerRadius);

            int count = Mathf.Clamp(Animals.Count, 0, PenCapacity);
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
            string status = Time.unscaledTime < _noticeUntil ? _notice : FeedStatus();
            FarmGuiTheme.Label(new Rect(panel.x + 190, panel.y + 8, panel.width - 204, 24),
                status, 12, true, TextAnchor.MiddleRight);
            FarmGuiTheme.Label(new Rect(panel.x + 20, panel.y + 34, 155, 20), "CÁ THỂ", 10, true,
                TextAnchor.MiddleLeft, true);
            FarmGuiTheme.Label(new Rect(panel.x + 210, panel.y + 34, 114, 20), "GIAI ĐOẠN", 10, true,
                TextAnchor.MiddleLeft, true);
            FarmGuiTheme.Label(new Rect(panel.x + 330, panel.y + 34, 68, 20), "TUỔI", 10, true,
                TextAnchor.MiddleCenter, true);

            var viewport = ListViewport;
            float contentHeight = Animals.Count * RowHeight;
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
                for (int i = 0; i < Animals.Count; i++)
                {
                    var animal = Animals[i];
                    float y = i * RowHeight - _scroll;
                    if (y >= viewport.height || y + RowHeight <= 0) continue;
                    var row = new Rect(0, y, viewport.width - 20, RowHeight - 5);
                    FarmGuiTheme.Surface(row, _selectedId == animal.Id);
                    DrawIcon(new Rect(8, y + 4, 42, 36), animal.IsAdult() ? profile.AdultIcon : profile.YoungIcon);
                    FarmGuiTheme.Label(new Rect(58, y + 5, 130, 34),
                        DisplayName(i), 13, true);
                    FarmGuiTheme.Label(new Rect(198, y + 5, 114, 34),
                        animal.IsAdult() ? "Trưởng thành" : profile.YoungLabel, 11);
                    string ageText = animal.Age + " ngày";
                    if (animal.Definition.MaxAgeDays - animal.Age <= 2)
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
                    Feed();
                if (DrawProduceAction(new Rect(btnX + feedW + btnGap, btnY, produceW, btnHeight), profile))
                    CollectProducts();
                if (FarmGuiTheme.ActionButton(new Rect(btnX + feedW + produceW + btnGap * 2, btnY, harvestW, btnHeight),
                    profile.HarvestAllLabel, enabled: HasAdult(), fontSize: 12))
                    HarvestAll();
            }
            else
            {
                float halfW = (innerW - btnGap) / 2;
                if (FarmGuiTheme.ActionButton(new Rect(btnX, btnY, halfW, btnHeight), "Cho ăn", fontSize: 12))
                    Feed();
                if (FarmGuiTheme.ActionButton(new Rect(btnX + halfW + btnGap, btnY, halfW, btnHeight),
                    profile.HarvestAllLabel, enabled: HasAdult(), fontSize: 12))
                    HarvestAll();
            }
        }

        private bool DrawProduceAction(Rect rect, PenProfile profile)
        {
            var mouse = Mouse.current;
            bool hover = mouse != null && rect.Contains(FarmGuiTheme.WindowPoint(mouse.position.ReadValue()));
            bool hasProduce = Pen.StoredProducts > 0;

            Color border = hasProduce ? new Color32(177, 148, 115, 255) : new Color32(215, 191, 161, 255);
            Color fill = hasProduce || hover
                ? new Color32(235, 214, 184, 255)
                : new Color32(249, 241, 229, 255);
            FarmGuiTheme.Fill(rect, border, 8);
            FarmGuiTheme.Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), fill, 7);

            DrawIcon(new Rect(rect.x + 8, rect.center.y - 10, 20, 20), profile.ProduceIcon);
            FarmGuiTheme.ColoredLabel(new Rect(rect.x + 28, rect.y, 30, rect.height),
                Pen.StoredProducts.ToString(), new Color32(143, 88, 34, 255),
                Pen.StoredProducts >= 1000 ? 10 : 13, true, TextAnchor.MiddleCenter);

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
            if (Animals.Count == 0)
            {
                FarmGuiTheme.Message(card, _title == "Ao cá" ? "Ao đang trống" : "Chuồng đang trống");
                return;
            }
            int index = SelectedIndex();
            if (index < 0) return;
            var animal = Animals[index];
            FarmGuiTheme.Label(new Rect(card.x + 10, card.y + 8, card.width - 20, 22), "Thông tin cá thể", 13, true,
                TextAnchor.MiddleCenter);
            DrawIcon(new Rect(card.center.x - 36, card.y + 34, 72, 54),
                animal.IsAdult() ? profile.AdultIcon : profile.YoungIcon);
            FarmGuiTheme.Label(new Rect(card.x + 10, card.y + 92, card.width - 20, 22),
                DisplayName(index), 14, true, TextAnchor.MiddleCenter);

            DetailRow(card, 122, "Giai đoạn", animal.IsAdult() ? "Trưởng thành" : profile.YoungLabel);
            DetailRow(card, 146, "Tuổi", animal.Age + " / " + animal.Definition.MaxAgeDays + " ngày",
                animal.Definition.MaxAgeDays - animal.Age <= 2 ? new Color32(196, 98, 72, 255) : (Color?)null);
            DetailRow(card, 170, "Phát triển", animal.GrowthProgress + " / " + animal.Definition.MaturityDays + " ngày ăn");
            if (profile.HasProduce)
            {
                int progress = ((PeriodicProductAnimal)animal).ProductionProgress;
                DetailRow(card, 194, profile.ProduceRowLabel,
                    animal.IsAdult() ? progress + " / " + animal.Definition.ProductionCycleDays + " ngày ăn" : "Chưa đủ tuổi");
            }

            FarmGuiTheme.Fill(new Rect(card.x + 10, card.y + 226, card.width - 20, 1),
                new Color32(226, 206, 181, 255));
            if (animal.IsAdult() && FarmGuiTheme.ActionButton(new Rect(card.x + 10, card.y + 234,
                card.width - 20, 30), profile.HarvestOneLabel, fontSize: 12))
                HarvestSelected(animal.Id);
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
            var mouse = Mouse.current;
            var viewport = ListViewport;
            var point = FarmGuiTheme.WindowPoint(mouse.position.ReadValue());
            float contentHeight = Animals.Count * RowHeight;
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
                    if (index >= 0 && index < Animals.Count) _selectedId = Animals[index].Id;
                    }
                    _pointerDown = _dragging = _draggingThumb = false;
                }
                return;
            }
            if (viewport.Contains(point))
            {
                float ticks = mouse.scroll.ReadValue().y;
                if (InputSystem.settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange
                    && UnityEngine.Application.platform is RuntimePlatform.WindowsEditor or RuntimePlatform.WindowsPlayer)
                    ticks /= 120f;
                _scrollTarget = Mathf.Clamp(_scrollTarget - ticks * 48f, 0, limit);
            }
            _scroll = Mathf.SmoothDamp(_scroll, _scrollTarget, ref _scrollVelocity, 0.085f,
                Mathf.Infinity, Time.unscaledDeltaTime);
        }

        private void DrawIcon(Rect area, string name)
        {
            if (_icons.Count == 0)
                foreach (var icon in Resources.LoadAll<Sprite>("Items"))
                    _icons[icon.name] = icon;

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

        // Đánh số theo vị trí trong từng chuồng, vẫn dùng ID để chọn đúng cá thể.
        private string DisplayName(int index) => Profile.NamePrefix + " " + (index + 1).ToString("00");

        private int SelectedIndex()
        {
            for (int i = 0; i < Animals.Count; i++)
                if (Animals[i].Id == _selectedId) return i;
            return -1;
        }

        private void SyncSelection()
        {
            if (SelectedIndex() < 0) _selectedId = Animals.Count == 0 ? 0 : Animals[0].Id;
            float limit = Mathf.Max(0, Animals.Count * RowHeight - ListViewport.height);
            _scroll = Mathf.Clamp(_scroll, 0, limit);
            _scrollTarget = Mathf.Clamp(_scrollTarget, 0, limit);
        }

        private bool HasAdult()
        {
            foreach (var animal in Animals)
                if (animal.IsAdult()) return true;
            return false;
        }
        private string FeedStatus()
        {
            if (Animals.Count == 0) return "Mua con giống tại chợ";
            if (Pen.FedDay == FarmHud.Instance.Day) return "Đã cho ăn hôm nay";
            if (!Farm.Service.NeedsFeed(Profile.Type)) return $"Cho ăn từ {Pen.Definition.FeedStartHour:00}:00";
            int available = FarmHud.Instance.Session.Inventory.GetQuantity(Pen.Definition.FeedItem);
            return $"Cần {Pen.GetFeedRequired()} thức ăn, kho có {available}";
        }

        private void Feed()
        {
            if (!Farm.Service.NeedsFeed(Profile.Type)) Notify(FeedStatus());
            else Notify(Farm.Service.FeedPen(Profile.Type) ? "Đã cho ăn" : "Không đủ thức ăn");
        }

        private void CollectProducts()
        {
            if (Pen.StoredProducts == 0)
            {
                Notify("Chưa có sản phẩm");
                return;
            }
            int before = Pen.StoredProducts;
            if (Pen.Definition.ProductItem != null)
                Farm.Service.CollectProducts(Profile.Type);
            int received = before - Pen.StoredProducts;
            Notify(received > 0 ? $"Đã thu {received}, còn {Pen.StoredProducts}" : "Kho đã đầy");
        }

        private void HarvestSelected(int id)
        {
            bool success = Farm.Service.HarvestAnimal(Profile.Type, id);
            Notify(success ? "Đã nhập thịt vào kho" : "Không đủ chỗ trong kho");
            SyncSelection();
        }

        private void HarvestAll()
        {
            bool success = Farm.Service.HarvestAllAdults(Profile.Type);
            Notify(success ? "Đã thu tất cả con trưởng thành" : "Không đủ chỗ trong kho");
            SyncSelection();
        }

        private void Notify(string message)
        {
            _notice = message;
            _noticeUntil = Time.unscaledTime + 2.5f;
        }

        public override void OnMenuClosed()
        {
            _noticeUntil = 0;
            _pointerDown = _dragging = _draggingThumb = false;
            _scrollTarget = _scroll;
            _scrollVelocity = 0;
        }
    }
}
