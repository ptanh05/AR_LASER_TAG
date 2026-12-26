using ARLaserTag.Core;
using ARLaserTag.UI;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>Chuỗi tiếng Việt mô tả trạng thái phiên AR và tracking.</summary>
    public static class ArStatusText
    {
        public static string ForPhase(ArSessionPhase phase, ArFailureReason reason)
        {
            switch (phase)
            {
                case ArSessionPhase.NotStarted:
                    return "Chưa bắt đầu";
                case ArSessionPhase.CheckingSupport:
                    return "Đang kiểm tra hỗ trợ AR…";
                case ArSessionPhase.InstallingServices:
                    return "Đang cài đặt dịch vụ ARCore…";
                case ArSessionPhase.RequestingCameraPermission:
                    return "Đang yêu cầu quyền truy cập camera…";
                case ArSessionPhase.Starting:
                    return "Đang khởi động phiên AR…";
                case ArSessionPhase.Running:
                    return "AR đang chạy";
                case ArSessionPhase.Failed:
                    return ForFailure(reason);
                default:
                    return "Trạng thái không xác định";
            }
        }

        static string ForFailure(ArFailureReason reason)
        {
            switch (reason)
            {
                case ArFailureReason.None:
                    return "Phiên AR bị lỗi";
                case ArFailureReason.DeviceNotSupported:
                    return "Điện thoại này không hỗ trợ AR nên không vào trận được";
                case ArFailureReason.ServicesInstallFailed:
                    return "Chưa cài được Dịch vụ Google Play cho AR. Hãy cài từ CH Play rồi thử lại. Nếu CH Play báo máy không tương thích thì máy này không chơi được AR";
                case ArFailureReason.CameraPermissionDenied:
                    return "Ứng dụng cần quyền truy cập camera để chạy AR";
                case ArFailureReason.CameraPermissionBlocked:
                    return "Quyền camera bị chặn — vui lòng mở Cài đặt để cấp quyền";
                case ArFailureReason.Unknown:
                    return "Phiên AR bị lỗi không xác định";
                default:
                    return "Lỗi không xác định";
            }
        }

        public static string ForTracking(TrackingStatus status)
        {
            switch (status.Quality)
            {
                case TrackingQuality.NotAvailable:
                    return "Chưa theo dõi được chuyển động";
                case TrackingQuality.Good:
                    return "Theo dõi chuyển động tốt";
                case TrackingQuality.Lost:
                    return ForLostIssue(status.Issue);
                default:
                    return "Không xác định được trạng thái theo dõi chuyển động";
            }
        }

        static string ForLostIssue(TrackingIssue issue)
        {
            switch (issue)
            {
                case TrackingIssue.None:
                    return "Đã mất theo dõi chuyển động";
                case TrackingIssue.Initializing:
                    return "Đang làm quen với không gian — hãy di chuyển điện thoại chậm quanh phòng";
                case TrackingIssue.Relocalizing:
                    return "Đang xác định lại vị trí…";
                case TrackingIssue.InsufficientLight:
                    return "Thiếu ánh sáng — hãy di chuyển đến nơi sáng hơn";
                case TrackingIssue.InsufficientFeatures:
                    return "Bề mặt quá trơn — hãy hướng camera vào nơi có nhiều chi tiết";
                case TrackingIssue.ExcessiveMotion:
                    return "Di chuyển quá nhanh — hãy giảm tốc độ";
                case TrackingIssue.CameraUnavailable:
                    return "Camera không khả dụng";
                case TrackingIssue.Unknown:
                    return "Mất theo dõi chuyển động (chưa rõ lý do)";
                default:
                    return "Đã mất theo dõi chuyển động";
            }
        }

        /// <summary>
        /// Dòng số liệu kỹ thuật. Các tọa độ cách nhau bằng dấu chấm phẩy vì dấu phẩy đã dùng
        /// cho phần thập phân.
        /// </summary>
        public static string Diagnostics(Vector3 position, float framesPerSecond, string graphicsApi)
        {
            var fmt = TextCatalog.Numbers;
            return "Vị trí: (" + position.x.ToString("0.00", fmt)
                + "; " + position.y.ToString("0.00", fmt)
                + "; " + position.z.ToString("0.00", fmt)
                + ") m   Khung hình/giây: " + framesPerSecond.ToString("0", fmt)
                + "   Đồ họa: " + graphicsApi;
        }
    }
}
