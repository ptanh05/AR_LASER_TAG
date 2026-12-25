using UnityEngine;

namespace ARLaserTag.UI
{
    /// <summary>Đảo trái phải vị trí các nút cho người thuận tay trái.</summary>
    [DisallowMultipleComponent]
    public sealed class MirroredLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform[] _items;

        private bool _mirrored;

        public void SetMirrored(bool mirrored)
        {
            if (mirrored == _mirrored) return;
            _mirrored = mirrored;
            foreach (RectTransform item in _items)
            {
                float min = item.anchorMin.x, max = item.anchorMax.x;
                Vector2 position = item.anchoredPosition;
                item.anchorMin = new Vector2(1f - max, item.anchorMin.y);
                item.anchorMax = new Vector2(1f - min, item.anchorMax.y);
                item.pivot = new Vector2(1f - item.pivot.x, item.pivot.y);
                item.anchoredPosition = new Vector2(-position.x, position.y);
            }
        }
    }
}
