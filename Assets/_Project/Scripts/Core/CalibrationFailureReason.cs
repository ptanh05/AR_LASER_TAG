namespace ARLaserTag.Core
{
    /// <summary>Lý do căn chỉnh hoặc kiểm tra marker không thành công.</summary>
    public enum CalibrationFailureReason
    {
        None,
        MarkerNotFound,

        /// <summary>Các mẫu lệch nhau quá nhiều hoặc còn quá ít mẫu sau khi lọc.</summary>
        SamplesTooNoisy,
        AnchorCreationFailed,

        /// <summary>Mất theo dõi giữa lúc đang kiểm tra bằng marker B.</summary>
        TrackingLost
    }
}
