using System.Collections.Generic;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Trading;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Inventory;
using UnityEngine.InputSystem;
using UnityEngine;

namespace SecondSpring.UnityGame
{
    public sealed class ShopView : BuildingView
    {
        protected override string Title => "Chợ";

        private static readonly string[] MarketHelp =
        {
            "Vật phẩm mua sẽ vào Nhà kho; con giống đưa thẳng vào chuồng hoặc ao tương ứng.",
            "Giống cây, phân bón, thức ăn và con giống chỉ mua; nông sản và sản phẩm chăn nuôi chỉ bán (không bán vật nuôi sống).",
            "Giao dịch chỉ thành công khi đủ tiền và đủ chỗ chứa; nếu thiếu sẽ hoàn nguyên toàn bộ.",
            "Mỗi ngày có 1 đơn hàng yêu cầu 10 đơn vị cùng loại, giao đủ 1 lần nhận thưởng 2 × 10 × giá bán lẻ.",
            "Qua ngày mới, đơn chưa giao sẽ hết hạn (không phạt) và được thay bằng đơn mới."
        };
        protected override string[] HelpItems => MarketHelp;

        private static readonly string[] Categories =
            { "Giống cây", "Con giống", "Thức ăn", "Phân bón", "Nông sản", "Chăn nuôi" };

        private readonly struct ShopRow
        {
            public readonly ItemDefinition Definition;
            public readonly AnimalType? Species;
            public readonly int Category;
            public readonly string Name;
            public readonly string Icon;
            public readonly int Price;

            public ShopRow(ShopOffer offer, bool selling)
            {
                Definition = offer.Item;
                Species = null;
                Category = Definition.Category == ItemCategory.Seed ? 0 : (int)Definition.Category + 1;
                Name = Definition.Name;
                Icon = Definition.Type.ToString();
                Price = selling ? offer.SellPrice : offer.BuyPrice;
            }

            public ShopRow(AnimalType species, int price)
            {
                Definition = null;
                Species = species;
                Category = 1;
                Name = species switch
                {
                    AnimalType.Chicken => "Gà con",
                    AnimalType.Duck => "Vịt con",
                    AnimalType.Cow => "Bê",
                    AnimalType.Pig => "Lợn con",
                    AnimalType.Fish => "Cá giống",
                    _ => throw new System.ArgumentOutOfRangeException(nameof(species))
                };
                Icon = species + "_Young";
                Price = price;
            }
        }

        private ShopFacade _shop;
        private IInventory _inventory;
        private IAnimalQuery _animals;

        internal void Bind(ShopFacade shop, IInventory inventory, IAnimalQuery animals)
        {
            _shop = shop;
            _inventory = inventory;
            _animals = animals;
            Rebuild();
        }

        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private Sprite _coin;
        private readonly List<ShopRow> _visible = new List<ShopRow>();
        private enum Tab { Buy, Sell, Orders }
        private static readonly string[] Tabs = { "Mua", "Bán", "Đơn hàng" };
        private Tab _tab;
        private bool Selling => _tab == Tab.Sell;
        private int _category = -1;
        private float _scroll;
        private float _velocity;
        private const float TrackWidth = 14;
        private const float SidebarWidth = 92;
        private const float DetailsWidth = 164;
        private const float Gap = 6;
        private static Rect Gallery(Rect area) => new Rect(area.x + SidebarWidth + Gap, area.y,
            area.width - SidebarWidth - DetailsWidth - 2 * Gap, area.height);
        private float ListHeight => ((_visible.Count + 1) / 2) * RowHeight - 8;
        private static float CardWidth(Rect area) => (area.width - TrackWidth - 8) / 2;
        private static Rect Track(Rect area) => new Rect(area.xMax - TrackWidth, area.y, TrackWidth, area.height);
        private float ThumbHeight(Rect area) => Mathf.Clamp(area.height * area.height / Mathf.Max(1, ListHeight), 42, area.height);
        private enum Gesture { None, Press, Pan, Thumb }
        private Gesture _gesture;
        private Vector2 _pressPoint;
        private float _scrollTarget;
        private const float RowHeight = 76;
        private float _dragOffset;
        private int _selected;
        private int _quantity = 1;
        private float _feedbackUntil;
        private string _feedback;
        private float _cachedNameWidth = -1;
        private int _galleryNameSize = 12;

        private void LoadIcons()
        {
            foreach (var icon in Resources.LoadAll<Sprite>("Items"))
                _sprites[icon.name] = icon;
            _sprites.TryGetValue("GoldCoin", out _coin);
        }

        protected override void DrawHeader(Rect area)
        {
            const float gap = 10;
            float width = (area.width - 2 * gap) / 3;
            for (int i = 0; i < Tabs.Length; i++)
            {
                var tab = new Rect(area.x + i * (width + gap), area.y, width, area.height);
                if (FarmGuiTheme.ActionButton(tab, Tabs[i], _tab == (Tab)i, fontSize: 16)
                    && _tab != (Tab)i)
                {
                    _tab = (Tab)i;
                    _category = -1;
                    Rebuild();
                }
                if (_tab == (Tab)i)
                    FarmGuiTheme.Fill(new Rect(tab.center.x - 22, tab.yMax - 6, 44, 3),
                        new Color32(147, 97, 51, 255), 1.5f);
            }
        }

        protected override void DrawContent(Rect area)
        {
            if (_sprites.Count == 0) LoadIcons();
            if (_tab == Tab.Orders)
            {
                DrawOrder(area);
                return;
            }
            var sidebar = new Rect(area.x, area.y, SidebarWidth, area.height);
            var details = new Rect(area.xMax - DetailsWidth, area.y, DetailsWidth, area.height);
            DrawCategories(sidebar);
            DrawGallery(Gallery(area));
            DrawDetails(details);
        }

        private void DrawOrder(Rect area)
        {
            var shop = _shop;
            var order = shop.GetDailyOrder();
            var product = new ShopRow(shop.FindOffer(order.ItemType), true);
            const int amount = DailyOrder.RequiredQuantity;
            int owned = _inventory.GetQuantity(order.ItemType);
            var card = new Rect(area.center.x - 210, area.center.y - 106, 420, 212);
            FarmGuiTheme.Surface(card);
            FarmGuiTheme.Label(new Rect(card.x, card.y + 12, card.width, 32),
                "Đơn hàng hôm nay", 18, true, TextAnchor.MiddleCenter);
            DrawIcon(new Rect(card.x + 54, card.y + 53, 82, 82), product);
            FarmGuiTheme.Label(new Rect(card.x + 164, card.y + 54, 220, 28),
                product.Name + " × " + amount, 17, true);
            FarmGuiTheme.Label(new Rect(card.x + 164, card.y + 84, 220, 24),
                "Tiền thưởng: " + order.RewardAmount + " $", 15);
            FarmGuiTheme.ColoredLabel(new Rect(card.x + 164, card.y + 110, 220, 20),
                "Trong kho: " + owned + " / " + amount,
                owned >= amount ? new Color32(84, 134, 44, 255) : new Color32(150, 129, 107, 255),
                12, owned >= amount);
            if (FarmGuiTheme.ActionButton(new Rect(card.center.x - 90, card.yMax - 56, 180, 38),
                order.IsCompleted ? "Đã giao hôm nay" : Time.unscaledTime < _feedbackUntil ? "Chưa đủ hàng" : "Giao hàng",
                true, enabled: !order.IsCompleted, fontSize: 14) && shop.CompleteDailyOrder() != TradeResult.Success)
                _feedbackUntil = Time.unscaledTime + 1.5f;
        }

        private void DrawCategories(Rect area)
        {
            float y = area.y;
            for (int i = -1; i < Categories.Length; i++)
            {
                if (i >= 0 && (i >= 4) != Selling) continue;
                if (FarmGuiTheme.ActionButton(new Rect(area.x, y, area.width, 34),
                    i < 0 ? "Tất cả" : Categories[i], _category == i))
                {
                    _category = i;
                    Rebuild();
                }
                y += 42;
            }
        }

        private void DrawGallery(Rect area)
        {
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

            float textWidth = cardWidth - 62;
            if (!Mathf.Approximately(_cachedNameWidth, textWidth))
            {
                _cachedNameWidth = textWidth;
                var names = new List<string>(_visible.Count);
                foreach (var product in _visible)
                    names.Add(product.Name);
                _galleryNameSize = FarmGuiTheme.FitSingleLineSize(names, textWidth, maxSize: 14, minSize: 9, bold: true);
            }

            GUI.BeginGroup(area);
            try
            {
                for (int i = 0; i < _visible.Count; i++)
                {
                    float y = i / 2 * RowHeight - _scroll;
                    if (y >= area.height || y + RowHeight <= 0) continue;
                    var card = new Rect(i % 2 * (cardWidth + 8), y, cardWidth, RowHeight - 8);
                    ShopRow item = _visible[i];
                    FarmGuiTheme.Surface(card, _selected == i);
                    DrawIcon(new Rect(card.x + 8, y + 13, 42, 42), item);
                    float textX = card.x + 56;
                    FarmGuiTheme.SingleLineFixedLabel(new Rect(textX, y + 13, textWidth, 24),
                        item.Name, _galleryNameSize, bold: true);
                    FarmGuiTheme.Label(new Rect(textX, y + 37, textWidth - 36, 18),
                        item.Price + " $", 13);
                    int owned = OwnedCount(item);
                    var badge = new Rect(card.xMax - 40, y + 38, 34, 16);
                    if (owned > 0)
                    {
                        FarmGuiTheme.Fill(badge, new Color32(209, 185, 152, 255), 8);
                        FarmGuiTheme.Fill(new Rect(badge.x + 1, badge.y + 1, badge.width - 2, badge.height - 2),
                            new Color32(240, 226, 203, 255), 7);
                        FarmGuiTheme.ColoredLabel(badge, "x" + owned,
                            new Color32(126, 88, 54, 255), 10, true, TextAnchor.MiddleCenter);
                    }
                    else
                    {
                        FarmGuiTheme.ColoredLabel(badge, "x0",
                            new Color32(174, 156, 136, 255), 10, false, TextAnchor.MiddleRight);
                    }
                }
            }
            finally
            {
                GUI.EndGroup();
            }
        }

        private int OwnedCount(ShopRow item)
        {
            if (item.Definition != null)
                return _inventory.GetQuantity(item.Definition.Type);
            return item.Species.HasValue
                ? _animals.GetOwnedCount(item.Species.Value)
                : 0;
        }

        public override void UpdateInput()
        {
            var mouse = Mouse.current;
            if (_tab == Tab.Orders || mouse == null) return;

            var area = Gallery(FarmGuiTheme.ContentArea);
            var point = FarmGuiTheme.WindowPoint(mouse.position.ReadValue());
            float limit = Mathf.Max(0, ListHeight - area.height);
            float thumb = ThumbHeight(area);
            float travel = area.height - thumb;

            // Chỉ ghi nhận lần nhấn đầu tiên. Tiếp tục theo dõi con trỏ ngay cả khi nó ra ngoài rãnh trượt.
            if (FarmGuiTheme.Pressed(area))
            {
                _velocity = 0;
                _scrollTarget = _scroll;
                if (limit > 0 && Track(area).Contains(point))
                {
                    float offset = point.y - area.y - travel * _scroll / limit;
                    _dragOffset = offset >= 0 && offset <= thumb ? offset : thumb / 2;
                    _gesture = Gesture.Thumb;
                }
                else
                {
                    _gesture = Gesture.Press;
                    _pressPoint = point;
                    _dragOffset = _scroll;
                }
            }

            if (_gesture != Gesture.None)
            {
                if (_gesture == Gesture.Press && (point - _pressPoint).sqrMagnitude > 16)
                    _gesture = Gesture.Pan;
                if (_gesture == Gesture.Thumb && travel > 0)
                    _scroll = Mathf.Clamp01((point.y - area.y - _dragOffset) / travel) * limit;
                else if (_gesture == Gesture.Pan)
                    _scroll = Mathf.Clamp(_dragOffset + _pressPoint.y - point.y, 0, limit);
                _scrollTarget = _scroll;
                if (!mouse.leftButton.isPressed)
                {
                    if (_gesture == Gesture.Press && area.Contains(point))
                        SelectCard(_pressPoint - area.position, CardWidth(area));
                    _gesture = Gesture.None;
                }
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
            _gesture = Gesture.None;
            _scrollTarget = _scroll;
            _velocity = 0;
        }

        private void SelectCard(Vector2 local, float width)
        {
            float y = local.y + _scroll;
            int column = local.x >= width + 8 ? 1 : 0;
            int index = Mathf.FloorToInt(y / RowHeight) * 2 + column;
            if (local.x - column * (width + 8) >= width || y % RowHeight >= RowHeight - 8
                || index >= _visible.Count) return;
            _selected = index;
            _quantity = 1;
            _feedbackUntil = 0;
        }

        private void DrawDetails(Rect area)
        {
            FarmGuiTheme.Surface(area);
            if (_visible.Count == 0) return;
            ShopRow item = _visible[_selected];
            float x = area.x + 12;
            float width = area.width - 24;
            DrawIcon(new Rect(area.center.x - 38, area.y + 8, 76, 76), item);
            FarmGuiTheme.Label(new Rect(x, area.y + 88, width, 26), item.Name, 15, true, TextAnchor.MiddleCenter);
            FarmGuiTheme.Label(new Rect(x, area.y + 114, width, 20), item.Price + " $", 13,
                false, TextAnchor.MiddleCenter);

            Color outline = new Color32(201, 155, 103, 255);
            Color pale = new Color32(255, 249, 237, 255);
            Color buttonFill = new Color32(252, 229, 190, 255);
            FarmGuiTheme.Fill(new Rect(x, area.y + 139, width, 1), new Color32(223, 204, 177, 255));
            float quantityY = area.y + 148;
            const float stepWidth = 26;
            float stepperWidth = 78;
            var stepper = new Rect(area.xMax - 12 - stepperWidth, quantityY, stepperWidth, 28);
            FarmGuiTheme.Label(new Rect(x, quantityY, width - stepperWidth - 4, 28),
                "Số lượng", 12, true);
            FarmGuiTheme.Fill(stepper, outline, 8);
            FarmGuiTheme.Fill(new Rect(stepper.x + 1, stepper.y + 1, stepper.width - 2, 26), pale, 7);
            var minus = new Rect(stepper.x, stepper.y, stepWidth, 28);
            var plus = new Rect(stepper.xMax - stepWidth, stepper.y, stepWidth, 28);
            DrawStepperButton(minus, "−", _quantity > 1, outline, buttonFill);
            DrawStepperButton(plus, "+", _quantity < 99, outline, buttonFill);
            if (_quantity > 1 && FarmGuiTheme.Pressed(minus))
                _quantity--;
            FarmGuiTheme.Label(new Rect(minus.xMax, quantityY, stepperWidth - 2 * stepWidth, 28), _quantity.ToString(),
                14, true, TextAnchor.MiddleCenter);
            if (_quantity < 99 && FarmGuiTheme.Pressed(plus))
                _quantity++;

            float quickY = area.y + 182;
            const float quickGap = 6;
            float quickWidth = (width - quickGap) / 2;
            var minus10 = new Rect(x, quickY, quickWidth, 24);
            var plus10 = new Rect(x + quickWidth + quickGap, quickY, quickWidth, 24);
            if (DrawQuickStepButton(minus10, "−10", _quantity > 1, outline, buttonFill))
                _quantity = Mathf.Max(1, _quantity - 10);
            if (DrawQuickStepButton(plus10, "+10", _quantity < 99, outline, buttonFill))
                _quantity = Mathf.Min(99, _quantity + 10);

            float totalY = area.y + 218;
            FarmGuiTheme.Label(new Rect(x, totalY, 56, 28), "Tổng tiền", 11, true);
            if (_coin != null)
                GUI.DrawTexture(new Rect(area.xMax - 98, totalY + 1, 26, 26), _coin.texture, ScaleMode.ScaleToFit, true);
            FarmGuiTheme.ColoredLabel(new Rect(area.xMax - 74, totalY, 62, 28),
                (item.Price * _quantity).ToString("N0") + " $", new Color32(179, 90, 21, 255),
                14, true, TextAnchor.MiddleRight);
            var action = new Rect(x, area.yMax - 49, width, 36);
            FarmGuiTheme.Fill(action, new Color32(77, 122, 39, 255), 10);
            FarmGuiTheme.Fill(new Rect(action.x + 2, action.y + 2, action.width - 4, action.height - 5),
                new Color32(118, 168, 65, 255), 8);
            bool feedback = Time.unscaledTime < _feedbackUntil;
            if (!feedback) DrawCart(new Rect(action.x + 17, action.y + 9, 19, 18));
            FarmGuiTheme.ColoredLabel(feedback ? action : new Rect(action.x + 30, action.y, action.width - 36, action.height - 2),
                feedback ? _feedback : (Selling ? "Bán hàng" : "Mua hàng"),
                Color.white, feedback ? 12 : 14, true, TextAnchor.MiddleCenter);
            if (FarmGuiTheme.Pressed(action))
            {
                _feedback = Trade(item);
                _feedbackUntil = Time.unscaledTime + 1.5f;
            }
        }

        private string Trade(ShopRow item)
        {
            var shop = _shop;
            var result = item.Species.HasValue ? shop.BuyAnimal(item.Species.Value, _quantity)
                : Selling ? shop.Sell(item.Definition.Type, _quantity) : shop.Buy(item.Definition.Type, _quantity);
            return result switch
            {
                TradeResult.Success => Selling ? "Đã bán" : item.Species.HasValue ? "Đã mua " + _quantity + " con" : "Đã mua",
                TradeResult.PenFull => "Không đủ chỗ",
                TradeResult.InventoryFull => "Kho không đủ chỗ",
                TradeResult.NotEnoughMoney => "Không đủ tiền",
                TradeResult.NotEnoughItems => "Không đủ hàng",
                TradeResult.InvalidQuantity => "Sai số lượng",
                _ => "Không thể giao dịch"
            };
        }

        private static void DrawStepperButton(Rect rect, string sign, bool enabled, Color outline, Color fill)
        {
            FarmGuiTheme.Fill(rect, outline, 8);
            FarmGuiTheme.Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), fill, 7);
            FarmGuiTheme.Label(rect, sign, 18, true, TextAnchor.MiddleCenter, !enabled);
        }

        private static bool DrawQuickStepButton(Rect rect, string text, bool enabled, Color outline, Color fill)
        {
            var mouse = Mouse.current;
            bool hover = enabled && mouse != null && rect.Contains(FarmGuiTheme.WindowPoint(mouse.position.ReadValue()));
            FarmGuiTheme.Fill(rect, outline, 7);
            FarmGuiTheme.Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
                !enabled ? new Color32(239, 225, 205, 255) : hover ? new Color32(246, 217, 171, 255) : fill, 6);
            FarmGuiTheme.Label(rect, text, 11, true, TextAnchor.MiddleCenter, !enabled);
            return enabled && FarmGuiTheme.Pressed(rect);
        }

        private static void DrawCart(Rect rect)
        {
            Color white = new Color32(255, 255, 244, 255);
            FarmGuiTheme.Fill(new Rect(rect.x, rect.y, 4, 2), white, 1);
            FarmGuiTheme.Fill(new Rect(rect.x + 4, rect.y + 2, 2, 11), white, 1);
            FarmGuiTheme.Fill(new Rect(rect.x + 5, rect.y + 3, 13, 2), white, 1);
            FarmGuiTheme.Fill(new Rect(rect.x + 16, rect.y + 4, 2, 7), white, 1);
            FarmGuiTheme.Fill(new Rect(rect.x + 6, rect.y + 10, 11, 2), white, 1);
            FarmGuiTheme.Fill(new Rect(rect.x + 7, rect.y + 14, 3, 3), white, 1.5f);
            FarmGuiTheme.Fill(new Rect(rect.x + 14, rect.y + 14, 3, 3), white, 1.5f);
        }

        private void DrawIcon(Rect area, ShopRow item)
        {
            if (!_sprites.TryGetValue(item.Icon, out var sprite))
            {
                FarmGuiTheme.Label(area, "?", 13, true, TextAnchor.MiddleCenter);
                return;
            }

            Rect source = sprite.rect;
            Texture2D texture = sprite.texture;
            float scale = Mathf.Min(area.width / source.width, area.height / source.height);
            if (item.Icon == "Fish_Young")
                scale *= 0.68f;
            var destination = new Rect(area.center.x - source.width * scale / 2,
                area.center.y - source.height * scale / 2, source.width * scale, source.height * scale);
            var uv = new Rect(source.x / texture.width, source.y / texture.height,
                source.width / texture.width, source.height / texture.height);
            if (item.Icon == "Fish_Young")
            {
                uv.x += uv.width;
                uv.width = -uv.width;
            }
            GUI.DrawTextureWithTexCoords(destination, texture, uv, true);
        }

        private void Rebuild()
        {
            _visible.Clear();
            void Add(ShopRow row)
            {
                if (_category < 0 || row.Category == _category) _visible.Add(row);
            }

            foreach (var offer in Selling ? _shop.GetSellOffers() : _shop.GetBuyOffers())
                Add(new ShopRow(offer, Selling));
            if (!Selling)
                foreach (var animal in _shop.GetAnimalPrices())
                    Add(new ShopRow(animal.Key, animal.Value));
            _visible.Sort((a, b) =>
            {
                int group = a.Category.CompareTo(b.Category);
                if (group != 0) return group;
                return a.Species.HasValue ? a.Species.Value.CompareTo(b.Species.Value)
                    : a.Definition.Type.CompareTo(b.Definition.Type);
            });
            _cachedNameWidth = -1;
            _selected = 0;
            _quantity = 1;
            _scroll = _scrollTarget = _velocity = 0;
            _gesture = Gesture.None;
            _feedbackUntil = 0;
        }
    }
}
