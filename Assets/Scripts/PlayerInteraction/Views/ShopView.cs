using SecondSpring.Domain.Animals;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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

        private sealed class Product
        {
            public readonly int Category;
            public readonly string Name;
            public readonly int Buy;
            public readonly int Sell;
            public readonly string Icon;
            public readonly AnimalType? Species;

            public Product(int category, string name, int buy, int sell, string icon, AnimalType? species = null)
            {
                Category = category;
                Name = name;
                Buy = buy;
                Sell = sell;
                Icon = icon;
                Species = species;
            }
        }

        private static readonly string[] Categories =
            { "Giống cây", "Con giống", "Thức ăn", "Phân bón", "Nông sản", "Chăn nuôi" };

        private static readonly Product[] Catalog =
        {
            new Product(0, "Hạt lúa", 10, 0, "Seed_Rice"),
            new Product(0, "Hạt ngô", 15, 0, "Seed_Corn"),
            new Product(0, "Giống mía", 20, 0, "Seed_Sugarcane"),
            new Product(0, "Giống dâu tây", 60, 0, "Seed_Strawberry"),
            new Product(0, "Cây giống táo", 120, 0, "Seed_Apple"),
            new Product(0, "Cây giống cam", 120, 0, "Seed_Orange"),
            new Product(0, "Giống hoa hồng", 20, 0, "Seed_Rose"),
            new Product(0, "Giống hoa lan", 35, 0, "Seed_Orchid"),
            new Product(1, "Gà con", 20, 0, "Chicken_Young", AnimalType.Chicken),
            new Product(1, "Vịt con", 25, 0, "Duck_Young", AnimalType.Duck),
            new Product(1, "Bê", 200, 0, "Cow_Young", AnimalType.Cow),
            new Product(1, "Lợn con", 100, 0, "Pig_Young", AnimalType.Pig),
            new Product(1, "Cá giống", 10, 0, "Fish_Young", AnimalType.Fish),
            new Product(2, "Thức ăn gia cầm", 5, 0, "PoultryFeed"),
            new Product(2, "Thức ăn gia súc", 5, 0, "LivestockFeed"),
            new Product(2, "Thức ăn cho cá", 5, 0, "FishFeed"),
            new Product(3, "Phân năng suất", 5, 0, "FertilizerYield"),
            new Product(3, "Phân chín nhanh", 5, 0, "FertilizerSpeed"),
            new Product(4, "Lúa", 0, 8, "Product_Rice"),
            new Product(4, "Ngô", 0, 12, "Product_Corn"),
            new Product(4, "Mía", 0, 16, "Product_Sugarcane"),
            new Product(4, "Dâu tây", 0, 14, "Product_Strawberry"),
            new Product(4, "Táo", 0, 20, "Product_Apple"),
            new Product(4, "Cam", 0, 20, "Product_Orange"),
            new Product(4, "Hoa hồng", 0, 18, "Product_Rose"),
            new Product(4, "Hoa lan", 0, 30, "Product_Orchid"),
            new Product(5, "Trứng gà", 0, 5, "ChickenEgg"),
            new Product(5, "Trứng vịt", 0, 7, "DuckEgg"),
            new Product(5, "Sữa bò", 0, 18, "Milk"),
            new Product(5, "Thịt gà", 0, 70, "ChickenMeat"),
            new Product(5, "Thịt vịt", 0, 85, "DuckMeat"),
            new Product(5, "Thịt bò", 0, 250, "Beef"),
            new Product(5, "Thịt lợn", 0, 150, "Pork"),
            new Product(5, "Thịt cá", 0, 20, "FishMeat")
        };

        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private Sprite _coin;
        private readonly List<Product> _visible = new List<Product>();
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

        protected override void Awake()
        {
            base.Awake();
            Rebuild();
        }

        private void LoadIcons()
        {
            foreach (var icon in Resources.LoadAll<Sprite>("Market"))
                _sprites[icon.name] = icon;
            _sprites.TryGetValue("GoldCoin", out _coin);
            foreach (var item in Catalog)
                if (!_sprites.ContainsKey(item.Icon))
                    Debug.LogError($"Missing market sprite: {item.Icon}", this);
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
            // Dùng đơn hàng mẫu trong ngày trong khi chờ kết nối với mô hình kho đồ và đơn hàng.
            Product eggs = System.Array.Find(Catalog, item => item.Icon == "ChickenEgg");
            const int amount = 10;
            var card = new Rect(area.center.x - 210, area.center.y - 106, 420, 212);
            FarmGuiTheme.Surface(card);
            FarmGuiTheme.Label(new Rect(card.x, card.y + 12, card.width, 32),
                "Đơn hàng hôm nay", 18, true, TextAnchor.MiddleCenter);
            DrawIcon(new Rect(card.x + 54, card.y + 53, 82, 82), eggs);
            FarmGuiTheme.Label(new Rect(card.x + 164, card.y + 58, 220, 32),
                eggs.Name + " × " + amount, 17, true);
            FarmGuiTheme.Label(new Rect(card.x + 164, card.y + 94, 220, 26),
                "Tiền thưởng: " + 2 * amount * eggs.Sell + " $", 15);
            if (FarmGuiTheme.ActionButton(new Rect(card.center.x - 90, card.yMax - 56, 180, 38),
                Time.unscaledTime < _feedbackUntil ? "Đang phát triển" : "Giao hàng", true, fontSize: 14))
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
                var names = new List<string>(Catalog.Length);
                foreach (var product in Catalog)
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
                    Product item = _visible[i];
                    FarmGuiTheme.Surface(card, _selected == i);
                    DrawIcon(new Rect(card.x + 8, y + 13, 42, 42), item);
                    float textX = card.x + 56;
                    FarmGuiTheme.SingleLineFixedLabel(new Rect(textX, y + 13, textWidth, 24),
                        item.Name, _galleryNameSize, bold: true);
                    FarmGuiTheme.Label(new Rect(textX, y + 37, textWidth, 18),
                        Price(item) + " $", 13);
                }
            }
            finally
            {
                GUI.EndGroup();
            }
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
            Product item = _visible[_selected];
            float x = area.x + 12;
            float width = area.width - 24;
            DrawIcon(new Rect(area.center.x - 43, area.y + 10, 86, 86), item);
            FarmGuiTheme.Label(new Rect(x, area.y + 98, width, 32), item.Name, 15, true, TextAnchor.MiddleCenter);
            FarmGuiTheme.Label(new Rect(x, area.y + 130, width, 21), Price(item) + " $", 13,
                false, TextAnchor.MiddleCenter);

            Color outline = new Color32(201, 155, 103, 255);
            Color pale = new Color32(255, 249, 237, 255);
            Color buttonFill = new Color32(252, 229, 190, 255);
            FarmGuiTheme.Fill(new Rect(x, area.y + 157, width, 1), new Color32(223, 204, 177, 255));
            float quantityY = area.y + 168;
            const float stepWidth = 26;
            float stepperWidth = 78;
            var stepper = new Rect(area.xMax - 12 - stepperWidth, quantityY, stepperWidth, 30);
            FarmGuiTheme.Label(new Rect(x, quantityY, width - stepperWidth - 4, 30),
                "Số lượng", 12, true);
            FarmGuiTheme.Fill(stepper, outline, 8);
            FarmGuiTheme.Fill(new Rect(stepper.x + 1, stepper.y + 1, stepper.width - 2, 28), pale, 7);
            var minus = new Rect(stepper.x, stepper.y, stepWidth, 30);
            var plus = new Rect(stepper.xMax - stepWidth, stepper.y, stepWidth, 30);
            DrawStepperButton(minus, "−", _quantity > 1, outline, buttonFill);
            DrawStepperButton(plus, "+", _quantity < 99, outline, buttonFill);
            if (_quantity > 1 && FarmGuiTheme.Pressed(minus))
                _quantity--;
            FarmGuiTheme.Label(new Rect(minus.xMax, quantityY, stepperWidth - 2 * stepWidth, 30), _quantity.ToString(),
                14, true, TextAnchor.MiddleCenter);
            if (_quantity < 99 && FarmGuiTheme.Pressed(plus))
                _quantity++;

            float totalY = area.y + 208;
            FarmGuiTheme.Label(new Rect(x, totalY, 56, 28), "Tổng tiền", 11, true);
            if (_coin != null)
                GUI.DrawTexture(new Rect(area.xMax - 98, totalY + 1, 26, 26), _coin.texture, ScaleMode.ScaleToFit, true);
            FarmGuiTheme.ColoredLabel(new Rect(area.xMax - 74, totalY, 62, 28),
                (Price(item) * _quantity).ToString("N0") + " $", new Color32(179, 90, 21, 255),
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

        private string Trade(Product item)
        {
            var farm = FarmHud.Instance.Animals;
            if (item.Species.HasValue && !Selling)
            {
                return farm.Purchases.BuyAnimal(item.Species.Value, _quantity, item.Buy) switch
                {
                    AnimalPurchaseResult.Success => "Đã mua " + _quantity + " con",
                    AnimalPurchaseResult.PenFull => "Không đủ chỗ",
                    AnimalPurchaseResult.NotEnoughMoney => "Không đủ tiền",
                    AnimalPurchaseResult.InvalidQuantity => "Sai số lượng",
                    _ => "Không thể mua"
                };
            }

            if (item.Category == 2 && !Selling)
            {
                if (farm.Store.Balance < _quantity * item.Buy) return "Không đủ tiền";
                return farm.Store.BuyFeed(item.Icon, _quantity, item.Buy) ? "Đã mua thức ăn" : "Kho không đủ chỗ";
            }

            if (item.Category == 5 && Selling)
                return farm.Store.SellProduct(item.Icon, _quantity, item.Sell) ? "Đã bán" : "Không đủ hàng";

            return "Đang phát triển";
        }

        private static void DrawStepperButton(Rect rect, string sign, bool enabled, Color outline, Color fill)
        {
            FarmGuiTheme.Fill(rect, outline, 8);
            FarmGuiTheme.Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), fill, 7);
            FarmGuiTheme.Label(rect, sign, 18, true, TextAnchor.MiddleCenter, !enabled);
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

        private void DrawIcon(Rect area, Product item)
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

        private int Price(Product item)
        {
            return Selling ? item.Sell : item.Buy;
        }

        private void Rebuild()
        {
            _visible.Clear();
            foreach (var item in Catalog)
                if ((_category < 0 || item.Category == _category) && Price(item) > 0)
                    _visible.Add(item);
            _selected = 0;
            _quantity = 1;
            _scroll = _scrollTarget = _velocity = 0;
            _gesture = Gesture.None;
            _feedbackUntil = 0;
        }
    }
}
