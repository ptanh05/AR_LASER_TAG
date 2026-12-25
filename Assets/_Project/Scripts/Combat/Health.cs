using System;

namespace ARLaserTag.Combat
{
    /// <summary>Lượng máu của một đối tượng.</summary>
    public sealed class Health
    {
        public Health(float max)
        {
            if (!(max > 0f) || float.IsInfinity(max))
                throw new ArgumentOutOfRangeException(nameof(max), max, "Máu tối đa phải là số dương.");
            Max = max;
            Current = max;
        }

        public float Max { get; }
        public float Current { get; private set; }
        public float Ratio => Current / Max;
        public bool IsAlive => Current > 0f;

        /// <summary>Trừ máu. Sát thương không dương hoặc không phải số thì bỏ qua, nên không thể dùng để hồi máu.</summary>
        public DamageResult TakeDamage(float amount)
        {
            if (!IsAlive || !(amount > 0f)) return DamageResult.None;

            float applied = Math.Min(amount, Current);
            Current -= applied;
            return new DamageResult(applied, killed: !IsAlive);
        }

        public void Restore() => Current = Max;
    }
}
