using System;
using ARLaserTag.Combat;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>Hình và vùng trúng đạn của boss. Luật nằm trong <see cref="BossBrain"/>.</summary>
    [DisallowMultipleComponent]
    public sealed class BossTarget : MonoBehaviour, IDamageable
    {
        [SerializeField] private Transform _visual;
        [SerializeField] private Collider _body;
        [Tooltip("Có vùng trúng đạn riêng, thay cho thân boss khi bật khiên.")]
        [SerializeField] private GameObject _shield;
        [SerializeField] private Transform[] _muzzles;

        [Header("Phản hồi khi trúng")]
        [SerializeField, Min(1f)] private float _hitScale = 1.05f;
        [SerializeField, Min(0.01f)] private float _hitScaleSeconds = 0.1f;

        private BossBrain _brain;
        private float _hitScaleRemaining;
        private int _nextMuzzle;

        public event Action Defeated;

        /// <summary>Tâm boss trong tọa độ thế giới.</summary>
        public Vector3 Center => transform.position;

        public bool IsShieldUp => _shield.activeSelf;

        public void Begin(BossBrain brain)
        {
            _brain = brain;
            _hitScaleRemaining = 0f;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Đặt boss theo tọa độ sân cho khung hình này.</summary>
        public void Show(Vector3 arenaPosition, float yawDegrees, float deltaTime)
        {
            transform.localPosition = arenaPosition;
            transform.localRotation = Quaternion.AngleAxis(yawDegrees, Vector3.up);

            bool shielded = _brain.Phase == BossPhase.Shielded || _brain.Phase == BossPhase.Entering;
            if (_shield.activeSelf != shielded) _shield.SetActive(shielded);
            // Chỉ một vùng trúng đạn hoạt động, nếu không vụ nổ sẽ tính sát thương hai lần.
            _body.enabled = !shielded;

            _hitScaleRemaining = Mathf.Max(_hitScaleRemaining - deltaTime, 0f);
            float hit = Mathf.Lerp(1f, _hitScale, _hitScaleRemaining / _hitScaleSeconds);
            _visual.localScale = Vector3.one * (hit * Mathf.SmoothStep(0.2f, 1f, _brain.EnterProgress));
        }

        /// <summary>Đầu nòng của phát tiếp theo, luân phiên trái phải.</summary>
        public Vector3 NextMuzzle()
        {
            _nextMuzzle = (_nextMuzzle + 1) % _muzzles.Length;
            return _muzzles[_nextMuzzle].position;
        }

        public DamageResult TakeDamage(float amount)
        {
            DamageResult result = _brain.TakeDamage(amount);
            if (result.HasEffect) _hitScaleRemaining = _hitScaleSeconds;
            if (result.Killed) Defeated?.Invoke();
            return result;
        }
    }
}
