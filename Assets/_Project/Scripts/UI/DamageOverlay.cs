using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>
    /// Màn hình đỏ lên khi người chơi trúng đạn, kèm vạch cong chỉ hướng kẻ bắn. Gần hết máu thì mép màn hình đỏ theo nhịp tim.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DamageOverlay : MonoBehaviour
    {
        [Header("Lớp đỏ")]
        [Tooltip("Đậm ở mép màn hình.")]
        [SerializeField] private Graphic _edge;
        [Tooltip("Phủ đều cả màn hình; phải nhạt để vẫn thấy phòng thật.")]
        [SerializeField] private Graphic _wash;
        [SerializeField, Range(0f, 1f)] private float _edgeAlpha = 1f;
        [SerializeField, Range(0f, 0.6f)] private float _washAlpha = 0.3f;
        [SerializeField, Min(0.1f)] private float _fadeSeconds = 0.9f;
        [Tooltip("Phát trúng nhẹ nhất cũng đỏ tới mức này.")]
        [SerializeField, Range(0f, 1f)] private float _weakestHit = 0.55f;
        [Tooltip("Mất bấy nhiêu phần máu trong một phát thì đỏ hết mức.")]
        [SerializeField, Range(0.05f, 1f)] private float _strongestHitRatio = 0.4f;

        [Header("Gần hết máu")]
        [SerializeField, Range(0f, 1f)] private float _criticalAlpha = 0.6f;
        [Tooltip("Chậm hơn 3 nhịp mỗi giây để không gây khó chịu cho người nhạy với ánh sáng nhấp nháy.")]
        [SerializeField, Range(0.2f, 2f)] private float _beatsPerSecond = 1f;

        [Header("Hướng bị bắn")]
        [Tooltip("Mỗi vạch quay quanh tâm màn hình. Hết vạch trống thì dùng lại vạch cũ nhất.")]
        [SerializeField] private Graphic[] _arcs;
        [SerializeField, Min(0.1f)] private float _arcSeconds = 1.6f;

        private Vector3[] _sources;
        private float[] _arcLeft;
        private Transform _viewer;
        private float _level;
        private float _beat;
        private bool _critical;

        /// <summary>Độ đỏ của phát trúng gần nhất, từ 0 tới 1.</summary>
        public float Level => _level;

        public void Setup(Transform viewer)
        {
            _viewer = viewer;
            _sources = new Vector3[_arcs.Length];
            _arcLeft = new float[_arcs.Length];
            Clear();
        }

        /// <param name="healthRatio">Phần máu vừa mất, từ 0 tới 1.</param>
        /// <param name="source">Chỗ kẻ bắn trong tọa độ thế giới; null khi không biết.</param>
        public void Show(float healthRatio, Vector3? source)
        {
            float hit = Mathf.Lerp(_weakestHit, 1f, healthRatio / _strongestHitRatio);
            // Trúng liên tiếp thì đỏ dần lên chứ không nhấp nháy.
            _level = Mathf.Min(1f, Mathf.Max(hit, _level + hit * 0.5f));
            if (source.HasValue) ShowArc(source.Value);
            Refresh();
        }

        /// <summary>Bật nhịp đỏ báo gần hết máu.</summary>
        public void SetCritical(bool critical)
        {
            if (_critical == critical) return;
            _critical = critical;
            _beat = 0f;
        }

        public void Clear()
        {
            // Có thể được gọi khi scene đang đóng hoặc trước Setup.
            _level = 0f;
            _critical = false;
            if (_arcLeft == null) return;
            for (int i = 0; i < _arcLeft.Length; i++) _arcLeft[i] = 0f;
            Refresh();
        }

        /// <summary>Góc quay của vạch: phía trước ở trên, bên phải ở bên phải, sau lưng ở dưới.</summary>
        public static float ArcAngle(Transform viewer, Vector3 source)
        {
            Vector3 forward = viewer.forward;
            // Chĩa máy thẳng xuống sàn hay lên trần thì hướng trước mặt là cạnh trên của máy.
            if (Mathf.Abs(forward.y) > 0.95f) forward = forward.y < 0f ? viewer.up : -viewer.up;
            forward.y = 0f;
            Vector3 toSource = source - viewer.position;
            toSource.y = 0f;
            if (toSource.sqrMagnitude < 1e-4f) return 0f;
            return -Vector3.SignedAngle(forward, toSource, Vector3.up);
        }

        private void ShowArc(Vector3 source)
        {
            int oldest = 0;
            for (int i = 1; i < _arcs.Length; i++)
                if (_arcLeft[i] < _arcLeft[oldest]) oldest = i;
            _sources[oldest] = source;
            _arcLeft[oldest] = _arcSeconds;
        }

        private void LateUpdate()
        {
            if (_arcLeft == null) return;
            float step = Time.deltaTime;
            _level = Mathf.Max(0f, _level - step / _fadeSeconds);
            if (_critical) _beat = (_beat + step * _beatsPerSecond) % 1f;
            for (int i = 0; i < _arcLeft.Length; i++) _arcLeft[i] = Mathf.Max(0f, _arcLeft[i] - step);
            Refresh();
        }

        private void Refresh()
        {
            float pulse = _critical ? _criticalAlpha * (0.6f - 0.4f * Mathf.Cos(_beat * 2f * Mathf.PI)) : 0f;
            SetAlpha(_edge, Mathf.Max(_level * _edgeAlpha, pulse));
            SetAlpha(_wash, _level * _washAlpha);
            for (int i = 0; i < _arcs.Length; i++)
            {
                // Giữ rõ trong nửa đầu rồi mới mờ đi.
                SetAlpha(_arcs[i], Mathf.Clamp01(_arcLeft[i] / _arcSeconds * 2f));
                if (_arcLeft[i] > 0f)
                    _arcs[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, ArcAngle(_viewer, _sources[i]));
            }
        }

        // Lớp trong suốt hoàn toàn vẫn tốn sức vẽ cả màn hình nên phải tắt hẳn.
        private static void SetAlpha(Graphic graphic, float alpha)
        {
            if (graphic == null) return;
            bool visible = alpha > 0.004f;
            if (graphic.enabled != visible) graphic.enabled = visible;
            if (!visible) return;
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }
    }
}
