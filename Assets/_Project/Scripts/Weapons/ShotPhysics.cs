using ARLaserTag.Combat;
using ARLaserTag.Core;
using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>
    /// Tìm vật bị bắn trúng. Sân được đặt lại mỗi khung hình nên phải gọi
    /// <see cref="Physics.SyncTransforms"/> một lần trước khi dùng trong khung hình đó.
    /// </summary>
    public static class ShotPhysics
    {
        private const int k_MaxBlastColliders = 32;
        private static readonly Collider[] s_BlastColliders = new Collider[k_MaxBlastColliders];

        /// <summary>
        /// Vật gần nhất trên đoạn đường dài <paramref name="distance"/>. Sàn sân cũng chặn đạn, vì
        /// sàn thật không có collider. <paramref name="radius"/> bằng 0 là tia mảnh.
        /// </summary>
        public static bool TryFindHit(
            Vector3 origin, Vector3 direction, float distance, float radius, int mask, in ArenaFrame arena,
            out ShotHit hit)
        {
            bool found = false;
            hit = default;

            // Đạn chỉ chạm sàn từ phía trên, và chạm khi mép dưới của nó tới sàn.
            float height = origin.y - arena.Origin.y - radius;
            if (direction.y < 0f && height >= 0f && height <= -direction.y * distance)
            {
                distance = height / -direction.y;
                Vector3 point = origin + direction * distance;
                point.y = arena.Origin.y;
                hit = new ShotHit(point, null);
                found = true;
            }

            bool blocked = radius > 0f
                ? Physics.SphereCast(origin, radius, direction, out RaycastHit cast, distance, mask, QueryTriggerInteraction.Ignore)
                : Physics.Raycast(origin, direction, out cast, distance, mask, QueryTriggerInteraction.Ignore);
            if (!blocked) return found;

            hit = new ShotHit(cast.point, cast.collider.GetComponentInParent<IDamageable>());
            return true;
        }

        /// <summary>Gây sát thương vụ nổ. Mục tiêu trúng trực tiếp nhận đủ sát thương.</summary>
        public static HitSummary ApplyBlast(in ShotHit hit, WeaponDefinition weapon, int mask)
        {
            HitSummary summary = default;
            if (hit.Target != null) summary.Add(hit.Target.TakeDamage(weapon.Damage));

            int count = Physics.OverlapSphereNonAlloc(
                hit.Point, weapon.BlastRadiusMeters, s_BlastColliders, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = s_BlastColliders[i];
                s_BlastColliders[i] = null;
                var target = collider.GetComponentInParent<IDamageable>();
                if (target == null || ReferenceEquals(target, hit.Target)) continue;

                float distance = Vector3.Distance(hit.Point, collider.ClosestPoint(hit.Point));
                summary.Add(target.TakeDamage(BlastDamage.At(
                    distance, weapon.BlastRadiusMeters, weapon.Damage, weapon.BlastEdgeDamageRatio)));
            }
            return summary;
        }
    }
}
