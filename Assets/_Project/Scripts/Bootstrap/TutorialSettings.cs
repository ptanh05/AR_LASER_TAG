using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>Thông số màn hướng dẫn; số nằm ở đây, không viết cứng trong logic.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Hướng dẫn", fileName = "TutorialSettings")]
    public sealed class TutorialSettings : ScriptableObject
    {
        [Tooltip("Robot ở trong khung hình chừng này giây thì bước Aim hoàn thành.")]
        [SerializeField, Min(0.1f)] private float _aimDurationSeconds = 1.5f;

        [Tooltip("Bắn trúng robot chừng này lần thì bước Shoot hoàn thành (hoặc hạ 1 con).")]
        [SerializeField, Min(1)] private int _shootHitCount = 3;

        [Tooltip("Mỗi bước chờ tối đa chừng này giây, sau đó tự sang bước tiếp để không bị kẹt.")]
        [SerializeField, Min(5f)] private float _stepTimeoutSeconds = 25f;

        [Tooltip("Bước Done hiện thông điệp trong chừng này giây rồi kết thúc.")]
        [SerializeField, Min(0.5f)] private float _doneSeconds = 1.8f;

        public float AimDurationSeconds => _aimDurationSeconds;
        public int ShootHitCount => _shootHitCount;
        public float StepTimeoutSeconds => _stepTimeoutSeconds;
        public float DoneSeconds => _doneSeconds;
    }
}
