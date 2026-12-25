using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>Vị trí tâm và hướng mặt của một mục tiêu trong tọa độ sân.</summary>
    public readonly struct TargetPlacement
    {
        public TargetPlacement(Vector3 position, float yawDegrees)
        {
            Position = position;
            YawDegrees = yawDegrees;
        }

        public Vector3 Position { get; }
        public float YawDegrees { get; }
    }

    /// <summary>
    /// Phép tính hình học của sân, trong tọa độ sân. Cùng đầu vào luôn cho cùng kết quả,
    /// nên hai máy có cùng gốc sân sẽ thấy mục tiêu ở cùng chỗ.
    /// </summary>
    public static class ArenaLayout
    {
        /// <summary>Khoảng cách từ một điểm tới biên sân; âm khi điểm nằm ngoài. Bỏ qua độ cao.</summary>
        public static float DistanceInside(ArenaSize size, Vector3 arenaPoint)
        {
            float side = size.Width * 0.5f - Mathf.Abs(arenaPoint.x);
            float depth = Mathf.Min(arenaPoint.z, size.Length - arenaPoint.z);
            return Mathf.Min(side, depth);
        }

        /// <summary>
        /// Vị trí của một mục tiêu. Tỉ lệ tính trên vùng đã trừ lề, nên mục tiêu luôn cách biên
        /// ít nhất <paramref name="marginMeters"/> ở mọi kích thước sân. Mặt mục tiêu quay về gốc sân.
        /// </summary>
        public static TargetPlacement Place(ArenaSize size, TargetLayout.Spot spot, float marginMeters)
        {
            float halfWidth = size.Width * 0.5f - marginMeters;
            var position = new Vector3(
                Mathf.Lerp(-halfWidth, halfWidth, spot.Across),
                spot.HeightMeters,
                Mathf.Lerp(marginMeters, size.Length - marginMeters, spot.Along));
            float yaw = Mathf.Atan2(-position.x, -position.z) * Mathf.Rad2Deg;
            return new TargetPlacement(position, yaw);
        }
    }
}
