using SecondSpring.Application.Services;
using UnityEngine;

namespace SecondSpring.UnityGame
{
    // Chỉ đọc WeatherManager để vẽ cảnh mưa, không thay đổi quy tắc trồng trọt.
    [RequireComponent(typeof(Camera), typeof(GameClockController))]
    public sealed class RainView : MonoBehaviour
    {
        // Ảnh hạt mưa và nước bắn lặp lại sau mỗi 256 px, 100 px/đơn vị.
        private const float Tile = 2.56f;
        private const float MapWidth = 16.72f;
        private const float MapHeight = 9.41f;
        private const float GroundTop = 1.6f;
        private static readonly Vector2 FallSpeed = new Vector2(-2f, -8f);

        private WeatherManager _weather;
        private GameClockController _clock;
        private GameObject _root;
        private SpriteRenderer _sky, _drops, _splash;
        private Vector2 _center;
        private float _splashTimer;

        public bool IsVisible => _root != null && _root.activeSelf;

        public void Bind(WeatherManager weather)
        {
            _weather = weather;
            _clock = GetComponent<GameClockController>();
            if (_root == null) CreateLayers();
            Refresh();
        }

        public void Refresh() => _root.SetActive(_weather.IsRaining);

        private void CreateLayers()
        {
            _root = new GameObject("Mưa");
            _root.transform.SetParent(transform.parent, false);
            _center = transform.position;

            // Trời mây nằm trên hai ảnh nền và dưới các công trình.
            _sky = AddLayer("Trời mây", "Weather/RainSky", -98);
            _sky.transform.position = _center + new Vector2(0, MapHeight / 2 - _sky.sprite.bounds.extents.y);

            _splash = AddLayer("Nước bắn", "Weather/RainSplash", 200);
            _splash.drawMode = SpriteDrawMode.Tiled;
            _splash.size = new Vector2(MapWidth + 2 * Tile, MapHeight / 2 + GroundTop);
            MoveSplash();

            _drops = AddLayer("Hạt mưa", "Weather/RainDrops", 201);
            _drops.drawMode = SpriteDrawMode.Tiled;
            _drops.size = new Vector2(MapWidth + 2 * Tile, MapHeight + 2 * Tile);
            _drops.transform.position = _center;
        }

        private SpriteRenderer AddLayer(string layerName, string path, int order)
        {
            var layer = new GameObject(layerName).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(_root.transform, false);
            layer.sprite = Resources.Load<Sprite>(path);
            layer.sortingOrder = order;
            return layer;
        }

        private void MoveSplash()
        {
            float y = (GroundTop - MapHeight / 2) / 2;
            _splash.transform.position = _center + new Vector2(Random.Range(-Tile, Tile) / 2, y);
            _splash.flipX = !_splash.flipX;
        }

        private void LateUpdate()
        {
            if (_weather == null) return;
            if (IsVisible != _weather.IsRaining) Refresh();
            if (!IsVisible) return;

            // Trời mưa ban đêm tối hơn ban ngày.
            _sky.color = Color.Lerp(new Color(.22f, .26f, .42f), Color.white, (float)_clock.Clock.Daylight);

            // Dịch ảnh theo hướng rơi rồi quay lại sau đúng một ô lặp.
            float time = Time.time;
            _drops.transform.position = _center + new Vector2(
                -Mathf.Repeat(-FallSpeed.x * time, Tile), -Mathf.Repeat(-FallSpeed.y * time, Tile));

            _splashTimer -= Time.deltaTime;
            if (_splashTimer > 0) return;
            _splashTimer = .14f;
            MoveSplash();
        }

        private void OnDestroy()
        {
            if (_root != null) Destroy(_root);
        }
    }
}
