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
                {
                    if (_selected.IsShowingHelp) _selected.CloseHelp();
                    else Close();
                }
                else if (mouse != null && mouse.leftButton.wasPressedThisFrame
                    && FarmGuiTheme.IsCloseButtonAt(mouse.position.ReadValue()))
                    Close();
                else if (mouse != null && mouse.leftButton.wasPressedThisFrame
                    && _selected.HasHelp && FarmGuiTheme.IsHelpButtonAt(mouse.position.ReadValue()))
                {
                    _selected.ToggleHelp();
                    FarmGuiTheme.ConsumePointerPress();
                }
                else if (!_selected.IsShowingHelp)
                    _selected.UpdateInput();
                return;
            }

            if (mouse == null || !mouse.leftButton.wasPressedThisFrame || _targets == null)
                return;

            Vector2 pointer = mouse.position.ReadValue();
            if (FarmHud.Instance != null && FarmHud.Instance.ContainsScreenPoint(pointer))
                return;
            if (!_sceneCamera.pixelRect.Contains(pointer))
                return;

            var ray = _sceneCamera.ScreenPointToRay(pointer);
            float bestDistance = float.PositiveInfinity;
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

                // Buildings can overlap in their transparent sprite bounds. Prefer
                // the center nearest the click before using draw order as a tie-break.
                float distanceToCenter = ((Vector2)(point - bounds.center)).sqrMagnitude;
                if (_selected == null || distanceToCenter < bestDistance - 0.0001f
                    || (Mathf.Abs(distanceToCenter - bestDistance) <= 0.0001f
                        && IsInFront(target.Sprite, _selected.Sprite)))
                {
                    _selected = target;
                    bestDistance = distanceToCenter;
                }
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
            if (_selected != null)
            {
                _selected.CloseHelp();
                _selected.OnMenuClosed();
            }
            _selected = null;
        }

        private void OnDisable()
        {
            Close();
        }
    }
}
