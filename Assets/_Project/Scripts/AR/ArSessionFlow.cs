using System;
using ARLaserTag.Core;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Máy trạng thái thuần C# cho vòng đời phiên AR:
    /// NotStarted → CheckingSupport → (InstallingServices →) RequestingCameraPermission → Starting → Running
    /// Bất kỳ bước nào cũng có thể → Failed.
    /// </summary>
    public sealed class ArSessionFlow
    {
        public ArSessionPhase Phase { get; private set; } = ArSessionPhase.NotStarted;
        public ArFailureReason FailureReason { get; private set; } = ArFailureReason.None;

        /// <summary>Phát ngay sau khi <see cref="Phase"/> và <see cref="FailureReason"/> được cập nhật.</summary>
        public event Action<ArSessionPhase> PhaseChanged;

        /// <summary>Bắt đầu lần đầu: NotStarted → CheckingSupport. Trả về false nếu không ở NotStarted.</summary>
        public bool TryBegin()
        {
            if (Phase != ArSessionPhase.NotStarted) return false;
            Transition(ArSessionPhase.CheckingSupport);
            return true;
        }

        /// <summary>Thử lại: Failed → CheckingSupport. Trả về false nếu không ở Failed.</summary>
        public bool TryRetry()
        {
            if (Phase != ArSessionPhase.Failed) return false;
            FailureReason = ArFailureReason.None;
            Transition(ArSessionPhase.CheckingSupport);
            return true;
        }

        /// <summary>Báo kết quả kiểm tra thiết bị. Chỉ có tác dụng ở CheckingSupport.</summary>
        public void ReportSupport(bool supported, bool needsInstall)
        {
            if (Phase != ArSessionPhase.CheckingSupport) return;

            if (!supported)
            {
                Fail(ArFailureReason.DeviceNotSupported);
                return;
            }

            Transition(needsInstall
                ? ArSessionPhase.InstallingServices
                : ArSessionPhase.RequestingCameraPermission);
        }

        /// <summary>Báo kết quả cài đặt dịch vụ AR. Chỉ có tác dụng ở InstallingServices.</summary>
        public void ReportInstallResult(bool installed)
        {
            if (Phase != ArSessionPhase.InstallingServices) return;

            if (installed)
                Transition(ArSessionPhase.RequestingCameraPermission);
            else
                Fail(ArFailureReason.ServicesInstallFailed);
        }

        /// <summary>Báo kết quả xin quyền camera. Chỉ có tác dụng ở RequestingCameraPermission.</summary>
        public void ReportPermission(CameraPermissionResult result)
        {
            if (Phase != ArSessionPhase.RequestingCameraPermission) return;

            switch (result)
            {
                case CameraPermissionResult.Granted:
                    Transition(ArSessionPhase.Starting);
                    break;
                case CameraPermissionResult.Denied:
                    Fail(ArFailureReason.CameraPermissionDenied);
                    break;
                case CameraPermissionResult.Blocked:
                    Fail(ArFailureReason.CameraPermissionBlocked);
                    break;
            }
        }

        /// <summary>Báo phiên AR đã chạy. Chỉ có tác dụng ở Starting.</summary>
        public void ReportRunning()
        {
            if (Phase != ArSessionPhase.Starting) return;
            Transition(ArSessionPhase.Running);
        }

        /// <summary>Báo lỗi từ bất kỳ bước nào đang chạy. Bỏ qua ở NotStarted và Failed.</summary>
        public void ReportFailure(ArFailureReason reason)
        {
            if (Phase == ArSessionPhase.NotStarted || Phase == ArSessionPhase.Failed) return;
            Fail(reason);
        }

        /// <summary>
        /// Dừng ngay lập tức: bất kỳ pha nào → NotStarted, lý do None.
        /// Không phát sự kiện nếu đã ở NotStarted.
        /// </summary>
        public void Stop()
        {
            if (Phase == ArSessionPhase.NotStarted) return;
            FailureReason = ArFailureReason.None;
            Transition(ArSessionPhase.NotStarted);
        }

        private void Fail(ArFailureReason reason)
        {
            FailureReason = reason;
            Transition(ArSessionPhase.Failed);
        }

        private void Transition(ArSessionPhase next)
        {
            Phase = next;
            PhaseChanged?.Invoke(Phase);
        }
    }
}
