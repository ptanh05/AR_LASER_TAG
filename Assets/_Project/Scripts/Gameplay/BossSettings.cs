using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>Thông số của boss và những quả cầu năng lượng nó bắn ra.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Thông số boss", fileName = "BossSettings")]
    public sealed class BossSettings : ScriptableObject
    {
        [Header("Máu và điểm")]
        [SerializeField, Min(1f)] private float _maxHealth = 450f;
        [SerializeField, Min(0)] private int _points = 500;

        [Header("Vị trí")]
        [SerializeField] private TargetLayout.Spot _spot = new TargetLayout.Spot(0.5f, 1f, 1.5f);
        [SerializeField] private TargetMotion _motion = new TargetMotion
        {
            Kind = TargetMotionKind.Fly, Across = 0.3f, HeightMeters = 0.12f, PeriodSeconds = 8f
        };

        [Header("Các giai đoạn")]
        [SerializeField, Min(0.1f)] private float _enterSeconds = 2.5f;
        [Tooltip("Boss hạ xuống từ độ cao này so với vị trí chiến đấu.")]
        [SerializeField, Min(0f)] private float _enterHeightMeters = 1.2f;
        [SerializeField, Min(0.1f)] private float _exposedSeconds = 6f;
        [SerializeField, Min(0.1f)] private float _shieldedSeconds = 3f;

        [Header("Bắn")]
        [SerializeField, Min(0.1f)] private float _fireSeconds = 2.6f;
        [Tooltip("Nhịp bắn khi máu đã xuống dưới tỉ lệ nổi giận.")]
        [SerializeField, Min(0.1f)] private float _enragedFireSeconds = 1.6f;
        [SerializeField, Range(0f, 1f)] private float _enragedHealthRatio = 0.5f;

        [Header("Cầu năng lượng")]
        [SerializeField, Min(1)] private int _maxOrbs = 4;
        [SerializeField, Min(1f)] private float _orbHealth = 10f;
        [SerializeField, Min(0)] private int _orbPoints = 25;
        [Tooltip("Số điểm mất khi một quả cầu chạm tới người chơi.")]
        [SerializeField, Min(0)] private int _orbPenalty = 25;
        [SerializeField, Min(0.1f)] private float _orbSpeed = 1.1f;
        [Tooltip("Cầu biến mất khi còn cách điện thoại chừng này, để không trùm kín màn hình.")]
        [SerializeField, Min(0.1f)] private float _orbReachMeters = 0.45f;

        public float MaxHealth => _maxHealth;
        public int Points => _points;
        public TargetLayout.Spot Spot => _spot;
        public TargetMotion Motion => _motion;
        public float EnterSeconds => _enterSeconds;
        public float EnterHeightMeters => _enterHeightMeters;
        public float ExposedSeconds => _exposedSeconds;
        public float ShieldedSeconds => _shieldedSeconds;
        public float FireSeconds => _fireSeconds;
        public float EnragedFireSeconds => _enragedFireSeconds;
        public float EnragedHealthRatio => _enragedHealthRatio;
        public int MaxOrbs => _maxOrbs;
        public float OrbHealth => _orbHealth;
        public int OrbPoints => _orbPoints;
        public int OrbPenalty => _orbPenalty;
        public float OrbSpeed => _orbSpeed;
        public float OrbReachMeters => _orbReachMeters;
    }
}
