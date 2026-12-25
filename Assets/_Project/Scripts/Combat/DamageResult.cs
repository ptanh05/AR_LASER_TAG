namespace ARLaserTag.Combat
{
    /// <summary>Kết quả của một lần gây sát thương.</summary>
    public readonly struct DamageResult
    {
        public static readonly DamageResult None = new DamageResult(0f, false);

        /// <summary>Đã trúng nhưng bị khiên chặn.</summary>
        public static readonly DamageResult BlockedHit = new DamageResult(0f, false, true);

        public DamageResult(float applied, bool killed, bool blocked = false)
        {
            Applied = applied;
            Killed = killed;
            Blocked = blocked;
        }

        /// <summary>Lượng máu thực sự bị trừ.</summary>
        public float Applied { get; }

        /// <summary>Đúng lần này làm đối tượng hết máu.</summary>
        public bool Killed { get; }

        public bool Blocked { get; }

        public bool HasEffect => Applied > 0f;
    }
}
