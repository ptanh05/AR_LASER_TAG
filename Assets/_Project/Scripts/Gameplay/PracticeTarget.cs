using ARLaserTag.Combat;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>
    /// Một mục tiêu tập bắn: tấm bia lơ lửng, cột mảnh và vòng tròn đánh dấu trên sàn.
    /// Hết máu thì bia biến mất rồi xuất hiện lại; cột và vòng sàn vẫn còn để biết chỗ của nó.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PracticeTarget : MonoBehaviour, IDamageable
    {
        [SerializeField] private PracticeTargetSettings _settings;

        [Tooltip("Chứa collider, hình tấm bia và thanh máu.")]
        [SerializeField] private Transform _board;
        [Tooltip("Chỉ phần hình, phóng to khi trúng đạn mà không đổi collider.")]
        [SerializeField] private Transform _boardVisual;
        [SerializeField] private Transform _pole;

        [Header("Thanh máu")]
        [SerializeField] private GameObject _healthBar;
        [Tooltip("Dài 1 đơn vị theo trục X khi đầy máu.")]
        [SerializeField] private Transform _healthFill;

        private Health _health;
        private float _respawnRemaining;
        private float _hitScaleRemaining;

        /// <summary>Tâm tấm bia trong tọa độ thế giới.</summary>
        public Vector3 BoardPosition => _board.position;

        public float CurrentHealth => _health.Current;
        public bool IsAlive => _health.IsAlive;

        private void Awake()
        {
            _health = new Health(_settings.MaxHealth);
            Restore();
        }

        /// <summary>Đặt mục tiêu theo tọa độ sân. Đối tượng cha phải trùng với khung tọa độ sân.</summary>
        public void Place(TargetPlacement placement)
        {
            Vector3 p = placement.Position;
            transform.localPosition = new Vector3(p.x, 0f, p.z);
            transform.localRotation = Quaternion.AngleAxis(placement.YawDegrees, Vector3.up);
            _board.localPosition = new Vector3(0f, p.y, 0f);

            // Cột là khối lập phương đơn vị kéo từ sàn tới tâm bia; prefab đặt nó lùi về lưng bia.
            Vector3 scale = _pole.localScale;
            _pole.localScale = new Vector3(scale.x, p.y, scale.z);
            _pole.localPosition = new Vector3(0f, p.y * 0.5f, _pole.localPosition.z);
        }

        public DamageResult TakeDamage(float amount)
        {
            DamageResult result = _health.TakeDamage(amount);
            if (!result.HasEffect) return result;

            if (result.Killed)
            {
                _respawnRemaining = _settings.RespawnSeconds;
                _board.gameObject.SetActive(false);
                return result;
            }

            _hitScaleRemaining = _settings.HitScaleSeconds;
            ShowHealth();
            return result;
        }

        /// <summary>Đầy máu và hiện lại ngay.</summary>
        public void Restore()
        {
            // Sân ẩn từ đầu nên Awake có thể chưa chạy; khi chạy nó sẽ tự đặt trạng thái ban đầu.
            if (_health == null) return;
            _health.Restore();
            _hitScaleRemaining = 0f;
            _boardVisual.localScale = Vector3.one;
            _board.gameObject.SetActive(true);
            ShowHealth();
        }

        private void Update()
        {
            if (!_health.IsAlive)
            {
                _respawnRemaining -= Time.deltaTime;
                if (_respawnRemaining <= 0f) Restore();
                return;
            }

            if (_hitScaleRemaining <= 0f) return;
            _hitScaleRemaining = Mathf.Max(_hitScaleRemaining - Time.deltaTime, 0f);
            float t = _hitScaleRemaining / _settings.HitScaleSeconds;
            _boardVisual.localScale = Vector3.one * Mathf.Lerp(1f, _settings.HitScale, t);
        }

        // Thanh máu ngắn dần về một phía và chỉ hiện khi đã mất máu.
        private void ShowHealth()
        {
            float ratio = _health.Ratio;
            _healthBar.SetActive(ratio < 1f);
            Vector3 scale = _healthFill.localScale;
            _healthFill.localScale = new Vector3(ratio, scale.y, scale.z);
            // Mặt bia quay về người chơi nên trục X của nó ngược với bên phải màn hình.
            _healthFill.localPosition = new Vector3((1f - ratio) * 0.5f, 0f, 0f);
        }
    }
}
