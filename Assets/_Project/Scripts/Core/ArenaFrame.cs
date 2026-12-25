using UnityEngine;

namespace ARLaserTag.Core
{
    /// <summary>
    /// Phép đổi tọa độ giữa thế giới AR và sân đấu. Sân chỉ có vị trí và góc xoay ngang;
    /// phương thẳng đứng luôn theo trọng lực nên marker hoặc anchor nghiêng không làm nghiêng sân.
    /// </summary>
    public readonly struct ArenaFrame
    {
        // Dưới ngưỡng này trục forward gần như thẳng đứng nên không còn cho biết hướng ngang.
        const float k_MinHorizontalSqr = 1e-4f;

        public static readonly ArenaFrame Identity = new(Vector3.zero, 0f);

        public ArenaFrame(Vector3 origin, float yawDegrees)
        {
            Origin = origin;
            YawDegrees = yawDegrees;
        }

        /// <summary>Gốc sân trong tọa độ thế giới.</summary>
        public Vector3 Origin { get; }

        /// <summary>Góc xoay quanh trục đứng của trục +Z sân so với trục +Z thế giới, khoảng (-180, 180].</summary>
        public float YawDegrees { get; }

        Quaternion Rotation => Quaternion.AngleAxis(YawDegrees, Vector3.up);
        Quaternion InverseRotation => Quaternion.AngleAxis(-YawDegrees, Vector3.up);

        /// <summary>Lấy vị trí và góc xoay ngang của một pose, bỏ phần nghiêng.</summary>
        public static ArenaFrame FromPose(Pose pose) => new(pose.position, HorizontalYaw(pose.rotation));

        /// <summary>Góc xoay ngang (độ) của trục forward sau khi chiếu xuống mặt phẳng ngang.</summary>
        public static float HorizontalYaw(Quaternion rotation)
        {
            Vector3 heading = rotation * Vector3.forward;
            if (heading.x * heading.x + heading.z * heading.z < k_MinHorizontalSqr)
            {
                // Forward chỉ thẳng lên hoặc xuống: hướng ngang lúc này nằm ở trục up.
                Vector3 up = rotation * Vector3.up;
                heading = heading.y > 0f ? -up : up;
            }
            return Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg;
        }

        public Vector3 WorldToArena(Vector3 worldPoint) => InverseRotation * (worldPoint - Origin);

        public Vector3 ArenaToWorld(Vector3 arenaPoint) => Rotation * arenaPoint + Origin;

        public Vector3 WorldToArenaDirection(Vector3 worldDirection) => InverseRotation * worldDirection;

        public Vector3 ArenaToWorldDirection(Vector3 arenaDirection) => Rotation * arenaDirection;

        public Pose WorldToArena(Pose worldPose) =>
            new(WorldToArena(worldPose.position), InverseRotation * worldPose.rotation);

        public Pose ArenaToWorld(Pose arenaPose) =>
            new(ArenaToWorld(arenaPose.position), Rotation * arenaPose.rotation);
    }
}
