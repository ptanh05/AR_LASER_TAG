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

    public enum RoomMode : byte
    {
        FreeForAll,
        Teams,

        /// <summary>Cả phòng cùng chống các đợt robot.</summary>
        Survival
    }

    /// <summary>Luật do chủ phòng chọn khi tạo phòng.</summary>
    public readonly struct RoomRules
    {
        public RoomRules(int durationSeconds, int killLimit, RoomMode mode = RoomMode.FreeForAll, int waves = 0)
        {
            DurationSeconds = durationSeconds;
            KillLimit = killLimit;
            Mode = mode;
            Waves = waves;
        }

        public RoomMode Mode { get; }
        public int DurationSeconds { get; }

        /// <summary>Số lần hạ để thắng sớm, tính theo người hoặc theo đội; 0 là không giới hạn.</summary>
        public int KillLimit { get; }

        /// <summary>Số đợt phải vượt qua; chỉ dùng khi chơi Sinh Tồn, và khi đó không tính giờ hay số lần hạ.</summary>
        public int Waves { get; }

        /// <summary>Sinh Tồn không có đợt cuối, chơi tới khi gục; chỉ có khi chơi một mình.</summary>
        public bool IsEndless => Mode == RoomMode.Survival && Waves == 0;
    }

    /// <summary>Một người trong phòng, theo số liệu của chủ phòng.</summary>
    public sealed class RoomPlayer
    {
        /// <summary>Thay cho chỗ của người bắn khi robot gây sát thương.</summary>
        public const int EnemySlot = 255;

        public int Slot { get; internal set; }
        public string Name { get; internal set; }

        /// <summary>0 hoặc 1; chỉ có nghĩa khi đấu theo đội.</summary>
        public int Team { get; internal set; }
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
        public const int TeamCount = 2;

        internal readonly List<RoomPlayer> PlayerList = new List<RoomPlayer>(8);

        public RoomPhase Phase { get; internal set; }
        public RoomRules Rules { get; internal set; }
        public ArenaSize Arena { get; internal set; }
        public int MaxPlayers { get; internal set; }

        /// <summary>Giờ chủ phòng mà giai đoạn hiện tại kết thúc.</summary>
        public double PhaseEndsAt { get; internal set; }

        /// <summary>Đội thắng do chủ phòng kết luận khi hết trận; -1 là hòa hoặc không đấu theo đội.</summary>
        public int WinningTeam { get; internal set; } = -1;

        /// <summary>Đợt robot hiện tại, từ 1; 0 khi chưa có đợt nào.</summary>
        public int Wave { get; internal set; }
        public int WavesCleared { get; internal set; }

        /// <summary>Số robot còn lại của đợt, kể cả con chưa xuất hiện.</summary>
        public int EnemiesLeft { get; internal set; }

        /// <summary>Giờ chủ phòng mà đợt sau bắt đầu; 0 khi đang trong một đợt.</summary>
        public double NextWaveAt { get; internal set; }

        /// <summary>Đang đếm ngược hoặc đang đấu.</summary>
        public bool InMatch => Phase == RoomPhase.Countdown || Phase == RoomPhase.Playing;

        public IReadOnlyList<RoomPlayer> Players => PlayerList;

        public RoomPlayer Find(int slot)
        {
            for (int i = 0; i < PlayerList.Count; i++)
                if (PlayerList[i].Slot == slot) return PlayerList[i];
            return null;
        }

        /// <summary>Hai người cùng phe nên không gây sát thương cho nhau.</summary>
        public bool AreAllies(RoomPlayer a, RoomPlayer b) =>
            Rules.Mode == RoomMode.Survival || (Rules.Mode == RoomMode.Teams && a.Team == b.Team);

        /// <summary>Số người trong phòng, không tính người đã rời.</summary>
        public int PresentCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < PlayerList.Count; i++)
                    if (!PlayerList[i].Left) count++;
                return count;
            }
        }

        /// <summary>Số người còn đứng: đang nối và chưa bị hạ.</summary>
        public int StandingCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < PlayerList.Count; i++)
                    if (PlayerList[i].Connected && PlayerList[i].IsAlive) count++;
                return count;
            }
        }

        public int TeamSize(int team)
        {
            int count = 0;
            for (int i = 0; i < PlayerList.Count; i++)
                if (PlayerList[i].Team == team) count++;
            return count;
        }

        /// <summary>Điểm của một đội, tính cả người đã rời giữa trận.</summary>
        public int TeamScore(int team)
        {
            int score = 0;
            for (int i = 0; i < PlayerList.Count; i++)
                if (PlayerList[i].Team == team) score += PlayerList[i].Kills;
            return score;
        }

        /// <summary>Đủ người, và đủ hai đội nếu đấu theo đội. Sinh Tồn chơi một mình cũng được.</summary>
        public bool HasEnoughPlayers => Rules.Mode switch
        {
            RoomMode.Survival => PlayerList.Count >= 1,
            RoomMode.Teams => TeamSize(0) > 0 && TeamSize(1) > 0,
            _ => PlayerList.Count >= 2
        };

        /// <summary>Có thể bắt đầu: đủ người, ai cũng căn chỉnh xong, khách đều đã sẵn sàng.</summary>
        public bool CanStart
        {
            get
            {
                if (Phase != RoomPhase.Lobby || !HasEnoughPlayers) return false;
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

        /// <summary>
        /// Thắng trận: vượt qua mọi đợt khi chơi Sinh Tồn, thuộc đội thắng khi chia đội, còn lại là một mình đứng đầu.
        /// </summary>
        public bool IsWinner(RoomPlayer player)
        {
            if (Rules.Mode == RoomMode.Survival) return !Rules.IsEndless && WavesCleared >= Rules.Waves;
            if (Rules.Mode == RoomMode.Teams) return player.Team == WinningTeam;
            if (RankOf(player) != 1) return false;
            for (int i = 0; i < PlayerList.Count; i++)
                if (PlayerList[i] != player && RankOf(PlayerList[i]) == 1) return false;
            return true;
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
