using System;

namespace ARLaserTag.Core
{
    /// <summary>Các mặt phẳng ngang (sàn, mặt bàn) mà AR đã nhận ra.</summary>
    public interface IArPlaneService
    {
        /// <summary>Số mặt phẳng ngang hướng lên, không tính mặt phẳng đã gộp vào mặt phẳng khác.</summary>
        int HorizontalPlaneCount { get; }

        /// <summary>Gọi khi <see cref="HorizontalPlaneCount"/> thay đổi.</summary>
        event Action PlanesChanged;
    }
}
