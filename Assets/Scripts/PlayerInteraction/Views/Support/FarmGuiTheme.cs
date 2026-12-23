using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SecondSpring.UnityGame
{
    // Màu sắc và các thành phần điều khiển dùng chung cho trình đơn và hộp thoại của nông trại.
    public static class FarmGuiTheme
    {
        private const float PanelWidth = 720;
        private const float PanelHeight = 460;
        public static Rect ContentArea => new Rect(38, 94, PanelWidth - 76, PanelHeight - 136);
        private static readonly Color Border = new Color32(177, 148, 115, 255);
        private static readonly Color Trim = new Color32(215, 191, 161, 255);
        private static readonly Color Panel = new Color32(239, 225, 205, 255);
        private static readonly Color Content = new Color32(249, 241, 229, 255);
        private static readonly Color Text = new Color32(100, 76, 56, 255);
        private static readonly Color ButtonColor = new Color32(222, 197, 164, 255);
        private static readonly Color ButtonHover = new Color32(235, 214, 184, 255);

        private static GUIStyle _title;
        private static GUIStyle _message;
        private static GUIStyle _button;
        private static Font _font;
        private static Font _boldFont;
        private static readonly Dictionary<int, GUIStyle> Labels = new Dictionary<int, GUIStyle>();
        private static readonly Dictionary<int, GUIStyle> SingleLineLabels = new Dictionary<int, GUIStyle>();
        private static readonly Dictionary<string, GUIStyle> ColoredLabels = new Dictionary<string, GUIStyle>();
        private static int _pointerFrame = -1;

        // Gọi từ OnGUI. Khi đóng cửa sổ, cập nhật trực tiếp trạng thái của đối tượng quản lý.
        public static void Notice(int windowId, string title, string message, Action onClose)
        {
            Window(windowId, title, content => Message(content, message), onClose);
        }

        public static void Message(Rect area, string message)
        {
            InitializeStyles();
            GUI.Label(area, message, _message);
        }

        // Hàm vẽ nội dung nhận vùng trống theo tọa độ cửa sổ. Các trình đơn khác có thể
        // vẽ danh mục, danh sách hoặc biểu mẫu trong vùng này mà không cần vẽ lại khung.
        public static void Window(int windowId, string title, Action<Rect> drawContent, Action onClose,
            Action<Rect> drawHeader = null, string[] helpItems = null, bool showHelp = false,
            Action onToggleHelp = null)
        {
            InitializeStyles();
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            Color previousContentColor = GUI.contentColor;
            Color previousBackgroundColor = GUI.backgroundColor;

            try
            {
                float scale = GetScale();
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
                GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;

                const float width = PanelWidth;
                const float height = PanelHeight;
                var rect = GetPanelRect(scale);

                GUI.ModalWindow(windowId, rect, id =>
                {
                    Fill(new Rect(0, 0, width, height), Border, 20);
                    Fill(new Rect(2, 2, width - 4, height - 4), Panel, 18);
                    Fill(new Rect(26, 64, width - 52, 1), Trim);
                    Fill(new Rect(22, 78, width - 44, height - 104), Content, 12);

                    bool hasHelp = helpItems != null && helpItems.Length > 0;
                    GUI.Label(new Rect(28, 18, width - (hasHelp ? 148 : 100), 34), title, _title);
                    if (!showHelp)
                    {
                        drawHeader?.Invoke(new Rect(132, 14, width - 264, 42));
                        drawContent?.Invoke(ContentArea);
                    }
                    else
                    {
                        DrawHelpContent(ContentArea, title, helpItems, onToggleHelp);
                    }

                    if (hasHelp)
                        DrawHeaderIcon(GetHelpRect(), "?", showHelp);

                    if (Button(GetCloseRect(), "×", 18))
                        onClose?.Invoke();
                }, GUIContent.none, GUIStyle.none);
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                GUI.contentColor = previousContentColor;
                GUI.backgroundColor = previousBackgroundColor;
            }

        }

        // Gốc tọa độ con trỏ của Input System ở góc dưới bên trái, còn của giao diện ở góc trên bên trái.
        // Dùng cùng cách tính vị trí và kích thước như khi vẽ nút đóng.
        public static bool IsCloseButtonAt(Vector2 screenPosition)
        {
            return GetCloseRect().Contains(WindowPoint(screenPosition));
        }

        public static bool IsHelpButtonAt(Vector2 screenPosition)
        {
            return GetHelpRect().Contains(WindowPoint(screenPosition));
        }

        public static void ConsumePointerPress()
        {
            _pointerFrame = Time.frameCount;
        }

        public static Vector2 WindowPoint(Vector2 screenPosition)
        {
            float scale = GetScale();
            return new Vector2(screenPosition.x / scale,
                (Screen.height - screenPosition.y) / scale) - GetPanelRect(scale).position;
        }

        public static bool ContainsPointer(Vector2 point) => new Rect(0, 0, PanelWidth, PanelHeight).Contains(point);

        public static bool Pressed(Rect rect)
        {
            var mouse = Mouse.current;
            if (mouse == null || _pointerFrame == Time.frameCount
                || !mouse.leftButton.wasPressedThisFrame
                || !rect.Contains(WindowPoint(mouse.position.ReadValue())))
                return false;

            ConsumePointerPress();
            return true;
        }

        public static void Label(Rect rect, string text, int size = 13, bool bold = false,
            TextAnchor alignment = TextAnchor.MiddleLeft, bool muted = false)
        {
            GUI.Label(rect, text, GetLabelStyle(size, bold, alignment, muted));
        }

        private static GUIStyle GetLabelStyle(int size, bool bold, TextAnchor alignment, bool muted)
        {
            int key = size * 100 + (int)alignment * 2 + (bold ? 1 : 0) + (muted ? 10000 : 0);
            if (!Labels.TryGetValue(key, out var style))
            {
                style = TextStyle(size, alignment, bold ? FontStyle.Bold : FontStyle.Normal);
                if (muted)
                    style.normal.textColor = new Color32(143, 122, 100, 255);
                Labels.Add(key, style);
            }
            return style;
        }

        private static GUIStyle GetSingleLineStyle(int size, bool bold, TextAnchor alignment)
        {
            int key = size * 100 + (int)alignment * 2 + (bold ? 1 : 0);
            if (!SingleLineLabels.TryGetValue(key, out var style))
            {
                style = TextStyle(size, alignment, bold ? FontStyle.Bold : FontStyle.Normal);
                style.wordWrap = false;
                style.clipping = TextClipping.Clip;
                SingleLineLabels.Add(key, style);
            }
            return style;
        }

        public static int FitSingleLineSize(IEnumerable<string> texts, float maxWidth,
            int maxSize = 14, int minSize = 9, bool bold = true)
        {
            InitializeStyles();
            for (int size = maxSize; size > minSize; size--)
            {
                var style = GetSingleLineStyle(size, bold, TextAnchor.MiddleLeft);
                bool fits = true;
                foreach (var text in texts)
                {
                    if (style.CalcSize(new GUIContent(text)).x > maxWidth)
                    {
                        fits = false;
                        break;
                    }
                }
                if (fits)
                    return size;
            }
            return minSize;
        }

        public static void SingleLineFixedLabel(Rect rect, string text, int size,
            bool bold = true, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            GUI.Label(rect, text, GetSingleLineStyle(size, bold, alignment));
        }

        public static void ColoredLabel(Rect rect, string text, Color color, int size = 13,
            bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            string key = size + ":" + bold + ":" + (int)alignment + ":" + ColorUtility.ToHtmlStringRGBA(color);
            if (!ColoredLabels.TryGetValue(key, out var style))
            {
                style = TextStyle(size, alignment, bold ? FontStyle.Bold : FontStyle.Normal);
                style.normal.textColor = color;
                ColoredLabels.Add(key, style);
            }
            GUI.Label(rect, text, style);
        }

        public static void SingleLineLabel(Rect rect, string text, int maxSize = 12)
        {
            int size = maxSize;
            GUIStyle style;
            do
            {
                int key = size * 100 + (int)TextAnchor.MiddleLeft * 2 + 1;
                if (!Labels.TryGetValue(key, out style))
                {
                    style = TextStyle(size, TextAnchor.MiddleLeft, FontStyle.Bold);
                    Labels.Add(key, style);
                }
                if (style.CalcSize(new GUIContent(text)).x <= rect.width || size <= 9)
                    break;
                size--;
            } while (true);
            GUI.Label(rect, text, style);
        }

        public static void Surface(Rect rect, bool selected = false)
        {
            Fill(rect, selected ? Border : Trim, 9);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
                selected ? new Color32(242, 225, 199, 255) : new Color32(255, 248, 237, 255), 8);
        }

        public static bool ActionButton(Rect rect, string text, bool selected = false,
            bool enabled = true, int fontSize = 12)
        {
            var mouse = Mouse.current;
            bool hover = enabled && mouse != null && rect.Contains(WindowPoint(mouse.position.ReadValue()));
            Fill(rect, selected ? Border : Trim, 8);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
                !enabled ? Panel : selected || hover ? ButtonHover : Content, 7);
            Label(rect, text, fontSize, selected, TextAnchor.MiddleCenter, !enabled);
            return enabled && Pressed(rect);
        }

        private static float GetScale()
        {
            float top = FarmHud.Instance != null ? FarmHud.Instance.BottomInset : 0;
            // Giữ khung ở giữa và chừa khoảng trống cho thanh tiền, thời gian và viền màn hình.
            float availableHeight = Mathf.Max(1, Screen.height - 2 * top);
            return Mathf.Min(Mathf.Max(1, Screen.width) / 800f, availableHeight / PanelHeight);
        }

        private static Rect GetPanelRect(float scale)
        {
            return new Rect((Screen.width / scale - PanelWidth) / 2,
                (Screen.height / scale - PanelHeight) / 2, PanelWidth, PanelHeight);
        }

        private static Rect GetCloseRect()
        {
            return new Rect(PanelWidth - 62, 17, 36, 36);
        }

        private static Rect GetHelpRect()
        {
            return new Rect(PanelWidth - 106, 17, 36, 36);
        }

        private static void DrawHeaderIcon(Rect rect, string text, bool active)
        {
            var mouse = Mouse.current;
            bool hover = mouse != null && rect.Contains(WindowPoint(mouse.position.ReadValue()));
            Fill(rect, Border, 18);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
                active || hover ? ButtonHover : ButtonColor, 17);
            Label(rect, text, 15, active, TextAnchor.MiddleCenter);
        }

        private static void DrawHelpContent(Rect area, string title, string[] items, Action onClose)
        {
            Surface(area);
            Label(new Rect(area.x + 18, area.y + 12, area.width - 36, 26),
                "Hướng dẫn — " + title, 16, true);
            Fill(new Rect(area.x + 18, area.y + 42, area.width - 36, 1), Trim);

            float y = area.y + 54;
            float textWidth = area.width - 54;
            var bodyStyle = GetLabelStyle(13, false, TextAnchor.UpperLeft, false);
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item)) continue;
                float height = Mathf.Max(22, bodyStyle.CalcHeight(new GUIContent(item), textWidth));
                Fill(new Rect(area.x + 22, y + 7, 5, 5), Border, 2.5f);
                GUI.Label(new Rect(area.x + 34, y, textWidth, height + 2), item, bodyStyle);
                y += height + 8;
            }

            var back = new Rect(area.xMax - 124, area.yMax - 42, 108, 30);
            if (ActionButton(back, "Quay lại", true, fontSize: 12))
                onClose?.Invoke();
        }

        private static void InitializeStyles()
        {
            if (_title != null)
                return;

            LoadFonts();
            _title = TextStyle(20, TextAnchor.MiddleLeft, FontStyle.Bold);
            _message = TextStyle(16, TextAnchor.MiddleCenter);
            _button = TextStyle(15, TextAnchor.MiddleCenter);
        }

        private static void LoadFonts()
        {
            if (_font == null)
            {
                _font = Resources.Load<Font>("Fonts/Nunito");
                if (_font == null)
                    Debug.LogError("Không tải được font Fonts/Nunito.");
            }
            if (_boldFont == null)
                _boldFont = Resources.Load<Font>("Fonts/Nunito-Bold");
        }

        private static GUIStyle TextStyle(int size, TextAnchor alignment,
            FontStyle fontStyle = FontStyle.Normal)
        {
            LoadFonts();
            bool useBoldFont = fontStyle == FontStyle.Bold && _boldFont != null;
            var style = new GUIStyle(GUI.skin.label)
            {
                font = useBoldFont ? _boldFont : _font,
                fontSize = size,
                fontStyle = useBoldFont ? FontStyle.Normal : fontStyle,
                alignment = alignment,
                wordWrap = true
            };
            style.normal.textColor = Text;
            style.hover.textColor = Text;
            style.active.textColor = Text;
            style.focused.textColor = Text;
            return style;
        }

        private static bool Button(Rect rect, string text, float radius = 9)
        {
            Fill(rect, Border, radius);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
                rect.Contains(Event.current.mousePosition) ? ButtonHover : ButtonColor,
                Mathf.Max(0, radius - 1));
            return GUI.Button(rect, text, _button);
        }

        public static void Fill(Rect rect, Color color, float radius = 0)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, color, 0, radius);
        }

        internal static readonly Color Ink = new Color32(83, 55, 32, 255);
        internal static readonly Color Leaf = new Color32(57, 111, 65, 255);
        internal static readonly Color Red = new Color32(167, 67, 42, 255);
        internal static readonly Color Cream = new Color32(255, 247, 225, 255);
        internal static readonly Color Sand = new Color32(240, 219, 184, 255);

        internal static void Card(Rect r)
        {
            Fill(new Rect(r.x, r.y + 6, r.width, r.height), new Color(0, 0, 0, .23f), 19);
            Fill(r, Ink, 19);
            Fill(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), Cream, 16);
        }

        internal static void DrawFlowText(float x, float y, float width, string s, int size, Color color, bool bold = true)
            => ColoredLabel(new Rect(x, y, width, size + 16), s, color, size, bold, TextAnchor.MiddleCenter);

        internal static void DrawButton(Vector2 pointer, Rect r, string title, bool primary = false)
        {
            Color c = primary ? Leaf : Sand;
            Fill(r, r.Contains(pointer) ? Color.Lerp(c, Color.white, .18f) : c, 11);
            ColoredLabel(r, title, primary ? Color.white : Ink, 18, true, TextAnchor.MiddleCenter);
        }
    }
}
