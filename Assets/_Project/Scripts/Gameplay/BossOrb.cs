using System;
using ARLaserTag.Combat;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>Quả cầu năng lượng bay chậm về phía người chơi và có thể bắn vỡ.</summary>
    [DisallowMultipleComponent]
    public sealed class BossOrb : MonoBehaviour, IDamageable
    {
        private float _healthRemaining;

        public event Action<BossOrb> Destroyed;

        public bool IsFlying => _healthRemaining > 0f;

        public void Launch(Vector3 arenaPosition, float health)
        {
            _healthRemaining = health;
            transform.localPosition = arenaPosition;
            gameObject.SetActive(true);
        }

        /// <summary>Bay thẳng về phía người chơi; trả về true khi đã tới nơi.</summary>
        public bool Fly(Vector3 arenaTarget, float step, float reachMeters)
        {
            Vector3 position = Vector3.MoveTowards(transform.localPosition, arenaTarget, step);
            transform.localPosition = position;
            return (arenaTarget - position).sqrMagnitude <= reachMeters * reachMeters;
        }

        public void Hide()
        {
            _healthRemaining = 0f;
            gameObject.SetActive(false);
        }

        public DamageResult TakeDamage(float amount)
        {
            if (!IsFlying || amount <= 0f) return DamageResult.None;
            float applied = Mathf.Min(amount, _healthRemaining);
            _healthRemaining -= applied;
            bool killed = _healthRemaining <= 0f;
            if (killed)
            {
                Hide();
                Destroyed?.Invoke(this);
            }
            return new DamageResult(applied, killed);
        }
    }
}
