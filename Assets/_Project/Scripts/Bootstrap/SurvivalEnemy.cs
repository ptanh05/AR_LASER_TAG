using ARLaserTag.Combat;
using ARLaserTag.Multiplayer;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Hình một robot của chế độ Sinh Tồn. Vùng va chạm chỉ để tia bắn dừng lại đúng chỗ;
    /// mất máu hay không do chủ phòng kết luận.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SurvivalEnemy : MonoBehaviour, IDamageable
    {
        [SerializeField] private SphereCollider _collider;
        [SerializeField] private GameObject _healthBar;
        [Tooltip("Dài đúng 1 đơn vị khi đầy máu.")]
        [SerializeField] private Transform _healthFill;

        private float _shownRatio = -1f;

        public bool IsShown => gameObject.activeInHierarchy;

        public void Setup(in EnemyDefinition definition)
        {
            _collider.radius = definition.RadiusMeters;
            Hide();
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        /// <param name="pose">Vị trí trong tọa độ sân.</param>
        /// <param name="viewer">Chỗ người đang nhìn, trong tọa độ thế giới.</param>
        public void Show(Pose pose, float healthRatio, Vector3 viewer)
        {
            transform.localPosition = pose.position;
            transform.localRotation = pose.rotation;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            ShowHealth(healthRatio);
            if (!_healthBar.activeSelf) return;
            Vector3 away = _healthBar.transform.position - viewer;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) _healthBar.transform.rotation = Quaternion.LookRotation(away);
        }

        private void ShowHealth(float ratio)
        {
            if (Mathf.Approximately(ratio, _shownRatio)) return;
            _shownRatio = ratio;
            _healthBar.SetActive(ratio < 1f);
            Vector3 scale = _healthFill.localScale;
            _healthFill.localScale = new Vector3(ratio, scale.y, scale.z);
            // Máu cạn dần về phía bên trái của người đang nhìn.
            _healthFill.localPosition = new Vector3((ratio - 1f) * 0.5f, 0f, 0f);
        }

        public DamageResult TakeDamage(float amount) => DamageResult.None;
    }
}
