using ARLaserTag.AR;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Weapons;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Điểm khởi tạo duy nhất của ứng dụng. Điều phối luồng:
    /// cảnh báo an toàn → chấp nhận → bắt đầu AR → căn chỉnh gốc sân → đặt sân → bắn.
    /// Không có singleton, không dùng Find* hay GameManager.
    /// </summary>
    public sealed class AppBootstrap : MonoBehaviour
    {
        [SerializeField] ARSessionManager _sessionManager;
        [SerializeField] ARTrackingMonitor _trackingMonitor;

        /// <summary>Camera AR: vị trí người chơi và hướng bắn.</summary>
        [SerializeField] Camera _arCamera;

        [SerializeField] SafetyWarningPanel _safetyWarningPanel;
        [SerializeField] SessionStatusPanel _sessionStatusPanel;

        [SerializeField] ArenaCalibrationBehaviour _calibration;
        [SerializeField] ArPlaneDetector _planeDetector;
        [SerializeField] CalibrationPanel _calibrationPanel;

        [SerializeField] ArenaView _arenaView;
        [SerializeField] ArenaBoundaryMonitor _boundaryMonitor;
        [SerializeField] ArenaSetupPanel _arenaSetupPanel;

        [SerializeField] PlayerWeapons _weapons;
        [SerializeField] ShootingHud _shootingHud;

        enum AppScreen { Calibration, ArenaSetup, Shooting }

        // Nhật ký đo — chỉ tạo khi Debug.isDebugBuild.
        MeasurementLog _measurementLog;
        DriftLog _driftLog;

        void Start()
        {
            _sessionStatusPanel.Hide();
            _safetyWarningPanel.Show(OnSafetyAccepted);
        }

        // Người dùng đã đọc và chấp nhận cảnh báo an toàn.
        void OnSafetyAccepted()
        {
            // Truyền interface thay vì class cụ thể để SessionStatusPanel không phụ thuộc AR assembly.
            _sessionStatusPanel.Setup(_sessionManager, _trackingMonitor, _arCamera.transform);

            // Thiết lập panel căn chỉnh trước khi bắt đầu phiên AR.
            _calibrationPanel.Setup(
                _calibration.Calibration,
                _planeDetector,
                _sessionManager,
                _calibration.Settings);

            var arenaSetup = new ArenaSetupFlow(_arenaView.Settings);
            _arenaView.Setup(_calibration.Arena, arenaSetup);
            _boundaryMonitor.Setup(_calibration.Arena, arenaSetup, _arCamera.transform, _arenaView.Settings);
            _arenaSetupPanel.Setup(arenaSetup, _boundaryMonitor, _calibration.Calibration, _sessionManager);

            _weapons.Setup(_calibration.Arena, _arCamera);
            _shootingHud.Setup(_weapons, _calibration.Calibration);

            _calibrationPanel.ContinueRequested += ShowArenaSetup;
            _arenaSetupPanel.PlayRequested += ShowShooting;
            _shootingHud.StopRequested += ShowArenaSetup;
            _arenaSetupPanel.MarkerRequested += ShowCalibration;
            _calibration.Calibration.PhaseChanged += OnCalibrationPhaseChanged;

            if (Debug.isDebugBuild)
            {
                _measurementLog = new MeasurementLog(
                    Application.persistentDataPath,
                    _calibration.Calibration);
                _driftLog = new DriftLog(
                    Application.persistentDataPath,
                    _calibration.Calibration,
                    _calibration.Arena);
            }

            _sessionManager.Begin();
        }

        void Update() => _driftLog?.Tick(_arCamera.transform.position);

        void ShowArenaSetup() => Show(AppScreen.ArenaSetup);

        void ShowCalibration() => Show(AppScreen.Calibration);

        void ShowShooting()
        {
            _arenaView.RestoreTargets();
            Show(AppScreen.Shooting);
        }

        void Show(AppScreen screen)
        {
            // Khi đóng scene, dịch vụ căn chỉnh có thể báo kết thúc sau khi giao diện đã bị hủy.
            if (_calibrationPanel == null || _arenaSetupPanel == null || _shootingHud == null || _weapons == null) return;

            _calibrationPanel.SetOpen(screen == AppScreen.Calibration);
            _arenaSetupPanel.SetOpen(screen == AppScreen.ArenaSetup);
            _weapons.SetActive(screen == AppScreen.Shooting);
            _shootingHud.SetOpen(screen == AppScreen.Shooting);
        }

        // Gốc sân không còn thì người chơi phải quét lại marker, nên mở lại phần căn chỉnh.
        void OnCalibrationPhaseChanged(CalibrationPhase phase)
        {
            if (phase != CalibrationPhase.Calibrated && phase != CalibrationPhase.Suspended)
                ShowCalibration();
        }

        void OnDestroy()
        {
            // Dịch vụ căn chỉnh có thể đã bị hủy trước khi thoát scene.
            if (_calibration != null && _calibration.Calibration != null)
                _calibration.Calibration.PhaseChanged -= OnCalibrationPhaseChanged;
            _driftLog?.Dispose();
            _measurementLog?.Dispose();
        }
    }
}
