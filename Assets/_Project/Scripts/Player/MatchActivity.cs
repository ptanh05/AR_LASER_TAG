namespace ARLaserTag.Player
{
    /// <summary>Những gì làm được trong một ván vừa chơi hết. Ván đó không đếm thứ gì thì để 0.</summary>
    public struct MatchActivity
    {
        public float Seconds;
        public int Kills;

        /// <summary>Số phát bắn chỉ được đếm khi chơi một mình.</summary>
        public int Shots;
        public int Hits;

        public int Waves;
        public int Orbs;
        public bool Won;
        public bool BossDefeated;

        public float Accuracy => Shots > 0 ? (float)Hits / Shots : 0f;
    }
}
