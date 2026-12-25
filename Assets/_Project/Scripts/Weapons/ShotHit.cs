using ARLaserTag.Combat;
using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>Điểm một phát bắn chạm vào, tính trong tọa độ thế giới.</summary>
    public readonly struct ShotHit
    {
        public ShotHit(Vector3 point, IDamageable target)
        {
            Point = point;
            Target = target;
        }

        public Vector3 Point { get; }

        /// <summary>null khi chạm sàn hoặc vật không có máu.</summary>
        public IDamageable Target { get; }
    }
}
