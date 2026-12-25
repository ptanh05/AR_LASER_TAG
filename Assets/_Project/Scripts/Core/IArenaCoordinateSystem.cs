namespace ARLaserTag.Core
{
    /// <summary>
    /// Hệ tọa độ sân đấu. Mọi vị trí gameplay phải đi qua đây thay vì dùng tọa độ thế giới AR.
    /// </summary>
    public interface IArenaCoordinateSystem
    {
        /// <summary>Đã có gốc sân, kể cả khi đang tạm mất theo dõi.</summary>
        bool HasOrigin { get; }

        /// <summary>Có gốc sân và tọa độ hiện đáng tin. Gameplay chỉ tính trúng đích khi giá trị này là true.</summary>
        bool IsReliable { get; }

        /// <summary>
        /// Khung tọa độ tại khung hình hiện tại; <see cref="ArenaFrame.Identity"/> nếu chưa có gốc sân.
        /// Không lưu lại để dùng ở khung hình sau: AR có thể chỉnh lại tọa độ thế giới bất cứ lúc nào.
        /// </summary>
        ArenaFrame Frame { get; }
    }
}
