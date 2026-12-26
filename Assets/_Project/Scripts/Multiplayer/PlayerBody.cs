using ARLaserTag.Core;
using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    /// <summary>
    /// Vùng trúng đạn: hình nhộng đứng từ sàn tới đỉnh đầu, suy ra từ vị trí điện thoại.
    /// Chỉ là ước lượng, vì game không biết tư thế thật của người cầm máy.
    /// </summary>
    public readonly struct PlayerBody
    {
        public PlayerBody(Pose phone, MultiplayerSettings settings)
        {
            float yaw = ArenaFrame.HorizontalYaw(phone.rotation) * Mathf.Deg2Rad;
            var forward = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            Vector3 center = phone.position - forward * settings.BodyBehindPhoneMeters;
            Radius = settings.BodyRadiusMeters;
            Height = Mathf.Max(phone.position.y + settings.HeadAbovePhoneMeters, 2f * Radius);
            Foot = new Vector3(center.x, 0f, center.z);
        }

        /// <summary>Điểm dưới chân, trên mặt sàn của sân.</summary>
        public Vector3 Foot { get; }
        public float Radius { get; }
        public float Height { get; }

        /// <summary>Khoảng cách từ một điểm tới mặt ngoài; bằng 0 nếu ở bên trong.</summary>
        public float DistanceTo(Vector3 point)
        {
            float y = Mathf.Clamp(point.y, Radius, Height - Radius);
            return Mathf.Max(0f, Vector3.Distance(point, new Vector3(Foot.x, y, Foot.z)) - Radius);
        }

        /// <summary>Tia bắn có chạm không; <paramref name="padding"/> là bán kính viên đạn.</summary>
        public bool TryHit(Vector3 origin, Vector3 direction, float maxDistance, float padding, out float distance)
        {
            distance = 0f;
            if (DistanceTo(origin) <= padding) return true;

            float radius = Radius + padding;
            float low = Radius;
            float high = Height - Radius;
            float best = float.PositiveInfinity;

            float dx = origin.x - Foot.x;
            float dz = origin.z - Foot.z;
            float a = direction.x * direction.x + direction.z * direction.z;
            if (a > 1e-8f)
            {
                float b = dx * direction.x + dz * direction.z;
                float d = b * b - a * (dx * dx + dz * dz - radius * radius);
                if (d >= 0f)
                {
                    float t = (-b - Mathf.Sqrt(d)) / a;
                    float y = origin.y + direction.y * t;
                    if (t >= 0f && y >= low && y <= high) best = t;
                }
            }
            best = Mathf.Min(best, SphereDistance(origin, direction, new Vector3(Foot.x, low, Foot.z), radius));
            best = Mathf.Min(best, SphereDistance(origin, direction, new Vector3(Foot.x, high, Foot.z), radius));
            if (!(best <= maxDistance)) return false;
            distance = best;
            return true;
        }

        private static float SphereDistance(Vector3 origin, Vector3 direction, Vector3 center, float radius)
        {
            Vector3 offset = origin - center;
            float b = Vector3.Dot(offset, direction);
            float d = b * b - (offset.sqrMagnitude - radius * radius);
            if (d < 0f) return float.PositiveInfinity;
            float t = -b - Mathf.Sqrt(d);
            return t >= 0f ? t : float.PositiveInfinity;
        }
    }
}
