using System;
using System.Collections.Generic;

namespace ARLaserTag.Core
{
    /// <summary>Một dòng của bảng xếp hạng trên mạng.</summary>
    public readonly struct OnlineEntry
    {
        public OnlineEntry(string name, int avatar, int score)
        {
            Name = name;
            Avatar = avatar;
            Score = score;
        }

        public string Name { get; }
        public int Avatar { get; }
        public int Score { get; }
    }

    /// <summary>Đầu bảng xếp hạng trên mạng của một chế độ, kèm hạng của người chơi trên máy này.</summary>
    public sealed class OnlineBoard
    {
        public OnlineBoard(IReadOnlyList<OnlineEntry> top, int myRank, int myScore)
        {
            Top = top ?? throw new ArgumentNullException(nameof(top));
            MyRank = myRank;
            MyScore = myScore;
        }

        public IReadOnlyList<OnlineEntry> Top { get; }

        /// <summary>0 là chưa có điểm ở chế độ này.</summary>
        public int MyRank { get; }

        public int MyScore { get; }
    }

    /// <summary>Kết quả một ván tính giờ để gửi lên bảng xếp hạng.</summary>
    public readonly struct ScoreReport
    {
        public ScoreReport(string mode, int score, int shots, int hits, int kills, bool bossDefeated)
        {
            Mode = mode;
            Score = score;
            Shots = shots;
            Hits = hits;
            Kills = kills;
            BossDefeated = bossDefeated;
        }

        public string Mode { get; }
        public int Score { get; }
        public int Shots { get; }
        public int Hits { get; }
        public int Kills { get; }
        public bool BossDefeated { get; }
    }

    /// <summary>Bảng xếp hạng chung. Mất mạng hay máy chủ lỗi không bao giờ ném lỗi ra ngoài.</summary>
    public interface ILeaderboardService
    {
        /// <summary>Người chơi đã đồng ý gửi điểm. Khi tắt thì vẫn xem bảng được, nhưng không gửi gì trừ yêu cầu xóa còn dở.</summary>
        bool Enabled { get; }

        /// <summary>Tên do máy chủ đặt; rỗng nếu chưa gửi điểm nào.</summary>
        string PlayerName { get; }

        /// <summary>Tên, điểm đang chờ hoặc điểm trên mạng vừa đổi.</summary>
        event Action Changed;

        /// <summary>Có điểm của chế độ này chưa gửi được.</summary>
        bool IsWaiting(string modeId);

        /// <summary>Tải bảng xếp hạng. Ai cũng xem được; hạng của mình chỉ có khi đã gửi điểm.</summary>
        /// <param name="done">Nhận bảng xếp hạng, hoặc null nếu không tải được. Có thể được gọi ngay.</param>
        void LoadBoard(string modeId, Action<OnlineBoard> done);

        /// <summary>Gửi điểm; không gửi được thì giữ lại để gửi sau.</summary>
        void Submit(ScoreReport report);

        /// <summary>Xóa tên và mọi điểm trên mạng; mất mạng thì xóa khi có mạng lại.</summary>
        void DeletePlayer();
    }
}
