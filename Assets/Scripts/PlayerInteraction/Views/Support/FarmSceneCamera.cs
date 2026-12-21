using UnityEngine;

namespace SecondSpring.UnityGame
{
    [ExecuteAlways,RequireComponent(typeof(Camera))]
    public sealed class FarmSceneCamera : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _nightFarm;
        [SerializeField] private SpriteRenderer _nightSky;

        private void OnEnable()
        {
            Fit();
            if (UnityEngine.Application.IsPlaying(gameObject)) BindNightLayers();
        }

        private void BindNightLayers()
        {
            if (_nightFarm != null && _nightSky != null) return;

            // Cảnh đã mở từ trước có thể chưa nhận liên kết mới trong Inspector.
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var layer in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (layer.sprite == null) continue;
                    switch (layer.sprite.name)
                    {
                        case "Farm_Night": _nightFarm = layer; break;
                        case "Horizon_Clear_Night": _nightSky = layer; break;
                    }
                }
                if (_nightFarm != null && _nightSky != null) return;
            }

            Debug.LogError("Thiếu ảnh nông trại hoặc bầu trời ban đêm trong cảnh.", this);
        }

        private void LateUpdate()
        {
            Fit();
            if (!UnityEngine.Application.IsPlaying(gameObject) || FarmHud.Instance == null) return;

            // Hai ảnh đêm nằm ngay trên ảnh ngày tương ứng trong cảnh.
            float night = 1f - (float)FarmHud.Instance.Session.Clock.Daylight;
            SetOpacity(_nightFarm, night);
            SetOpacity(_nightSky, night);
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
