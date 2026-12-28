using System.Collections.Generic;
using ARLaserTag.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>
    /// Danh sách kéo được của bảng xếp hạng chung. Chỉ có đủ dòng để phủ khung nhìn; kéo tới đâu thì dùng lại tới đó.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OnlineRowList : MonoBehaviour
    {
        [SerializeField] private ScrollRect _scroll;
        [Tooltip("Phủ kín khung nhìn cao nhất cộng một dòng. Số chẵn thì màu xen kẽ không nhảy khi kéo.")]
        [SerializeField] private OnlineRow[] _rows;
        [Tooltip("Khoảng cách giữa hai dòng liền nhau.")]
        [SerializeField, Min(1f)] private float _rowStep = 72f;
        [SerializeField] private AvatarSet _avatars;

        private IReadOnlyList<OnlineEntry> _entries;
        private int _mine;
        private int _first;

        /// <param name="mine">Vị trí của người chơi trên máy này trong danh sách; -1 nếu không có.</param>
        public void Show(IReadOnlyList<OnlineEntry> entries, int mine)
        {
            _entries = entries;
            _mine = mine;
            float height = entries.Count * _rowStep;
            float hidden = Mathf.Max(0f, height - _scroll.viewport.rect.height);
            _scroll.StopMovement();
            _scroll.content.sizeDelta = new Vector2(0f, height);
            // Mở ra là thấy ngay dòng của mình ở giữa khung.
            float top = mine < 0 ? 0f : (mine + 0.5f) * _rowStep - _scroll.viewport.rect.height * 0.5f;
            _scroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(top, 0f, hidden));
            _first = -1;
            PlaceRows();
        }

        private void Awake() => _scroll.onValueChanged.AddListener(_ => PlaceRows());

        private void PlaceRows()
        {
            if (_entries == null) return;
            int last = Mathf.Max(0, _entries.Count - _rows.Length);
            int first = Mathf.Clamp(Mathf.FloorToInt(_scroll.content.anchoredPosition.y / _rowStep), 0, last);
            if (first == _first) return;
            _first = first;
            for (int i = first; i < first + _rows.Length; i++)
            {
                OnlineRow row = _rows[i % _rows.Length];
                bool used = i < _entries.Count;
                row.gameObject.SetActive(used);
                if (!used) continue;
                ((RectTransform)row.transform).anchoredPosition = new Vector2(0f, -i * _rowStep);
                row.Show(i + 1, _entries[i], i == _mine, _avatars);
            }
        }
    }
}
