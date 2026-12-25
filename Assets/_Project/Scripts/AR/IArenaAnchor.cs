using System;
using UnityEngine;

namespace ARLaserTag.AR
{
    /// <summary>Điểm neo giữ gốc sân. Vị trí và hướng có thể đổi ở mỗi khung hình.</summary>
    public interface IArenaAnchor
    {
        Pose WorldPose { get; }
        bool IsTracking { get; }

        /// <summary>Gỡ điểm neo khỏi phiên AR. Gọi nhiều lần không sao.</summary>
        void Remove();
    }

    public interface IArenaAnchorFactory
    {
        /// <summary>
        /// Tạo điểm neo. <paramref name="onCompleted"/> được gọi đúng một lần trên luồng chính,
        /// có thể ngay trong lời gọi này; tham số là null nếu tạo không được.
        /// </summary>
        void Create(Pose worldPose, Action<IArenaAnchor> onCompleted);
    }
}
