using UnityEngine;

namespace SecondSpring.UnityGame
{
    [ExecuteAlways,RequireComponent(typeof(Camera))]
    public sealed class FarmSceneCamera : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _nightFarm;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private static bool _windowInitialized;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern System.IntPtr GetActiveWindow();

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ShowWindow(System.IntPtr window, int command);

        private System.Collections.IEnumerator Start()
        {
            // Chỉ phóng to khi mở ứng dụng, giữ lựa chọn của người chơi khi tải lại cảnh.
            if (_windowInitialized || UnityEngine.Application.isBatchMode) yield break;
            _windowInitialized = true;

            // Bản cũ có thể đã lưu chế độ toàn màn hình trên máy người chơi.
            if (Screen.fullScreenMode != FullScreenMode.Windowed)
                Screen.SetResolution(1200, 675, FullScreenMode.Windowed);

            // Chờ Unity áp dụng chế độ cửa sổ trước khi Windows phóng to.
            yield return null;
            while (Screen.fullScreenMode != FullScreenMode.Windowed || GetActiveWindow() == System.IntPtr.Zero)
                yield return null;

            const int SW_MAXIMIZE = 3;
            ShowWindow(GetActiveWindow(), SW_MAXIMIZE);
        }
#endif

        private GameClockController _clock;

        private void OnEnable()
        {
            Fit();
            if (!UnityEngine.Application.IsPlaying(gameObject)) return;
            _clock = GetComponent<GameClockController>();
            BindNightFarm();
        }

        private void BindNightFarm()
        {
            if (_nightFarm != null) return;

            // Cảnh đã mở từ trước có thể chưa nhận liên kết mới trong Inspector.
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var layer in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (layer.sprite == null || layer.sprite.name != "Farm_Night") continue;
                    _nightFarm = layer;
                    return;
                }
            }

            Debug.LogError("Thiếu ảnh nông trại ban đêm trong cảnh.", this);
        }

        private void LateUpdate()
        {
            Fit();
            if (!UnityEngine.Application.IsPlaying(gameObject) || _clock == null || _clock.Clock == null) return;

            // Bầu trời nằm trong ảnh nông trại.
            float night = 1f - (float)_clock.Clock.Daylight;
            SetOpacity(_nightFarm, night);
        }

        private static void SetOpacity(SpriteRenderer layer, float opacity)
        {
            if (layer == null) return;
            if (layer.enabled != (opacity > 0)) layer.enabled = opacity > 0;
            var color = layer.color;
            if (color.a == opacity) return;
            color.a = opacity;
            layer.color = color;
        }

        private void Fit()
        {
            var camera=GetComponent<Camera>();
            float mapAspect=1672f/941f,screenAspect=Screen.width/(float)Mathf.Max(1,Screen.height);
            camera.orthographic=true;camera.orthographicSize=4.705f;
            camera.rect=screenAspect>mapAspect?new Rect((1-mapAspect/screenAspect)/2,0,mapAspect/screenAspect,1)
                :new Rect(0,(1-screenAspect/mapAspect)/2,1,screenAspect/mapAspect);
        }
    }
}
