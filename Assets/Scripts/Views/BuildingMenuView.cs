using UnityEngine;
using UnityEngine.InputSystem;

namespace SecondSpring.UnityGame
{
    [RequireComponent(typeof(Camera))]
    public sealed class BuildingMenuView : MonoBehaviour
    {
        [SerializeField] private BuildingView[] _targets = new BuildingView[0];
        private Camera _sceneCamera;
        private BuildingView _selected;

        private void Awake()
        {
            _sceneCamera = GetComponent<Camera>();
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (_selected != null)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    Close();
                else if (mouse != null && mouse.leftButton.wasPressedThisFrame
                    && FarmGuiTheme.IsCloseButtonAt(mouse.position.ReadValue()))
                    Close();
                else
                    _selected.UpdateInput();
                return;
            }

            if (mouse == null || !mouse.leftButton.wasPressedThisFrame || _targets == null)
                return;

            Vector2 pointer = mouse.position.ReadValue();
            if (!_sceneCamera.pixelRect.Contains(pointer))
                return;

            var ray = _sceneCamera.ScreenPointToRay(pointer);
            foreach (var target in _targets)
            {
                if (target == null || !target.isActiveAndEnabled || target.Sprite == null
                    || target.Sprite.sprite == null || !target.Sprite.enabled)
                    continue;

                var plane = new Plane(Vector3.forward, target.Sprite.transform.position);
                if (!plane.Raycast(ray, out float distance))
                    continue;

                Vector3 point = ray.GetPoint(distance);
                var bounds = target.Sprite.bounds;
                if (point.x < bounds.min.x || point.x > bounds.max.x
                    || point.y < bounds.min.y || point.y > bounds.max.y)
                    continue;

                // Select the frontmost building when sprite bounds overlap.
                if (_selected == null || IsInFront(target.Sprite, _selected.Sprite))
                    _selected = target;
            }

            if (_selected != null)
                FarmGuiTheme.ConsumePointerPress();
        }

        private static bool IsInFront(SpriteRenderer candidate, SpriteRenderer current)
        {
            int layer = SortingLayer.GetLayerValueFromID(candidate.sortingLayerID);
            int currentLayer = SortingLayer.GetLayerValueFromID(current.sortingLayerID);
            return layer > currentLayer
                || (layer == currentLayer && candidate.sortingOrder > current.sortingOrder);
        }

        private void OnGUI()
        {
            if (_selected != null)
                _selected.DrawWindow(Close);
        }

        private void Close()
        {
            if (_selected != null) _selected.OnMenuClosed();
            _selected = null;
        }

        private void OnDisable()
        {
            Close();
        }
    }
}
