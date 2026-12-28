using System;
using System.Collections.Generic;

namespace ARLaserTag.Player
{
    /// <summary>
    /// Nội dung file lưu trên máy. Tên trường là tên trong file JSON, không đổi sau khi phát hành.
    /// Người chơi sửa được file này nên không dùng nó làm căn cứ trao thưởng.
    /// </summary>
    [Serializable]
    public sealed class PlayerData
    {
        public int version = 1;
        public string name = PlayerDataService.DefaultName;
        public int avatar;
        public string primaryWeapon = "laser_rifle";
        public string secondaryWeapon = "laser_pistol";
        public string lastMode = "";
        public PlayerOptions options = new PlayerOptions();
        public PlayerStats stats = new PlayerStats();
        public List<MatchRecord> records = new List<MatchRecord>();

        /// <summary>Người chơi đã qua màn hình chào, nơi đặt tên lần đầu.</summary>
        public bool welcomeDone;

        /// <summary>Người chơi đã xem qua màn hướng dẫn ít nhất một lần.</summary>
        public bool tutorialDone;
        public PlayerProgressData progress = new PlayerProgressData();
    }

    [Serializable]
    public sealed class PlayerProgressData
    {
        public int xp;

        /// <summary>Ngày của các nhiệm vụ dưới đây, đếm từ ngày 1/1/0001 theo giờ trên máy.</summary>
        public int day;
        public int matchXpToday;
        public List<QuestProgress> quests = new List<QuestProgress>();
    }

    [Serializable]
    public sealed class QuestProgress
    {
        public string id = "";
        public float amount;
        public bool done;
    }

    [Serializable]
    public sealed class PlayerOptions
    {
        public float musicVolume = 0.5f;
        public float soundVolume = 0.9f;

        /// <summary>Tắt mọi tiếng mà vẫn giữ hai mức âm lượng.</summary>
        public bool muted;

        public bool haptics = true;
        public bool leftHanded;
        public bool diagnostics;

        /// <summary>Gửi điểm lên bảng xếp hạng chung. Chỉ bật sau khi người chơi đồng ý.</summary>
        public bool onlineRanking;

        /// <summary>Đã hỏi có tham gia bảng xếp hạng chung không, để không tự hỏi lại.</summary>
        public bool onlineAsked;
    }

    [Serializable]
    public sealed class PlayerStats
    {
        public int matches;
        public int kills;
        public int shots;
        public int hits;
        public float playSeconds;
        public int versusMatches;
        public int versusWins;
        public int survivalMatches;
        public int survivalBestWave;
        public int survivalGold;
        public int soloSurvivalBestWave;
    }

    [Serializable]
    public sealed class MatchRecord
    {
        public string mode = "";
        public int score;
        public int shots;
        public int hits;
        public int kills;
        public bool bossDefeated;
        public long utcTicks;
    }
}
