using System.Collections.Generic;
using ARLaserTag.Gameplay;

namespace ARLaserTag.Multiplayer
{
    public enum RoomPhase : byte
    {
        Lobby,
        Countdown,
        Playing,
        Ended
    }

    /// <summary>Luật do chủ phòng chọn khi tạo phòng.</summary>
    public readonly struct RoomRules
    {
        public RoomRules(int durationSeconds, int killLimit)
        {
            DurationSeconds = durationSeconds;
            KillLimit = killLimit;
        }

        public int DurationSeconds { get; }

        /// <summary>Số lần hạ để thắng sớm; 0 là không giới hạn.</summary>
        public int KillLimit { get; }
    }

    /// <summary>Một người trong phòng, theo số liệu của chủ phòng.</summary>
    public sealed class RoomPlayer
    {
        public int Slot { get; internal set; }
        public string Name { get; internal set; }
        public int Avatar { get; internal set; }

        /// <summary>Vị trí hai khẩu súng mang theo trong danh sách súng.</summary>
        public int Primary { get; internal set; }
        public int Secondary { get; internal set; }

        public bool Connected { get; internal set; }

        /// <summary>Rớt mạng quá lâu nên không giữ chỗ nữa; vẫn còn trong bảng kết quả.</summary>
        public bool Left { get; internal set; }
        public bool Calibrated { get; internal set; }
        public bool Ready { get; internal set; }

        public float Health { get; internal set; }
        public int Kills { get; internal set; }
        public int Deaths { get; internal set; }

        /// <summary>Giờ chủ phòng mà người này hồi sinh; chỉ có nghĩa khi đã bị hạ.</summary>
        public double RespawnAt { get; internal set; }

        /// <summary>Giờ chủ phòng mà hết bất tử sau khi hồi sinh.</summary>
        public double ProtectedUntil { get; internal set; }

        public bool IsHost => Slot == 0;
        public bool IsAlive => Health > 0f;
    }

    /// <summary>Toàn bộ tình trạng phòng. Chủ phòng giữ bản gốc và gửi lại cả bản mỗi khi có thay đổi.</summary>
    public sealed class RoomState
    {
        internal readonly List<RoomPlayer> PlayerList = new List<RoomPlayer>(8);

        public RoomPhase Phase { get; internal set; }
        public RoomRules Rules { get; internal set; }
        public ArenaSize Arena { get; internal set; }
        public int MaxPlayers { get; internal set; }

        /// <summary>Giờ chủ phòng mà giai đoạn hiện tại kết thúc.</summary>
        public double PhaseEndsAt { get; internal set; }

        /// <summary>Đang đếm ngược hoặc đang đấu.</summary>
        public bool InMatch => Phase == RoomPhase.Countdown || Phase == RoomPhase.Playing;

        public IReadOnlyList<RoomPlayer> Players => PlayerList;

        public RoomPlayer Find(int slot)
        {
            for (int i = 0; i < PlayerList.Count; i++)
                if (PlayerList[i].Slot == slot) return PlayerList[i];
            return null;
        }

        /// <summary>Có thể bắt đầu: từ hai người, ai cũng căn chỉnh xong, khách đều đã sẵn sàng.</summary>
        public bool CanStart
        {
            get
            {
                if (Phase != RoomPhase.Lobby || PlayerList.Count < 2) return false;
                for (int i = 0; i < PlayerList.Count; i++)
                {
                    RoomPlayer p = PlayerList[i];
                    if (!p.Connected || !p.Calibrated || (!p.IsHost && !p.Ready)) return false;
                }
                return true;
            }
        }

        /// <summary>Xếp hạng: hạ nhiều hơn đứng trên, bằng nhau thì ai bị hạ ít hơn.</summary>
        public List<RoomPlayer> Ranking()
        {
            var ranking = new List<RoomPlayer>(PlayerList);
            ranking.Sort((a, b) =>
            {
                int order = b.Kills.CompareTo(a.Kills);
                if (order == 0) order = a.Deaths.CompareTo(b.Deaths);
                return order != 0 ? order : a.Slot.CompareTo(b.Slot);
            });
            return ranking;
        }

        /// <summary>Thứ hạng từ 1; những người bằng điểm nhau cùng hạng.</summary>
        public int RankOf(RoomPlayer player)
        {
            int rank = 1;
            for (int i = 0; i < PlayerList.Count; i++)
            {
                RoomPlayer other = PlayerList[i];
                if (other.Kills > player.Kills
                    || (other.Kills == player.Kills && other.Deaths < player.Deaths)) rank++;
            }
            return rank;
        }
    }
}
