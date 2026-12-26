using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>Kết quả một ván Sinh Tồn một mình.</summary>
    public readonly struct SurvivalRun
    {
        public SurvivalRun(MatchMode mode, int waves, int kills, int shots, int hits, float seconds, int orbs)
        {
            Mode = mode;
            Waves = waves;
            Kills = kills;
            Shots = shots;
            Hits = Mathf.Min(hits, shots);
            Seconds = seconds;
            Orbs = orbs;
        }

        public MatchMode Mode { get; }

        /// <summary>Số đợt đã vượt qua trọn vẹn, không tính đợt đang dở.</summary>
        public int Waves { get; }
        public int Kills { get; }
        public int Shots { get; }
        public int Hits { get; }

        /// <summary>Thời gian thật sự chơi, không tính lúc đếm ngược và tạm dừng.</summary>
        public float Seconds { get; }

        /// <summary>Số cầu năng lượng đã bắn vỡ.</summary>
        public int Orbs { get; }
        public float Accuracy => Shots > 0 ? (float)Hits / Shots : 0f;
    }
}
