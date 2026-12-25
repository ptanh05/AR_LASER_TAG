namespace ARLaserTag.Core
{
    /// <summary>Tiến trình kiểm tra sai số thật bằng marker B. Chỉ chạy khi đã căn chỉnh xong.</summary>
    public enum MarkerCheckPhase
    {
        Idle,
        SearchingMarker,
        Sampling
    }
}
