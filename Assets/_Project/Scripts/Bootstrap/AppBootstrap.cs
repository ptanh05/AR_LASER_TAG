using ARLaserTag.AR;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Điểm khởi tạo duy nhất của ứng dụng. Điều phối luồng:
    /// cảnh báo an toàn → chấp nhận → bắt đầu AR → hiển thị trạng thái.
    /// Không có singleton, không dùng Find* hay GameManager.
    /// </summary>
    public sealed class AppBootstrap : MonoBehaviour
    {
        [SerializeField] ARSessionManager _sessionManager;
        [SerializeField] ARTrackingMonitor _trackingMonitor;

        /// <summary>Camera AR — dùng để hiển thị vị trí trong phần chẩn đoán.</summary>
        [SerializeField] Transform _arCamera;

        [SerializeField] SafetyWarningPanel _safetyWarningPanel;
        [SerializeField] SessionStatusPanel _sessionStatusPanel;

        [SerializeField] ArenaCalibrationBehaviour _calibration;
        [SerializeField] ArPlaneDetector _planeDetector;
        [SerializeField] CalibrationPanel _calibrationPanel;

        // Nhật ký đo marker B — chỉ tạo khi Debug.isDebugBuild.
        MeasurementLog _measurementLog;

        void Start()
        {
            _sessionStatusPanel.Hide();
            _safetyWarningPanel.Show(OnSafetyAccepted);
        }

        // Người dùng đã đọc và chấp nhận cảnh báo an toàn.
        void OnSafetyAccepted()
        {
            // Truyền interface thay vì class cụ thể để SessionStatusPanel không phụ thuộc AR assembly.
            _sessionStatusPanel.Setup(_sessionManager, _trackingMonitor, _arCamera);

            // Thiết lập panel căn chỉnh trước khi bắt đầu phiên AR.
            _calibrationPanel.Setup(
                _calibration.Calibration,
                _planeDetector,
                _sessionManager,
                _calibration.Settings);

            if (Debug.isDebugBuild)
            {
                _measurementLog = new MeasurementLog(
                    Application.persistentDataPath,
                    _calibration.Calibration);
            }

            _sessionManager.Begin();
        }

        void OnDestroy()
        {
            _measurementLog?.Dispose();
        }
    }
}
