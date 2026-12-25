using System;
using ARLaserTag.Combat;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    public enum BossPhase
    {
        /// <summary>Đang bay vào sân; chưa bắn và chưa bị thương.</summary>
        Entering,
        /// <summary>Lộ lõi, bắn trúng thì mất máu.</summary>
        Exposed,
        /// <summary>Bật khiên, bắn trúng không mất máu.</summary>
        Shielded,
        Defeated
    }

    /// <summary>Luật của boss: các giai đoạn, máu và nhịp bắn. Không biết gì về hình ảnh.</summary>
    public sealed class BossBrain
    {
        private readonly BossSettings _settings;
        private readonly Health _health;
        private float _phaseTime;
        private float _fireRemaining;

        public BossBrain(BossSettings settings)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _health = new Health(settings.MaxHealth);
            _fireRemaining = settings.FireSeconds;
        }

        public BossPhase Phase { get; private set; } = BossPhase.Entering;

        public float HealthRatio => _health.Ratio;

        /// <summary>Máu đã thấp nên bắn nhanh hơn.</summary>
        public bool IsEnraged => HealthRatio <= _settings.EnragedHealthRatio;

        /// <summary>Đã vào sân được bao nhiêu phần, từ 0 tới 1.</summary>
        public float EnterProgress =>
            Phase == BossPhase.Entering ? Mathf.Clamp01(_phaseTime / _settings.EnterSeconds) : 1f;

        /// <summary>Số giây kể từ khi vào sân xong.</summary>
        public float FightSeconds { get; private set; }

        /// <summary>Trả về true nếu boss bắn trong nhịp này.</summary>
        public bool Tick(float deltaTime)
        {
            if (Phase == BossPhase.Defeated) return false;

            _phaseTime += deltaTime;
            if (Phase == BossPhase.Entering)
            {
                if (_phaseTime < _settings.EnterSeconds) return false;
                deltaTime = _phaseTime - _settings.EnterSeconds;
                Enter(BossPhase.Exposed, deltaTime);
            }

            float length = Phase == BossPhase.Exposed ? _settings.ExposedSeconds : _settings.ShieldedSeconds;
            if (_phaseTime >= length)
                Enter(Phase == BossPhase.Exposed ? BossPhase.Shielded : BossPhase.Exposed, _phaseTime - length);

            FightSeconds += deltaTime;
            _fireRemaining -= deltaTime;
            if (_fireRemaining > 0f) return false;
            _fireRemaining = IsEnraged ? _settings.EnragedFireSeconds : _settings.FireSeconds;
            return true;
        }

        public DamageResult TakeDamage(float amount)
        {
            if (Phase == BossPhase.Defeated) return DamageResult.None;
            if (Phase != BossPhase.Exposed) return DamageResult.BlockedHit;

            DamageResult result = _health.TakeDamage(amount);
            if (result.Killed) Phase = BossPhase.Defeated;
            return result;
        }

        private void Enter(BossPhase phase, float carriedTime)
        {
            Phase = phase;
            _phaseTime = carriedTime;
        }
    }
}
