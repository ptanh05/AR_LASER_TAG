namespace ARLaserTag.Core
{
    /// <summary>Lý do phiên AR không khởi động được.</summary>
    public enum ArFailureReason
    {
        None,
        DeviceNotSupported,
        ServicesInstallFailed,

        /// <summary>Người dùng từ chối nhưng ứng dụng vẫn được phép hỏi lại.</summary>
        CameraPermissionDenied,

        /// <summary>Hệ thống không cho hỏi lại; người dùng phải mở phần Cài đặt.</summary>
        CameraPermissionBlocked,
        Unknown
    }
}
