using System.Collections.Generic;
using SecondSpring.Application.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SecondSpring.UnityGame
{
    [RequireComponent(typeof(Camera))]
    public sealed class BuildingMenuView : MonoBehaviour
    {
        [SerializeField] private BuildingView[] _targets = new BuildingView[0];
        [SerializeField] private PlantSystemView _plots;
        internal PlantSystemView Plots => _plots;
        [SerializeField] private Texture2D _homeBackground, _homeButtons;
        [SerializeField] private Texture2D _grass, _rock, _mole, _hole;
        private FarmFlowView _flow;
        private Camera _sceneCamera;
        private BuildingView _selected;

        private FarmHud _hud;
        internal IReadOnlyList<BuildingView> Targets => _targets;

        internal void Initialize(FarmHud hud, GameClockController clock, FarmSessionController sessions,
            System.Func<SaveResult> load)
        {
            _hud = hud;
            _sceneCamera = GetComponent<Camera>();
            _flow = new FarmFlowView(_sceneCamera, clock, sessions, load,
                _homeBackground, _homeButtons, _grass, _rock, _mole, _hole);
        }

        private void Update()
        {
            FarmGuiTheme.HudInset = _hud.BottomInset;
            var mouse = Mouse.current;
            if (_flow.Tick())
            {
                if (_flow.IsModal)
                {
                    _plots?.Close();
                    Close();
                }
                return;
            }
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

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                _plots?.Close();
                return;
            }
            if (_plots != null && _plots.HandleDrag(mouse)) return;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame || _targets == null)
                return;

            Vector2 pointer = mouse.position.ReadValue();
            if (_hud.ContainsScreenPoint(pointer))
                return;
            if (!_sceneCamera.pixelRect.Contains(pointer))
                return;
            if (_plots != null && _plots.HandlePress(_sceneCamera, pointer))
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

                // Vùng trong suốt của các hình công trình có thể chồng lên nhau. Ưu tiên công trình
                // có tâm gần điểm nhấp nhất. Nếu khoảng cách bằng nhau thì xét thứ tự vẽ.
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
            if (_flow.Draw()) return;
            if (_selected != null)
                _selected.DrawWindow(Close);
            else
            {
                foreach (var target in _targets)
                    if (target is AnimalPenView pen && pen.isActiveAndEnabled && pen.Sprite != null)
                        pen.DrawFeedReminder(_sceneCamera);
                _plots?.DrawPanel();
            }
        }

        [ContextMenu("Preview/Victory")]
        private void PreviewVictory() => _flow?.FinishFarm(true);
        [ContextMenu("Preview/Defeat")]
        private void PreviewDefeat() => _flow?.FinishFarm(false);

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
            if (_plots != null) _plots.Close();
            Close();
        }
    }
}
