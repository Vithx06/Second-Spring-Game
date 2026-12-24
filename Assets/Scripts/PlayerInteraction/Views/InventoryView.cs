using System.Collections.Generic;
using SecondSpring.Domain.Inventory;
using UnityEngine.InputSystem;
using UnityEngine;

namespace SecondSpring.UnityGame
{
    public sealed class InventoryView : BuildingView
    {
        protected override string Title => "Nhà kho";

        private static readonly string[] WarehouseHelp =
        {
            "Kho dùng chung cho trồng trọt, chăn nuôi, chợ, giao đơn hàng và phần thưởng minigame.",
            "Giới hạn theo từng loại: hạt giống, thức ăn, phân bón tối đa 50 đơn vị; nông sản và sản phẩm động vật tối đa 100 đơn vị.",
            "Vật phẩm cùng loại được cộng dồn và tự ẩn khỏi danh sách khi số lượng về 0.",
            "Thu trứng, sữa và thưởng minigame có thể nhận một phần theo chỗ trống còn lại; phần dư vẫn được giữ lại.",
            "Thu cây, thịt, cá, mua bán và giao đơn yêu cầu đủ chỗ cho toàn bộ số lượng."
        };
        protected override string[] HelpItems => WarehouseHelp;

        private static readonly string[] Categories =
            { "Tất cả", "Giống cây", "Thức ăn", "Phân bón", "Nông sản", "Chăn nuôi" };

        private Inventory _inventory;
        private MinigameController _games;

        internal void Bind(Inventory inventory, MinigameController games)
        {
            _inventory = inventory;
            _games = games;
            _stockVersion = -1;
        }

        private int _stockVersion = -1;

        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private readonly List<ItemStack> _visible = new List<ItemStack>();

        private int _category = -1;
        private float _scroll;
        private float _scrollTarget;
        private float _velocity;
        private enum Gesture { None, Pan, Thumb }
        private Gesture _gesture;
        private Vector2 _pressPoint;
        private float _dragOffset;
        private float _cachedNameWidth = -1;
        private int _galleryNameSize = 13;

        private const int Columns = 3;
        private const float CategoryHeight = 28;
        private const float SectionGap = 8;
        private const float TrackWidth = 14;
        private const float CardGap = 8;
        private const float RowHeight = 72;

        private static Rect CategoryBar(Rect area) => new Rect(area.x, area.y, area.width, CategoryHeight);
        private static Rect Gallery(Rect area) => new Rect(area.x, area.y + CategoryHeight + SectionGap,
            area.width, area.height - CategoryHeight - SectionGap);

        private float ListHeight => ((_visible.Count + Columns - 1) / Columns) * RowHeight - CardGap;
        private static float CardWidth(Rect area) => (area.width - TrackWidth - CardGap * Columns) / Columns;
        private static Rect Track(Rect area) => new Rect(area.xMax - TrackWidth, area.y, TrackWidth, area.height);
        private float ThumbHeight(Rect area) =>
            Mathf.Clamp(area.height * area.height / Mathf.Max(1, ListHeight), 36, area.height);

        private void LoadIcons()
        {
            foreach (var icon in Resources.LoadAll<Sprite>("Items"))
                _sprites[icon.name] = icon;
        }

        private float _rewardNoticeUntil;
        private string _rewardNotice;

        protected override void DrawHeader(Rect area)
        {
            var games = _games;
            int pending = 0;
            foreach (var pair in games.Manager.PendingRewards) pending += pair.Value;

            bool showingNotice = Time.unscaledTime < _rewardNoticeUntil;
            if (pending == 0 && !showingNotice) return;

            var label = new Rect(area.x, area.y, area.width - 144, area.height);
            FarmGuiTheme.Label(label, showingNotice ? _rewardNotice : $"Thưởng chờ nhận: {pending}",
                13, true, TextAnchor.MiddleRight);
            var button = new Rect(area.xMax - 132, area.y + 5, 132, 32);
            if (pending > 0 && FarmGuiTheme.ActionButton(button, "Nhận vào kho"))
            {
                int received = games.ClaimAll();
                _rewardNotice = received == 0 ? "Kho đã đầy" : $"Đã nhận {received}, còn {pending - received}";
                _rewardNoticeUntil = Time.unscaledTime + 2;
            }
        }

        protected override void DrawContent(Rect area)
        {
            if (_stockVersion != _inventory.Version) Rebuild();
            if (_sprites.Count == 0) LoadIcons();
            DrawCategories(CategoryBar(area));
            DrawGallery(Gallery(area));
        }

        private void DrawCategories(Rect area)
        {
            const float gap = 6;
            float width = (area.width - gap * (Categories.Length - 1)) / Categories.Length;
            for (int i = 0; i < Categories.Length; i++)
            {
                int categoryIndex = i - 1;
                var rect = new Rect(area.x + i * (width + gap), area.y, width, area.height);
                if (FarmGuiTheme.ActionButton(rect, Categories[i], _category == categoryIndex, fontSize: 11)
                    && _category != categoryIndex)
                {
                    _category = categoryIndex;
                    Rebuild();
                }
            }
        }

        private void DrawGallery(Rect area)
        {
            if (_visible.Count == 0)
            {
                FarmGuiTheme.Surface(area);
                FarmGuiTheme.Message(area, "Kho đang trống");
                return;
            }

            float cardWidth = CardWidth(area);
            float limit = ListHeight - area.height;
            if (limit > 0)
            {
                var track = Track(area);
                float thumb = ThumbHeight(area);
                float top = track.y + (track.height - thumb) * _scroll / limit;
                FarmGuiTheme.Fill(new Rect(track.center.x - 2, track.y, 4, track.height),
                    new Color32(231, 214, 192, 255), 2);
                FarmGuiTheme.Fill(new Rect(track.center.x - 3, top, 6, thumb),
                    _gesture == Gesture.Thumb ? new Color32(132, 94, 61, 255) : new Color32(175, 141, 102, 255), 3);
            }

            float textWidth = cardWidth - 60;
            if (!Mathf.Approximately(_cachedNameWidth, textWidth))
            {
                _cachedNameWidth = textWidth;
                var names = new List<string>(_visible.Count);
                foreach (var stack in _visible)
                    names.Add(stack.Item.Name);
                _galleryNameSize = FarmGuiTheme.FitSingleLineSize(names, textWidth, maxSize: 14, minSize: 9, bold: true);
            }

            GUI.BeginGroup(area);
            try
            {
                for (int i = 0; i < _visible.Count; i++)
                {
                    int row = i / Columns;
                    int col = i % Columns;
                    float y = row * RowHeight - _scroll;
                    if (y >= area.height || y + RowHeight <= 0) continue;

                    var card = new Rect(col * (cardWidth + CardGap), y, cardWidth, RowHeight - CardGap);
                    var stack = _visible[i];
                    var item = stack.Item;
                    int capacity = _inventory.GetMaxQuantity(item.Type);
                    FarmGuiTheme.Surface(card);
                    DrawIcon(new Rect(card.x + 8, y + 12, 40, 40), item.Type.ToString());

                    float textX = card.x + 54;
                    FarmGuiTheme.SingleLineFixedLabel(new Rect(textX, y + 10, textWidth, 20),
                        item.Name, _galleryNameSize, bold: true);

                    float ratio = Mathf.Clamp01((float)stack.Quantity / capacity);
                    Color qtyColor = ratio >= 1f
                        ? new Color32(196, 98, 72, 255)
                        : ratio >= 0.85f
                            ? new Color32(196, 134, 46, 255)
                            : new Color32(120, 96, 72, 255);
                    FarmGuiTheme.ColoredLabel(new Rect(textX, y + 31, textWidth, 16),
                        stack.Quantity + " / " + capacity, qtyColor, 12, ratio >= 0.85f);

                    var bar = new Rect(textX, y + 51, textWidth - 2, 5);
                    FarmGuiTheme.Fill(bar, new Color32(230, 214, 192, 255), 2.5f);
                    if (ratio > 0f)
                        FarmGuiTheme.Fill(new Rect(bar.x, bar.y, Mathf.Max(5, bar.width * ratio), bar.height),
                            CapacityColor(ratio), 2.5f);
                }
            }
            finally
            {
                GUI.EndGroup();
            }
        }

        private static Color CapacityColor(float ratio)
        {
            if (ratio >= 1f) return new Color32(196, 98, 72, 255);
            if (ratio >= 0.85f) return new Color32(218, 157, 68, 255);
            return new Color32(126, 173, 76, 255);
        }

        public override void UpdateInput()
        {
            var mouse = Mouse.current;
            if (mouse == null || _visible.Count == 0) return;

            var area = Gallery(FarmGuiTheme.ContentArea);
            var point = FarmGuiTheme.WindowPoint(mouse.position.ReadValue());
            float limit = Mathf.Max(0, ListHeight - area.height);
            float thumb = ThumbHeight(area);
            float travel = area.height - thumb;

            if (limit > 0 && FarmGuiTheme.Pressed(area))
            {
                _velocity = 0;
                _scrollTarget = _scroll;
                if (Track(area).Contains(point))
                {
                    float offset = point.y - area.y - travel * _scroll / limit;
                    _dragOffset = offset >= 0 && offset <= thumb ? offset : thumb / 2;
                    _gesture = Gesture.Thumb;
                }
                else
                {
                    _gesture = Gesture.Pan;
                    _pressPoint = point;
                    _dragOffset = _scroll;
                }
            }

            if (_gesture != Gesture.None)
            {
                if (_gesture == Gesture.Thumb && travel > 0)
                    _scroll = Mathf.Clamp01((point.y - area.y - _dragOffset) / travel) * limit;
                else if (_gesture == Gesture.Pan)
                    _scroll = Mathf.Clamp(_dragOffset + _pressPoint.y - point.y, 0, limit);
                _scrollTarget = _scroll;
                if (!mouse.leftButton.isPressed)
                    _gesture = Gesture.None;
                return;
            }

            if (limit <= 0) return;
            if (FarmGuiTheme.ContainsPointer(point))
            {
                float ticks = mouse.scroll.ReadValue().y;
                if (InputSystem.settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange
                    && UnityEngine.Application.platform is RuntimePlatform.WindowsEditor or RuntimePlatform.WindowsPlayer)
                    ticks /= 120f;
                _scrollTarget = Mathf.Clamp(_scrollTarget - ticks * 60f, 0, limit);
            }
            _scroll = Mathf.SmoothDamp(_scroll, _scrollTarget, ref _velocity, 0.085f,
                Mathf.Infinity, Time.unscaledDeltaTime);
        }

        public override void OnMenuClosed()
        {
            _rewardNoticeUntil = 0;
            _gesture = Gesture.None;
            _scrollTarget = _scroll;
            _velocity = 0;
        }

        private void DrawIcon(Rect area, string iconName)
        {
            if (!_sprites.TryGetValue(iconName, out var sprite))
            {
                FarmGuiTheme.Label(area, "?", 13, true, TextAnchor.MiddleCenter);
                return;
            }

            Rect source = sprite.rect;
            Texture2D texture = sprite.texture;
            float scale = Mathf.Min(area.width / source.width, area.height / source.height);
            var destination = new Rect(area.center.x - source.width * scale / 2,
                area.center.y - source.height * scale / 2, source.width * scale, source.height * scale);
            var uv = new Rect(source.x / texture.width, source.y / texture.height,
                source.width / texture.width, source.height / texture.height);
            GUI.DrawTextureWithTexCoords(destination, texture, uv, true);
        }

        private void Rebuild()
        {
            _stockVersion = _inventory.Version;
            _visible.Clear();
            foreach (var stack in _inventory.GetItems())
                if (_category < 0 || (int)stack.Item.Category == _category)
                    _visible.Add(stack);
            _visible.Sort((a, b) =>
            {
                int group = a.Item.Category.CompareTo(b.Item.Category);
                return group != 0 ? group : a.Item.Type.CompareTo(b.Item.Type);
            });
            _cachedNameWidth = -1;
            _scroll = _scrollTarget = _velocity = 0;
            _gesture = Gesture.None;
        }
    }
}
