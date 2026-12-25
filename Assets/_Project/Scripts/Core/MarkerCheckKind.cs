namespace ARLaserTag.Core
{
    /// <summary>Loại phép đo chạy sau khi đã có gốc sân.</summary>
    public enum MarkerCheckKind
    {
        /// <summary>Đo marker B và so với thước.</summary>
        MarkerB,

        /// <summary>Quét lại marker A để biết gốc sân đã trôi bao nhiêu.</summary>
        Drift
    }
}
