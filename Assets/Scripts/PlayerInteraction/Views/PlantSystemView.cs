using System.Collections.Generic;
using System.Linq;
using SecondSpring.Application.Interfaces;
using SecondSpring.Infrastructure.Persistence;
using UnityEngine;
using UnityEngine.InputSystem;
using static SecondSpring.UnityGame.FarmGuiTheme;
using PlotPreview = SecondSpring.UnityGame.PlantPlotView.PlotPreview;
using Phase = SecondSpring.UnityGame.PlantPlotView.PlotPreview.Phase;
using Boost = SecondSpring.UnityGame.PlantPlotView.PlotPreview.Boost;

namespace SecondSpring.UnityGame
{
    // Nhóm ô đất quản lý các ô có thể nhấp và thành phần hiển thị cây trồng bên dưới mỗi ô.
    public sealed class PlantSystemView : MonoBehaviour, IFarmPlotStorage
    {
        [SerializeField] private Sprite[] _plotSprites;
        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private readonly List<PlantPlotView> _tiles = new List<PlantPlotView>();
        private PlantPlotView _selected;
        private Camera _camera;
        private readonly HashSet<PlantPlotView> _visited = new HashSet<PlantPlotView>();
        private bool _dragging;
        private PlotPreview.Seed _dragSeed;
        private Vector2 _lastPointer;
        private PlotPreview Plot => _selected.Preview;
        public int TotalPlotCount => _tiles.Count;
        public int PlantedCropCount => _tiles.Count(t => t.Preview.Growing || t.Preview.State == Phase.Ripe);
        public int MatureCropCount => _tiles.Count(t => t.Preview.State == Phase.Ripe);

        private void Awake()
        {
            foreach (var sprite in _plotSprites) _sprites[sprite.name] = sprite;
            foreach (var icon in Resources.LoadAll<Sprite>("Market")) _sprites[icon.name] = icon;
            foreach (var collider in GetComponentsInChildren<BoxCollider2D>())
                _tiles.Add(new PlantPlotView(collider));
        }

        private void Update()
        {
            if (FarmHud.Instance == null) return;
            foreach (var tile in _tiles)
            {
                var state = tile.Preview.State;
                tile.Preview.Advance(FarmHud.Instance.DeltaHours);
                if (state != tile.Preview.State) tile.Refresh(_sprites);
            }
        }

        public void Close()
        {
            EndDrag();
            _selected = null;
        }

        private void OnDisable() => Close();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) EndDrag();
        }

        private void EndDrag()
        {
            _dragging = false;
            _dragSeed = null;
            _visited.Clear();
        }

        public FarmPlotSaveData[] CapturePlots() =>
            _tiles.Select(tile => tile.Preview.Capture(tile.Soil.name)).ToArray();

        public bool TryRestorePlots(FarmPlotSaveData[] plots)
        {
            if (plots == null || plots.Length != _tiles.Count) return false;
            var states = new Dictionary<string, PlotPreview>();
            foreach (var data in plots)
            {
                if (data == null || string.IsNullOrEmpty(data.Id) || states.ContainsKey(data.Id)) return false;
                var preview = PlotPreview.Restore(data);
                if (preview == null) return false;
                states.Add(data.Id, preview);
            }

            if (_tiles.Any(tile => !states.ContainsKey(tile.Soil.name))) return false;
            var original = _tiles.Select(tile => tile.Preview).ToArray();
            try
            {
                foreach (var tile in _tiles)
                {
                    tile.Preview = states[tile.Soil.name];
                    tile.Refresh(_sprites);
                }
                Close();
                return true;
            }
            catch (KeyNotFoundException)
            {
                for (int i = 0; i < _tiles.Count; i++) _tiles[i].Preview = original[i];
                foreach (var tile in _tiles) tile.Refresh(_sprites);
                return false;
            }
        }

        // Thửa ruộng đầu tiên bắt đầu ở mốc 16% của vùng nhìn sau khi căn chỉnh máy quay.
        private const float Width = 196;
        private float Scale => _camera.pixelRect.width / 1340f;
        private float Height => Plot.State == Phase.Ready ? 380 : Plot.Growing ? 352 : 210;
        // Đặt bảng thông tin che lên cối xay gió trang trí, phía trên chuồng vịt.
        private Vector2 Origin => new Vector2(_camera.pixelRect.x + 9 * Scale,
            Screen.height - _camera.pixelRect.yMax + 11 * Scale);
        private Vector2 PanelPoint(Vector2 point) =>
            (new Vector2(point.x, Screen.height - point.y) - Origin) / Scale;

        private static readonly Rect CloseRect = new Rect(154, 9, 32, 32);
        private static readonly Rect Primary = new Rect(12, 156, 172, 40);
        private static readonly Rect Water = new Rect(12, 195, 172, 39);
        private static Rect SeedRect(int i) => new Rect(12 + i % 2 * 89, 92 + i / 2 * 70, 83, 64);
        private static Rect BoostRect(int i) => new Rect(12, 264 + 40 * i, 172, 35);

        // BuildingMenuView chỉ gọi hàm này khi không có trình đơn nào chặn tương tác với màn hình bên dưới.
        public bool HandlePress(Camera camera, Vector2 pointer)
        {
            _camera = camera;
            if (_selected != null && new Rect(0, 0, Width, Height).Contains(PanelPoint(pointer)))
            {
                _lastPointer = pointer;
                PressButton(PanelPoint(pointer));
                if (_selected != null) _selected.Refresh(_sprites);
                return true;
            }

            _selected = TileAt(pointer);
            return _selected != null;
        }

        private PlantPlotView TileAt(Vector2 pointer)
        {
            Vector2 world = _camera.ScreenToWorldPoint(new Vector3(pointer.x, pointer.y, -_camera.transform.position.z));
            float nearest = float.PositiveInfinity;
            PlantPlotView hit = null;
            foreach (var tile in _tiles)
            {
                var bounds = tile.Collider.bounds;
                var delta = (Vector2)bounds.center - world;
                if (!tile.Collider.isActiveAndEnabled || Mathf.Abs(delta.x) > bounds.extents.x
                    || Mathf.Abs(delta.y) > bounds.extents.y) continue;
                float distance = delta.sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                hit = tile;
            }
            return hit;
        }

        // Bấm một lần vẫn áp dụng ngay cho ô đang chọn. Giữ chuột để làm tiếp các ô khác.
        private void BeginDrag(PlotPreview.Seed seed)
        {
            _dragSeed = seed;
            _dragging = ApplyTool(_selected);
            if (!_dragging) EndDrag();
        }

        private bool ApplyTool(PlantPlotView tile)
        {
            if (tile == null || _visited.Contains(tile)) return false;
            var plot = tile.Preview;
            if (_dragSeed == null)
            {
                if (!plot.CanTill) return false;
                plot.Till();
            }
            else
            {
                if (plot.State != Phase.Ready) return false;
                if (!FarmHud.Instance.Session.Store.UseSupply("Seed_" + _dragSeed.SpriteKey)) return false;
                plot.Sow(_dragSeed);
            }
            // Ô chưa xới xong vẫn có thể gieo khi rê lại sau đó.
            _visited.Add(tile);
            return true;
        }

        public bool HandleDrag(Mouse mouse)
        {
            if (!_dragging) return false;
            if (mouse == null || !mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame
                || Scale <= 0 || FarmHud.Instance.Paused)
            {
                EndDrag();
                return false;
            }

            Vector2 pointer = mouse.position.ReadValue();
            var viewport = _camera.pixelRect;
            if (pointer == _lastPointer) return true;

            // Lấy mẫu dọc đường rê để không bỏ qua ô nằm giữa hai khung hình.
            if (viewport.Contains(pointer))
            {
                if (!viewport.Contains(_lastPointer)) _lastPointer = pointer;
                float tileWidth = _selected.Collider.bounds.size.x * _camera.pixelHeight / (2 * _camera.orthographicSize);
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(_lastPointer, pointer) / Mathf.Max(1, tileWidth / 4)));
                var panel = new Rect(0, 0, Width, Height + 40);
                for (int i = 1; i <= steps; i++)
                {
                    var point = Vector2.Lerp(_lastPointer, pointer, (float)i / steps);
                    if (panel.Contains(PanelPoint(point)) || FarmHud.Instance.ContainsScreenPoint(point)) continue;
                    var tile = TileAt(point);
                    if (!ApplyTool(tile)) continue;
                    tile.Refresh(_sprites);
                    _selected = tile;
                }
            }
            _lastPointer = pointer;
            return true;
        }

        private void PressButton(Vector2 point)
        {
            var store = FarmHud.Instance.Session.Store;
            if (CloseRect.Contains(point)) { Close(); return; }
            if (Plot.State == Phase.Ready)
            {
                for (int i = 0; i < PlotPreview.Seeds.Length; i++)
                {
                    if (!SeedRect(i).Contains(point)) continue;
                    BeginDrag(PlotPreview.Seeds[i]);
                    return;
                }
            }
            else if (Plot.Growing)
            {
                if (Water.Contains(point)) Plot.Water();
                else if (Plot.Fertilizer == Boost.None && BoostRect(0).Contains(point)
                    && store.UseSupply("FertilizerYield")) Plot.Fertilize(Boost.Yield);
                else if (Plot.Fertilizer == Boost.None && BoostRect(1).Contains(point)
                    && store.UseSupply("FertilizerSpeed")) Plot.Fertilize(Boost.Speed);
            }
            else if (Primary.Contains(point))
            {
                if (Plot.CanTill) BeginDrag(null);
                else if (Plot.State == Phase.Ripe && store.StoreCrop("Product_" + Plot.Plant.SpriteKey, Plot.Yield))
                    Plot.Harvest();
            }
        }

        private static readonly Color Ink = new Color32(76, 62, 42, 255);
        private static readonly Color Leaf = new Color32(61, 112, 56, 255);
        private static readonly Color Gold = new Color32(255, 210, 80, 255);
        private static readonly Color Sand = new Color32(225, 203, 170, 255);
        private static readonly Color Warning = new Color32(176, 67, 38, 255);
        private static readonly Color Blue = new Color32(50, 114, 152, 255);
        private Vector2 _hover;

        public void DrawPanel()
        {
            if (_selected == null || Scale <= 0) return;
            var bounds = _selected.Collider.bounds;
            var pos = _camera.WorldToScreenPoint(bounds.center);
            float size = bounds.size.x * _camera.pixelWidth / (2 * _camera.orthographicSize * _camera.aspect);
            var rect = new Rect(pos.x - size / 2, Screen.height - pos.y - size / 2, size, size);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Ink, 4 * Scale, 8 * Scale);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Gold, 2.5f * Scale, 8 * Scale);

            _hover = Mouse.current == null ? Vector2.negativeInfinity : PanelPoint(Mouse.current.position.ReadValue());
            Matrix4x4 previous = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.TRS(Origin, Quaternion.identity, new Vector3(Scale, Scale, 1));
                Fill(new Rect(1, 4, Width, Height), new Color(0, 0, 0, .23f), 15);
                Fill(new Rect(0, 0, Width, Height), new Color32(139, 102, 64, 255), 15);
                Fill(new Rect(2, 2, Width - 4, Height - 4), new Color32(255, 246, 225, 255), 13);
                Label(new Rect(12, 7, 136, 34), _selected.Soil.name, 19, true);
                Surface(CloseRect, CloseRect.Contains(_hover));
                Label(CloseRect, "×", 20, true, TextAnchor.MiddleCenter);
                Fill(new Rect(12, 48, 172, 1), Sand);

                if (_dragging)
                {
                    int count = _dragSeed == null ? 0 : FarmHud.Instance.Session.Store.Count("Seed_" + _dragSeed.SpriteKey);
                    string action = _dragSeed == null ? "Đang xới đất" :
                        count == 0 ? "Hết hạt " + _dragSeed.Name : "Gieo " + _dragSeed.Name + " ×" + count;
                    var bar = new Rect(0, Height + 6, Width, 34);
                    Fill(bar, _dragSeed != null && count == 0 ? Warning : Leaf, 9);
                    ColoredLabel(bar, action, Color.white, 14, true, TextAnchor.MiddleCenter);
                }

                if (Plot.State == Phase.Ready) DrawSeeds();
                else if (Plot.Growing) DrawCare();
                else DrawSoil();
            }
            finally { GUI.matrix = previous; }
        }

        private static void Icon(Rect area, Sprite sprite)
        {
            var source = sprite.rect;
            var texture = sprite.texture;
            float k = Mathf.Min(area.width / source.width, area.height / source.height);
            var size = source.size * k;
            GUI.DrawTextureWithTexCoords(new Rect(area.center - size / 2, size), texture,
                new Rect(source.x / texture.width, source.y / texture.height,
                    source.width / texture.width, source.height / texture.height));
        }

        private static string TimeLeft(float hours)
        {
            int m = Mathf.CeilToInt(hours * 60);
            if (m < 60) return m + " phút";
            if (m < 1440) return m / 60 + " giờ" + (m % 60 == 0 ? "" : " " + m % 60 + " phút");
            int h = (m + 59) / 60;
            return h / 24 + " ngày" + (h % 24 == 0 ? "" : " " + h % 24 + " giờ");
        }

        private void Button(Rect rect, string text, Color color)
        {
            Fill(rect, rect.Contains(_hover) ? Color.Lerp(color, Color.white, .12f) : color, 9);
            ColoredLabel(rect, text, Color.white, 16, true, TextAnchor.MiddleCenter);
        }

        private static void Progress(float y, float fraction)
        {
            Fill(new Rect(14, y, 168, 7), Sand, 4);
            if (fraction > 0) Fill(new Rect(14, y, 168 * fraction, 7), Leaf, 4);
        }

        private void DrawSoil()
        {
            bool ripe = Plot.State == Phase.Ripe;
            bool tilling = Plot.State == Phase.Tilling;
            string status = Plot.State switch
            {
                Phase.Tilling => "Đang xới",
                Phase.Ripe => Plot.Plant.Name,
                Phase.Rotten => "Cây chết",
                Phase.Residue => "Còn tàn dư",
                _ => "Chưa xới"
            };
            Icon(new Rect(14, 62, 55, 55), ripe ? _selected.Crop.sprite : _selected.Soil.sprite);
            Label(new Rect(76, 60, 115, 30), status, 16, true);
            Label(new Rect(76, 88, 114, 27), ripe ? "Đã chín · " + Plot.Yield + " đơn vị" : tilling ? "Còn " + TimeLeft(Plot.HoursLeft)
                : "Cần 1 giờ", 13, false, TextAnchor.MiddleLeft, true);
            if (tilling)
            {
                Progress(134, Plot.Progress);
                Label(Primary, "Có thể xới ô khác", 14, true, TextAnchor.MiddleCenter);
                return;
            }
            Label(new Rect(6, 118, 184, 32), ripe ? "Còn " + TimeLeft(Plot.HoursLeft) + " để thu"
                : "Giữ và rê để xới nhiều ô", 13, false, TextAnchor.MiddleCenter);
            if (ripe && FarmHud.Instance.Session.Store.Count("Product_" + Plot.Plant.SpriteKey) + Plot.Yield > 100)
            {
                Button(Primary, "Kho không đủ chỗ", Warning);
                return;
            }
            Button(Primary, ripe ? "Thu hoạch" : Plot.State == Phase.Untilled ? "Xới đất" : "Dọn và xới đất", Leaf);
        }

        private void DrawSeeds()
        {
            bool hasSeeds = PlotPreview.Seeds.Any(seed => FarmHud.Instance.Session.Store.Count("Seed_" + seed.SpriteKey) > 0);
            ColoredLabel(new Rect(12, 53, 172, 32), hasSeeds ? "Giữ hạt và rê để gieo" : "Mua giống tại chợ",
                Leaf, 14, true, TextAnchor.MiddleCenter);
            for (int i = 0; i < PlotPreview.Seeds.Length; i++)
            {
                var seed = PlotPreview.Seeds[i];
                var r = SeedRect(i);
                int count = FarmHud.Instance.Session.Store.Count("Seed_" + seed.SpriteKey);
                Surface(r, count > 0 && r.Contains(_hover));
                Icon(new Rect(r.x + 20, r.y + 4, 43, 36), _sprites["Seed_" + seed.SpriteKey]);
                Label(new Rect(r.x, r.y + 38, r.width, 24), seed.Name + " ×" + count, 11, true, TextAnchor.MiddleCenter, count == 0);
            }
        }

        private void DrawCare()
        {
            Icon(new Rect(12, 58, 53, 53), _selected.Crop.sprite);
            Label(new Rect(72, 56, 118, 28), Plot.Plant.Name, 17, true);
            Label(new Rect(72, 82, 118, 26), Plot.State == Phase.Regrowing ? "Tái sinh" :
                Plot.State == Phase.Seedling ? "Giai đoạn 1/2" : "Giai đoạn 2/2", 13);
            Progress(118, Plot.Progress);
            bool dry = Plot.Waterings == 0;
            string note = dry ? (Plot.DryHours >= 12 ? "Thiếu nước · Giảm 25%" : "Chờ tưới nước")
                : "Còn " + TimeLeft(Plot.HoursLeft);
            ColoredLabel(new Rect(8, 128, 180, 29), note, dry ? Warning : Leaf, 14, true, TextAnchor.MiddleCenter);
            Label(new Rect(12, 158, 172, 29), "Số lần tưới", 13, true);
            for (int i = 0; i < 4; i++)
                Fill(new Rect(104 + 20 * i, 168, 16, 9), i < Plot.Waterings ? Blue : Sand, 4);
            Button(Water, Plot.Waterings == 4 ? "Tưới nữa sẽ chết cây" : dry ? "Tưới nước" : "Tưới thêm",
                Plot.Waterings == 4 ? Warning : Blue);
            Label(new Rect(12, 236, 172, 27), Plot.Fertilizer == Boost.None ? "Chọn phân bón" : "Đã bón phân", 13, true);
            for (int i = 0; i < 2; i++)
            {
                var r = BoostRect(i);
                bool used = Plot.Fertilizer == (i == 0 ? Boost.Yield : Boost.Speed);
                int count = FarmHud.Instance.Session.Store.Count(i == 0 ? "FertilizerYield" : "FertilizerSpeed");
                bool enabled = Plot.Fertilizer == Boost.None && count > 0;
                Surface(r, used || (enabled && r.Contains(_hover)));
                Icon(new Rect(r.x + 6, r.y + 3, 29, 29), _sprites[i == 0 ? "FertilizerYield" : "FertilizerSpeed"]);
                Label(new Rect(r.x + 39, r.y, 133, r.height), (i == 0 ? "Năng suất +50%" : "Thời gian −25%") + " ×" + count,
                    11, used, TextAnchor.MiddleLeft, !enabled && !used);
            }
        }
    }
}
