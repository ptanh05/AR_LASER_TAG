namespace ARLaserTag.Core
{
    /// <summary>Các trạng thái của việc đặt gốc tọa độ sân bằng marker A.</summary>
    public enum CalibrationPhase
    {
        NotStarted,
        SearchingMarker,

        /// <summary>Đang lấy mẫu marker A, gồm cả lúc chờ tạo anchor sau khi đủ mẫu.</summary>
        Sampling,
        Calibrated,

        /// <summary>Mất theo dõi: vẫn còn gốc sân nhưng tọa độ hiện không đáng tin.</summary>
        Suspended,

        /// <summary>Mất theo dõi quá lâu; phải quét lại marker A.</summary>
        NeedsRescan,
        Failed
    }
}
