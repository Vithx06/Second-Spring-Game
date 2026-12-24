using UnityEngine;

namespace SecondSpring.UnityGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class PlotIdentity : MonoBehaviour
    {
        [Tooltip("Mã dùng trong bản lưu. Giữ nguyên khi đổi tên hoặc di chuyển ô đất.")]
        [SerializeField] private string _plotId;
        public string PlotId => _plotId;
    }
}
