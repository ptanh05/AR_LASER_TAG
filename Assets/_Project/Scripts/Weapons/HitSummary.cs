using ARLaserTag.Combat;

namespace ARLaserTag.Weapons
{
    /// <summary>Tổng kết một phát bắn có thể trúng nhiều mục tiêu cùng lúc.</summary>
    public struct HitSummary
    {
        public int Hits { get; private set; }
        public int Kills { get; private set; }
        public float Damage { get; private set; }

        /// <summary>Số mục tiêu đã trúng nhưng được khiên che.</summary>
        public int Blocked { get; private set; }

        public void Add(in DamageResult result)
        {
            if (result.Blocked) Blocked++;
            if (!result.HasEffect) return;
            Hits++;
            Damage += result.Applied;
            if (result.Killed) Kills++;
        }
    }
}
