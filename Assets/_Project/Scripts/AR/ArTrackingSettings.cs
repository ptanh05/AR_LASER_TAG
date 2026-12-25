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

        public float LossConfirmSeconds => _lossConfirmSeconds;
        public float RecoveryConfirmSeconds => _recoveryConfirmSeconds;
        public float SessionStartTimeoutSeconds => _sessionStartTimeoutSeconds;
    }
}
