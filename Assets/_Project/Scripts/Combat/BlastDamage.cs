using UnityEngine;

namespace ARLaserTag.Combat
{
    /// <summary>Sát thương của vụ nổ theo khoảng cách tới tâm.</summary>
    public static class BlastDamage
    {
        /// <summary>
        /// Giảm đều từ <paramref name="damage"/> ở tâm xuống <paramref name="edgeRatio"/> lần ở mép;
        /// ngoài bán kính thì bằng 0.
        /// </summary>
        public static float At(float distance, float radius, float damage, float edgeRatio)
        {
            if (radius <= 0f || distance > radius) return 0f;
            return damage * Mathf.Lerp(1f, edgeRatio, distance / radius);
        }
    }
}
