using System;
using UnityEngine;

namespace SecondSpring.UnityGame
{
    [RequireComponent(typeof(SpriteRenderer))]
    public abstract class BuildingView : MonoBehaviour
    {
        public SpriteRenderer Sprite { get; private set; }
        protected abstract string Title { get; }

        protected virtual void Awake()
        {
            Sprite = GetComponent<SpriteRenderer>();
        }

        public void DrawWindow(Action onClose)
        {
            FarmGuiTheme.Window(GetHashCode(), Title, DrawContent, onClose, DrawHeader);
        }

        public virtual void UpdateInput() { }
        public virtual void OnMenuClosed() { }

        protected virtual void DrawHeader(Rect area) { }

        protected abstract void DrawContent(Rect area);
    }
}
