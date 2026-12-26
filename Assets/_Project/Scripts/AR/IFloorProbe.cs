using UnityEngine;

namespace ARLaserTag.AR
{
    /// <summary>Tìm mặt sàn mà người chơi đang nhìn vào. Là interface để test thay bằng bản giả.</summary>
    public interface IFloorProbe
    {
        /// <summary>
        /// Trả về true nếu tia nhìn chạm một mặt phẳng ngang đã phát hiện, nằm thấp hơn camera ít nhất
        /// <paramref name="minDropMeters"/>. Có nhiều mặt chồng nhau (bàn và sàn) thì lấy mặt thấp nhất.
        /// </summary>
        bool TryGetFloor(Ray view, float minDropMeters, out Vector3 worldPoint);
    }
}
