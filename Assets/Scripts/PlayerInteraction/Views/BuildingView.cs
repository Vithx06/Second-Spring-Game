using System;
using UnityEngine;

namespace SecondSpring.UnityGame
{
    [RequireComponent(typeof(SpriteRenderer))]
    public abstract class BuildingView : MonoBehaviour
    {
        public SpriteRenderer Sprite { get; private set; }
        protected abstract string Title { get; }
        protected virtual string[] HelpItems => null;
        public bool HasHelp => HelpItems != null && HelpItems.Length > 0;
        public bool IsShowingHelp => _showHelp;
        private bool _showHelp;

        protected virtual void Awake()
        {
            Sprite = GetComponent<SpriteRenderer>();
        }

        public void DrawWindow(Action onClose)
        {
            FarmGuiTheme.Window(GetHashCode(), Title, DrawContent, onClose, DrawHeader,
                HelpItems, _showHelp, CloseHelp);
        }

        public void ToggleHelp()
        {
            if (HasHelp)
                _showHelp = !_showHelp;
        }

        public void CloseHelp()
        {
            _showHelp = false;
        }

        public virtual void UpdateInput() { }
        public virtual void OnMenuClosed() { }

        protected virtual void DrawHeader(Rect area) { }

        protected abstract void DrawContent(Rect area);
    }
}
