using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>Kích thước sân, bước chỉnh và các ngưỡng cảnh báo biên.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Arena Layout Settings", fileName = "ArenaLayoutSettings")]
    public sealed class ArenaLayoutSettings : ScriptableObject
    {
        [Header("Chiều rộng (mét)")]
        [SerializeField, Min(0.1f)] private float _defaultWidthMeters = 4f;
        [SerializeField, Min(0.1f)] private float _minWidthMeters = 2f;
        [SerializeField, Min(0.1f)] private float _maxWidthMeters = 5f;

        [Header("Chiều dài (mét)")]
        [SerializeField, Min(0.1f)] private float _defaultLengthMeters = 5f;
        [SerializeField, Min(0.1f)] private float _minLengthMeters = 2f;
        [SerializeField, Min(0.1f)] private float _maxLengthMeters = 6f;

        [Header("Bước chỉnh (mét)")]
        [SerializeField, Min(0.1f)] private float _sizeStepMeters = 0.5f;

        [Header("Mục tiêu")]
        [SerializeField, Min(0f)] private float _targetMarginMeters = 0.5f;

        [Header("Cảnh báo biên (mét)")]
        [SerializeField, Min(0f)] private float _edgeWarningMeters = 0.5f;
        [SerializeField, Min(0f)] private float _edgeClearMeters = 0.65f;
        [SerializeField, Min(0f)] private float _outsideClearMeters = 0.1f;

        public float DefaultWidthMeters => _defaultWidthMeters;
        public float MinWidthMeters => _minWidthMeters;
        public float MaxWidthMeters => _maxWidthMeters;

        public float DefaultLengthMeters => _defaultLengthMeters;
        public float MinLengthMeters => _minLengthMeters;
        public float MaxLengthMeters => _maxLengthMeters;

        public float SizeStepMeters => _sizeStepMeters;

        /// <summary>Mọi mục tiêu cách biên sân ít nhất chừng này.</summary>
        public float TargetMarginMeters => _targetMarginMeters;

        /// <summary>Còn cách biên chừng này thì bắt đầu cảnh báo.</summary>
        public float EdgeWarningMeters => _edgeWarningMeters;

        /// <summary>Phải vào sâu chừng này thì cảnh báo gần biên mới tắt, để không nhấp nháy.</summary>
        public float EdgeClearMeters => _edgeClearMeters;

        /// <summary>Phải vào trong biên chừng này thì cảnh báo ra ngoài sân mới tắt.</summary>
        public float OutsideClearMeters => _outsideClearMeters;
    }
}
