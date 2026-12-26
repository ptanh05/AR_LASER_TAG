using UnityEngine;

namespace ARLaserTag.AR
{
    /// <summary>Đọc vị trí marker in giấy. Là interface để test thay bằng bản giả.</summary>
    public interface IMarkerTracker
    {
        /// <summary>Bật nhận diện marker. Gọi nhiều lần không sao.</summary>
        void StartDetection();

        /// <summary>Tắt nhận diện marker để máy đỡ nặng. Gọi nhiều lần không sao.</summary>
        void StopDetection();

        /// <summary>
        /// Trả về true nếu marker đang được theo dõi đầy đủ ngay lúc này. Vị trí cũ
        /// (marker đã khuất) không được tính.
        /// </summary>
        /// <param name="markerName">Tên ảnh trong thư viện marker.</param>
        /// <param name="worldPose">Tâm marker; up là pháp tuyến ảnh, forward là cạnh trên của ảnh.</param>
        bool TryGetMarkerPose(string markerName, out Pose worldPose);
    }
}
