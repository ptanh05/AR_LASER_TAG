using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>Thông số của mục tiêu tập bắn.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Thông số mục tiêu", fileName = "PracticeTargetSettings")]
    public sealed class PracticeTargetSettings : ScriptableObject
    {
        [SerializeField, Min(1f)] private float _maxHealth = 100f;
        [SerializeField, Min(0f)] private float _respawnSeconds = 2f;

        [Header("Phản hồi khi trúng")]
        [SerializeField, Min(1f)] private float _hitScale = 1.15f;
        [SerializeField, Min(0.01f)] private float _hitScaleSeconds = 0.12f;

        public float MaxHealth => _maxHealth;
        public float RespawnSeconds => _respawnSeconds;
        public float HitScale => _hitScale;
        public float HitScaleSeconds => _hitScaleSeconds;
    }
}
