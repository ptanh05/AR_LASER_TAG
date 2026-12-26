using System;
using ARLaserTag.Core;
using UnityEngine;

namespace ARLaserTag.AR
{
    /// <summary>
    /// MonoBehaviour bao bọc <see cref="ArenaCalibration"/> và <see cref="ArenaCoordinateSystem"/>,
    /// phơi bày chúng qua interface để Bootstrap và giao diện không phụ thuộc vào lớp cụ thể.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaCalibrationBehaviour : MonoBehaviour
    {
        [SerializeField] private CalibrationSettings _settings;
        [SerializeField] private ARMarkerTracker _markerTracker;
        [SerializeField] private ARAnchorProvider _anchorProvider;
        [SerializeField] private ARTrackingMonitor _trackingMonitor;
        [SerializeField] private ArPlaneDetector _floor;
        [SerializeField] private Transform _arCamera;

        private ArenaCalibration _calibration;
        private ArenaCoordinateSystem _arena;
        private ITrackingMonitor _trackingMonitorOverride;

        // ── Thuộc tính công khai ───────────────────────────────────────────

        public IArenaCalibrationService Calibration => _calibration;
        public IArenaCoordinateSystem Arena => _arena;
        public CalibrationSettings Settings => _settings;

        /// <summary>
        /// Bỏ gốc sân nếu nó được đặt trên sàn. Gọi khi vào phòng nhiều người: mỗi máy có hệ tọa độ riêng,
        /// chỉ marker A mới cho các máy cùng một gốc.
        /// </summary>
        public void ForgetFloorOrigin()
        {
            if (!_calibration.OriginFromMarker) _calibration.Reset();
        }

        // ── Tiêm phụ thuộc cho kiểm thử ───────────────────────────────────

        /// <summary>
        /// Thay thế <see cref="ARTrackingMonitor"/> bằng bản giả rồi xây lại dịch vụ.
        /// Phải gọi trước khi giao diện đăng ký sự kiện.
        /// </summary>
        public void SetTrackingMonitor(ITrackingMonitor monitor)
        {
            _trackingMonitorOverride = monitor ?? throw new ArgumentNullException(nameof(monitor));
            if (_calibration != null)
                RebuildCalibration();
        }

        // ── Unity lifecycle ────────────────────────────────────────────────

        private void Awake()
        {
            _arena = new ArenaCoordinateSystem();
            RebuildCalibration();
        }

        private void Update()
        {
            _calibration?.Tick(Time.unscaledDeltaTime);
        }

        private void OnDisable()
        {
            _calibration?.Reset();
        }

        private void OnDestroy()
        {
            if (_calibration != null)
            {
                _calibration.PhaseChanged -= OnPhaseChanged;
                _calibration.MarkerChecked -= OnMarkerChecked;
                _calibration.DriftMeasured -= OnDriftMeasured;
                _calibration.Dispose();
                _calibration = null;
            }
        }

        // ── Nội bộ ────────────────────────────────────────────────────────

        private void RebuildCalibration()
        {
            if (_calibration != null)
            {
                _calibration.PhaseChanged -= OnPhaseChanged;
                _calibration.MarkerChecked -= OnMarkerChecked;
                _calibration.DriftMeasured -= OnDriftMeasured;
                _calibration.Dispose();
            }

            var tracking = _trackingMonitorOverride ?? (ITrackingMonitor)_trackingMonitor;
            _calibration = new ArenaCalibration(
                _settings,
                _markerTracker,
                _anchorProvider,
                tracking,
                _arena,
                () => new Pose(_arCamera.position, _arCamera.rotation),
                _floor);

            _calibration.PhaseChanged += OnPhaseChanged;
            _calibration.MarkerChecked += OnMarkerChecked;
            _calibration.DriftMeasured += OnDriftMeasured;
        }

        private void OnPhaseChanged(CalibrationPhase phase)
        {
            Debug.Log($"[ARLT] Căn chỉnh: pha → {phase} (lý do: {_calibration?.FailureReason})");
        }

        private void OnMarkerChecked(MarkerCheckResult result)
        {
            Debug.Log(
                $"[ARLT] Kiểm tra marker B: sai số vị trí = {result.PositionErrorMeters:F3} m, " +
                $"lệch ngang = {result.LateralErrorMeters:F3} m, " +
                $"lệch góc = {result.DirectionErrorDegrees:F2}°");
        }

        private void OnDriftMeasured(DriftResult result)
        {
            Debug.Log(
                $"[ARLT] Độ trôi gốc sân: {result.DistanceMeters:F3} m, xoay {result.YawDegrees:F2}°, " +
                $"sau {result.SecondsSinceCalibration:F0} giây");
        }
    }
}
