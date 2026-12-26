using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.UI;

namespace ARLaserTag.Bootstrap
{
    /// <summary>Chuỗi tiếng Việt cho bước đặt sân và cảnh báo biên.</summary>
    public static class ArenaSetupText
    {
        public static string Width(float meters) => "Rộng: " + Meters(meters);
        public static string Length(float meters) => "Dài: " + Meters(meters);

        static string Meters(float v) => v.ToString("0.0", TextCatalog.Numbers) + " m";

        public static string Instruction(
            ArenaSetupStep step, CalibrationPhase phase, CalibrationFailureReason reason, bool verificationSuggested,
            bool originFromMarker = true)
        {
            // Khi mất theo dõi thì sân bị ẩn, nên phải nói lý do thay vì hướng dẫn chỉnh sân.
            if (step == ArenaSetupStep.WaitingForOrigin || phase != CalibrationPhase.Calibrated)
                return CalibrationText.ForPhase(phase, reason);

            string text = step == ArenaSetupStep.Adjusting
                ? "Chỉnh đường viền cho vừa phòng, bên trong không có đồ vật.\n" +
                  (originFromMarker
                      ? "Nếu đường viền không nằm trên mặt sàn, hãy đặt marker A xuống sàn và căn chỉnh lại."
                      : "Nếu đường viền không nằm trên mặt sàn, hãy bấm Đặt lại sân.")
                : "Sân đã sẵn sàng.";
            return verificationSuggested
                ? text + "\nVừa phục hồi theo dõi. Nên kiểm tra lại bằng marker."
                : text;
        }

        /// <summary>Nhãn nút quay lại bước đặt gốc sân.</summary>
        public static string OriginButton(bool originFromMarker) =>
            originFromMarker ? "Kiểm tra marker" : "Đặt lại sân";

        /// <summary>Cảnh báo biên; null khi không cần cảnh báo.</summary>
        public static string Boundary(BoundaryZone zone)
        {
            switch (zone)
            {
                case BoundaryZone.NearEdge:
                    return "Sắp ra khỏi sân";
                case BoundaryZone.Outside:
                    return "Bạn đã ra ngoài sân! Dừng lại và quay vào trong.";
                default:
                    return null;
            }
        }
    }
}
