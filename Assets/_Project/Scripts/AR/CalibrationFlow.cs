using System;
using ARLaserTag.Core;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Máy trạng thái thuần C# cho vòng đời căn chỉnh sân:
    /// NotStarted → SearchingMarker → Sampling → Calibrated
    /// Calibrated → Suspended → (Calibrated | NeedsRescan)
    /// Bất kỳ bước tìm hoặc lấy mẫu nào cũng có thể → Failed.
    /// </summary>
    public sealed class CalibrationFlow
    {
        private readonly float _searchTimeoutSeconds;
        private readonly float _recoveryTimeoutSeconds;
        private float _searchTimer;
        private float _recoveryTimer;

        public CalibrationFlow(float searchTimeoutSeconds, float recoveryTimeoutSeconds)
        {
            if (searchTimeoutSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(searchTimeoutSeconds));
            if (recoveryTimeoutSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(recoveryTimeoutSeconds));
            _searchTimeoutSeconds = searchTimeoutSeconds;
            _recoveryTimeoutSeconds = recoveryTimeoutSeconds;
        }

        public CalibrationPhase Phase { get; private set; } = CalibrationPhase.NotStarted;
        public CalibrationFailureReason FailureReason { get; private set; } = CalibrationFailureReason.None;

        /// <summary>Phát ngay sau khi <see cref="Phase"/> và <see cref="FailureReason"/> được cập nhật.</summary>
        public event Action<CalibrationPhase> PhaseChanged;

        /// <summary>
        /// Bắt đầu hoặc làm lại: NotStarted|Calibrated|NeedsRescan|Failed → SearchingMarker, lý do None.
        /// Trả về false và không làm gì nếu đang tìm hoặc lấy mẫu hoặc đang mất theo dõi.
        /// </summary>
        public bool TryStart()
        {
            if (Phase != CalibrationPhase.NotStarted &&
                Phase != CalibrationPhase.Calibrated &&
                Phase != CalibrationPhase.NeedsRescan &&
                Phase != CalibrationPhase.Failed)
                return false;
            FailureReason = CalibrationFailureReason.None;
            _searchTimer = 0f;
            Transition(CalibrationPhase.SearchingMarker);
            return true;
        }

        /// <summary>Báo thấy marker: SearchingMarker → Sampling.</summary>
        public void ReportMarkerSeen()
        {
            if (Phase != CalibrationPhase.SearchingMarker) return;
            Transition(CalibrationPhase.Sampling);
        }

        /// <summary>
        /// Báo mất marker: Sampling → SearchingMarker. Bộ đếm thời gian tìm chạy tiếp,
        /// nên marker chập chờn không làm người chơi kẹt mãi ở bước tìm.
        /// </summary>
        public void ReportMarkerLost()
        {
            if (Phase != CalibrationPhase.Sampling) return;
            Transition(CalibrationPhase.SearchingMarker);
        }

        /// <summary>Báo căn chỉnh thành công: Sampling → Calibrated.</summary>
        public void ReportCalibrated()
        {
            if (Phase != CalibrationPhase.Sampling) return;
            Transition(CalibrationPhase.Calibrated);
        }

        /// <summary>Báo lỗi: SearchingMarker|Sampling → Failed(reason).</summary>
        public void ReportFailure(CalibrationFailureReason reason)
        {
            if (Phase != CalibrationPhase.SearchingMarker && Phase != CalibrationPhase.Sampling) return;
            FailureReason = reason;
            Transition(CalibrationPhase.Failed);
        }

        /// <summary>Báo mất theo dõi: Calibrated → Suspended.</summary>
        public void ReportTrackingLost()
        {
            if (Phase != CalibrationPhase.Calibrated) return;
            _recoveryTimer = 0f;
            Transition(CalibrationPhase.Suspended);
        }

        /// <summary>Báo theo dõi phục hồi: Suspended → Calibrated.</summary>
        public void ReportTrackingRecovered()
        {
            if (Phase != CalibrationPhase.Suspended) return;
            Transition(CalibrationPhase.Calibrated);
        }

        /// <summary>
        /// Cập nhật bộ đếm thời gian. Thời gian tìm marker tính từ <see cref="TryStart"/>, gồm cả lúc
        /// lấy mẫu, nhưng chỉ ở SearchingMarker mới chuyển sang Failed(MarkerNotFound) để không cắt ngang
        /// lúc đang lấy mẫu. Ở Suspended, đủ thời gian → NeedsRescan. Các trạng thái khác không làm gì.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (Phase == CalibrationPhase.Sampling)
            {
                _searchTimer += deltaTime;
            }
            else if (Phase == CalibrationPhase.SearchingMarker)
            {
                _searchTimer += deltaTime;
                if (_searchTimer >= _searchTimeoutSeconds)
                {
                    FailureReason = CalibrationFailureReason.MarkerNotFound;
                    Transition(CalibrationPhase.Failed);
                }
            }
            else if (Phase == CalibrationPhase.Suspended)
            {
                _recoveryTimer += deltaTime;
                if (_recoveryTimer >= _recoveryTimeoutSeconds)
                {
                    Transition(CalibrationPhase.NeedsRescan);
                }
            }
        }

        /// <summary>
        /// Đặt lại về NotStarted, lý do None. Không làm gì và không phát sự kiện nếu đã ở NotStarted.
        /// </summary>
        public void Reset()
        {
            if (Phase == CalibrationPhase.NotStarted) return;
            FailureReason = CalibrationFailureReason.None;
            Phase = CalibrationPhase.NotStarted;
            PhaseChanged?.Invoke(Phase);
        }

        private void Transition(CalibrationPhase next)
        {
            Phase = next;
            PhaseChanged?.Invoke(Phase);
        }
    }
}
