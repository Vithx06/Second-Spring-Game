using SecondSpring.Application.Services;
using SecondSpring.Domain.Wallet;
using UnityEngine;

namespace SecondSpring.UnityGame
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Camera), typeof(GameClockController))]
    public sealed class FarmHud : MonoBehaviour
    {
        private IWallet _wallet;
        private WeatherManager _weather;
        private GameClockController _clockController;
        public int Balance => _wallet.Balance;
        public int Speed => _clockController.Clock.SpeedMultiplier;
        public int Day => _clockController.Clock.Day;
        public int Hour => _clockController.Clock.Hour;
        public int Minute => _clockController.Clock.Minute;
        public string TimeLabel => "Ngày " + Day + " | " + Hour.ToString("00") + ":" + Minute.ToString("00");
        private Camera _camera;
        private Sprite _coin;
        private const float Margin = 12;
        private const float HudHeight = 36;
        private const float MoneyWidth = 112;
        private const float ClockWidth = 206;
        private const float Gap = 8;

        private float HudScale => Mathf.Min(_camera.pixelRect.width / 800f, _camera.pixelRect.height / 540f);
        public float BottomInset => Screen.height - _camera.pixelRect.yMax + (Margin + HudHeight + 8) * HudScale;

        private void Awake()
        {
            _clockController = GetComponent<GameClockController>();
            _camera = GetComponent<Camera>();
            _coin = Resources.Load<Sprite>("Items/GoldCoin");
        }

        internal void Bind(IWallet wallet, WeatherManager weather)
        {
            _wallet = wallet;
            _weather = weather;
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
            if (_wallet == null || _clockController.Paused) return;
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
                    TimeLabel + (_weather.IsRaining ? " | Mưa" : " | Nắng"), 13, true, TextAnchor.MiddleCenter);
            }
            finally
            {
                GUI.matrix = previous;
            }
        }
    }
}
