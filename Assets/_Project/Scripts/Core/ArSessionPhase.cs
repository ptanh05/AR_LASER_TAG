namespace ARLaserTag.Core
{
    /// <summary>Các bước từ lúc mở ứng dụng đến khi phiên AR chạy.</summary>
    public enum ArSessionPhase
    {
        NotStarted,
        CheckingSupport,
        InstallingServices,
        RequestingCameraPermission,
        Starting,
        Running,
        Failed
    }
}
