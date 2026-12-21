using UnityEngine;

namespace SecondSpring.UnityGame
{
    // Dùng chung trạng thái ban đầu trong khi chờ kết nối với mô hình ví tiền và đồng hồ.
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Camera))]
    public sealed class FarmHud : MonoBehaviour
    {
        public static FarmHud Instance { get; private set; }
        public int Balance { get; private set; } = 1000;
        public float Speed { get; private set; } = 1;
        public float DeltaHours { get; private set; }
        public bool Paused { get; set; } = true;
        public int Day => Mathf.FloorToInt(_minutes / 1440f) + 1;
        public int Hour => Mathf.FloorToInt(_minutes / 60f) % 24;
        public int Minute => Mathf.FloorToInt(_minutes) % 60;
        public int DisplayMinute => Minute / 10 * 10;
        public string TimeLabel => "Ngày " + Day + " | " + Hour.ToString("00") + ":" + DisplayMinute.ToString("00");
        private float _minutes = 7 * 60;
        private Camera _camera;
        private Sprite _coin;
        private const float Margin = 12;
        private const float HudHeight = 36;
        private const float MoneyWidth = 112;
        private const float ClockWidth = 150;
        private const float Gap = 8;

        private float HudScale => Mathf.Min(1.25f, Mathf.Min(_camera.pixelRect.width / 800f, _camera.pixelRect.height / 540f));
        public float BottomInset => Screen.height - _camera.pixelRect.yMax + (Margin + HudHeight + 8) * HudScale;

        private void Awake()
        {
            Instance = this;
            _camera = GetComponent<Camera>();
            _coin = Resources.Load<Sprite>("Market/GoldCoin");
        }

        private void Update()
        {
            // Ở tốc độ ×1, một ngày trong trò chơi kéo dài 5 phút thực.
            DeltaHours = Paused ? 0 : Time.deltaTime * Speed * 24f / 300f;
            _minutes += DeltaHours * 60f;
        }

        public void SetSpeed(float speed)
        {
            if (speed == 1 || speed == 2 || speed == 5) Speed = speed;
        }

        public bool ContainsScreenPoint(Vector2 point)
        {
            Rect viewport = _camera.pixelRect;
            float scale = HudScale;
            if (scale <= 0) return false;
            float x = (point.x - viewport.x) / scale;
            float y = (viewport.yMax - point.y) / scale;
            float right = viewport.width / scale - Margin;
            return new Rect(right - ClockWidth - Gap - MoneyWidth, Margin, MoneyWidth, HudHeight).Contains(new Vector2(x, y))
                || new Rect(right - ClockWidth, Margin, ClockWidth, HudHeight).Contains(new Vector2(x, y));
        }

        private void OnGUI()
        {
            if (Paused) return;
            Rect viewport = _camera.pixelRect;
            float scale = HudScale;
            if (scale <= 0) return;
            Matrix4x4 previous = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.TRS(new Vector3(viewport.x, Screen.height - viewport.yMax, 0),
                    Quaternion.identity, new Vector3(scale, scale, 1));
                float right = viewport.width / scale - Margin;
                var money = new Rect(right - ClockWidth - Gap - MoneyWidth, Margin, MoneyWidth, HudHeight);
                var clock = new Rect(right - ClockWidth, Margin, ClockWidth, HudHeight);
                FarmGuiTheme.Surface(money);
                FarmGuiTheme.Surface(clock);
                if (_coin != null)
                    GUI.DrawTexture(new Rect(money.x + 6, money.y + 6, 24, 24),
                        _coin.texture, ScaleMode.ScaleToFit, true);
                FarmGuiTheme.Label(new Rect(money.x + 32, money.y, money.width - 40, money.height),
                    Balance.ToString("N0") + " $", 13, true, TextAnchor.MiddleRight);
                FarmGuiTheme.SingleLineFixedLabel(new Rect(clock.x + 7, clock.y, clock.width - 14, clock.height),
                    TimeLabel, 13, true, TextAnchor.MiddleCenter);
            }
            finally
            {
                GUI.matrix = previous;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
