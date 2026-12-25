using ARLaserTag.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>
    /// Máu boss, thông báo khi boss tới và khi bị hạ, mũi tên chỉ về mối nguy ngoài màn hình
    /// và chớp đỏ khi người chơi trúng đạn.
    /// </summary>
    public sealed class BossHud : MonoBehaviour
    {
        [Header("Thanh máu")]
        [SerializeField] private GameObject _bar;
        [SerializeField] private RectTransform _fill;
        [SerializeField] private Graphic _fillGraphic;
        [SerializeField] private Color _healthColor = new Color(1f, 0.54f, 0f);
        [SerializeField] private Color _shieldColor = new Color(0.72f, 0.45f, 1f);
        [Tooltip("Chỉ hiện khi boss bật khiên.")]
        [SerializeField] private GameObject _shieldLabel;

        [Header("Thông báo")]
        [SerializeField] private GameObject _arrivedBanner;
        [SerializeField] private GameObject _defeatedBanner;
        [SerializeField, Min(0.1f)] private float _bannerSeconds = 2.5f;

        [Header("Mũi tên")]
        [SerializeField] private RectTransform _arrow;
        [Tooltip("Khoảng cách từ giữa màn hình, theo tỉ lệ nửa chiều rộng và nửa chiều cao.")]
        [SerializeField] private Vector2 _arrowRatio = new Vector2(0.55f, 0.5f);
        [Tooltip("Vật thể sát mép màn hình vẫn coi là ngoài tầm nhìn.")]
        [SerializeField, Range(0f, 0.4f)] private float _edge = 0.05f;

        [Header("Trúng đạn")]
        [SerializeField] private Graphic _flash;
        [SerializeField, Range(0f, 1f)] private float _flashAlpha = 0.55f;
        [SerializeField, Min(0.1f)] private float _flashSeconds = 0.6f;
        [SerializeField] private TMP_Text _penaltyText;
        [SerializeField, Min(0.1f)] private float _penaltySeconds = 1.2f;

        private BossEncounter _boss;
        private Camera _camera;
        private float _bannerRemaining;
        private float _flashRemaining;
        private float _penaltyRemaining;

        public void Setup(BossEncounter boss, Camera playerCamera)
        {
            _boss = boss;
            _camera = playerCamera;
            Clear();
        }

        /// <summary>Xóa thông báo cũ khi bắt đầu ván mới.</summary>
        public void Clear()
        {
            _bannerRemaining = _flashRemaining = _penaltyRemaining = 0f;
            Refresh();
        }

        public void ShowArrived() => ShowBanner(_arrivedBanner);

        public void ShowDefeated() => ShowBanner(_defeatedBanner);

        public void ShowPlayerHit(int penalty)
        {
            _flashRemaining = _flashSeconds;
            _penaltyRemaining = _penaltySeconds;
            _penaltyText.SetText("-{0}", penalty);
        }

        private void ShowBanner(GameObject banner)
        {
            _arrivedBanner.SetActive(banner == _arrivedBanner);
            _defeatedBanner.SetActive(banner == _defeatedBanner);
            _bannerRemaining = _bannerSeconds;
        }

        // Lớp chớp đỏ nằm ngoài khối này nên không tự tắt theo.
        private void OnDisable()
        {
            _flashRemaining = 0f;
            if (_flash != null) _flash.enabled = false;
        }

        private void LateUpdate()
        {
            if (_boss == null) return;
            _bannerRemaining -= Time.deltaTime;
            _flashRemaining -= Time.deltaTime;
            _penaltyRemaining -= Time.deltaTime;
            Refresh();
        }

        private void Refresh()
        {
            if (_bannerRemaining <= 0f)
            {
                Show(_arrivedBanner, false);
                Show(_defeatedBanner, false);
            }
            Show(_penaltyText.gameObject, _penaltyRemaining > 0f);
            bool flashing = _flashRemaining > 0f;
            if (_flash.enabled != flashing) _flash.enabled = flashing;
            if (flashing)
            {
                Color color = _flash.color;
                color.a = _flashAlpha * _flashRemaining / _flashSeconds;
                _flash.color = color;
            }

            BossBrain brain = _boss.Brain;
            Show(_bar, brain != null);
            if (brain == null)
            {
                Show(_arrow.gameObject, false);
                return;
            }
            bool shielded = brain.Phase == BossPhase.Shielded;
            Show(_shieldLabel, shielded);
            Color bar = shielded ? _shieldColor : _healthColor;
            if (_fillGraphic.color != bar) _fillGraphic.color = bar;
            var anchor = new Vector2(brain.HealthRatio, 1f);
            if (_fill.anchorMax != anchor) _fill.anchorMax = anchor;
            RefreshArrow();
        }

        // Cầu năng lượng gần nhất được ưu tiên vì nó sắp chạm tới người chơi.
        private void RefreshArrow()
        {
            Vector3 player = _camera.transform.position;
            float nearest = float.MaxValue;
            Vector2 direction = default;
            // foreach qua IReadOnlyList cấp phát bộ nhớ mỗi khung hình.
            for (int i = 0; i < _boss.Orbs.Count; i++)
            {
                BossOrb orb = _boss.Orbs[i];
                if (!orb.IsFlying) continue;
                Vector3 position = orb.transform.position;
                float distance = (position - player).sqrMagnitude;
                if (distance >= nearest || !IsOffScreen(position, out Vector2 toOrb)) continue;
                nearest = distance;
                direction = toOrb;
            }

            bool visible = nearest < float.MaxValue || IsOffScreen(_boss.Boss.Center, out direction);
            Show(_arrow.gameObject, visible);
            if (!visible) return;
            Vector2 half = ((RectTransform)_arrow.parent).rect.size * 0.5f;
            _arrow.anchoredPosition = Vector2.Scale(direction, Vector2.Scale(half, _arrowRatio));
            _arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        private bool IsOffScreen(Vector3 worldPosition, out Vector2 direction)
        {
            // Hướng tính theo góc nhìn chứ không theo điểm chiếu, vì điểm chiếu bị lật khi vật ở sau lưng.
            Vector3 local = _camera.transform.InverseTransformPoint(worldPosition);
            var side = new Vector2(local.x, local.y);
            direction = side.sqrMagnitude > 1e-6f ? side.normalized : Vector2.right;
            if (local.z <= 0f)
            {
                // Ở sau lưng thì chỉ sang trái hoặc phải để người chơi quay người.
                direction = local.x < 0f ? Vector2.left : Vector2.right;
                return true;
            }
            Vector3 view = _camera.WorldToViewportPoint(worldPosition);
            return view.x < _edge || view.x > 1f - _edge || view.y < _edge || view.y > 1f - _edge;
        }

        private static void Show(GameObject target, bool visible)
        {
            if (target.activeSelf != visible) target.SetActive(visible);
        }
    }
}
