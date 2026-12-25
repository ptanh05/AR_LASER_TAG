namespace ARLaserTag.Core
{
    /// <summary>Vì sao marker đang nhìn thấy (hoặc không thấy) chưa dùng để lấy mẫu được.</summary>
    public enum MarkerViewIssue
    {
        None,
        NotVisible,
        TooFar,
        TooClose,
        TooOblique
    }
}
