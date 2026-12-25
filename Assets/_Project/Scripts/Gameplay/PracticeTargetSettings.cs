using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>Thông số của một loại mục tiêu.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Thông số mục tiêu", fileName = "PracticeTargetSettings")]
    public sealed class PracticeTargetSettings : ScriptableObject
    {
        [SerializeField, Min(1f)] private float _maxHealth = 100f;
        [SerializeField, Min(0f)] private float _respawnSeconds = 2f;
        [SerializeField, Min(0)] private int _points = 100;
        [SerializeField] private TargetMotion _motion = new TargetMotion { PeriodSeconds = 1f };

        [Header("Phản hồi khi trúng")]
        [SerializeField, Min(1f)] private float _hitScale = 1.15f;
        [SerializeField, Min(0.01f)] private float _hitScaleSeconds = 0.12f;

        public float MaxHealth => _maxHealth;
        public float RespawnSeconds => _respawnSeconds;
        /// <summary>Điểm khi hạ, chưa nhân theo chuỗi.</summary>
        public int Points => _points;

        public TargetMotion Motion => _motion;
        public float HitScale => _hitScale;
        public float HitScaleSeconds => _hitScaleSeconds;
    }
}
