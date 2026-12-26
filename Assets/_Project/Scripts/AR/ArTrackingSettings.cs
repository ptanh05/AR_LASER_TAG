using UnityEngine;

namespace ARLaserTag.AR
{
    /// <summary>Cấu hình bộ lọc tracking và timeout khởi động phiên AR.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/AR Tracking Settings", fileName = "ArTrackingSettings")]
    public sealed class ArTrackingSettings : ScriptableObject
    {
        [SerializeField] private float _lossConfirmSeconds = 0.3f;
        [SerializeField] private float _recoveryConfirmSeconds = 0.5f;
        [SerializeField] private float _sessionStartTimeoutSeconds = 20f;

        /// <summary>
        /// Số giây ở menu liên tục (không có ván, không trong phòng) trước khi phiên AR nghỉ:
        /// camera tắt, màn hình được phép tối.
        /// </summary>
        [SerializeField, Range(5f, 600f)] private float _menuIdleRestSeconds = 60f;

        public float LossConfirmSeconds => _lossConfirmSeconds;
        public float RecoveryConfirmSeconds => _recoveryConfirmSeconds;
        public float SessionStartTimeoutSeconds => _sessionStartTimeoutSeconds;
        public float MenuIdleRestSeconds => _menuIdleRestSeconds;
    }
}
