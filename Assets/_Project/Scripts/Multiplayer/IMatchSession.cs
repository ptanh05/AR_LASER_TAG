namespace ARLaserTag.Multiplayer
{
    /// <summary>
    /// Trận đang chơi, nhìn từ máy này: qua Wi-Fi (<see cref="NetSession"/>) hoặc một mình trên máy
    /// (<see cref="SoloSession"/>). Phần hình và HUD chỉ cần biết chừng này.
    /// </summary>
    public interface IMatchSession
    {
        RoomClient Client { get; }
        SessionStatus Status { get; }
        MultiplayerSettings Settings { get; }

        /// <summary>Bộ thông số Sinh Tồn mà trận này dùng.</summary>
        SurvivalSettings Survival { get; }
        bool IsHost { get; }
        int PingMilliseconds { get; }

        /// <summary>Đồng hồ của trận ở máy này; ván một mình có thể dừng lại.</summary>
        double Now { get; }
    }
}
