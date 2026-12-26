namespace ARLaserTag.Bootstrap
{
    /// <summary>Ván chơi chỉ có trên máy này, nên tạm dừng được: ván tính giờ, tập tự do hoặc Sinh Tồn một mình.</summary>
    public interface ILocalMatch
    {
        /// <summary>Ván chưa kết thúc, kể cả khi đang tạm dừng hoặc đang chỉnh sân.</summary>
        bool IsRunning { get; }
        bool IsPaused { get; }

        /// <summary>Dừng hình tại chỗ.</summary>
        void Pause();

        /// <summary>Chơi tiếp ván đang dở, sau một nhịp đếm ngược.</summary>
        void Resume();

        /// <summary>Cất súng để rời màn hình bắn nhưng giữ lại ván đang dở.</summary>
        void Suspend();

        /// <summary>Bỏ ván đang dở, không ghi kết quả.</summary>
        void Abandon();
    }
}
