using System.Globalization;
using System.Text;
using ARLaserTag.Core;
using ARLaserTag.UI;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Hàm tĩnh tạo tất cả chuỗi tiếng Việt cho giao diện căn chỉnh sân.
    /// Thuần C#, không phụ thuộc Unity lifecycle.
    /// </summary>
    public static class CalibrationText
    {
        static readonly NumberFormatInfo s_Fmt = TextCatalog.Numbers;

        // -----------------------------------------------------------------
        // Định dạng khoảng cách
        // -----------------------------------------------------------------

        /// <summary>Khoảng cách A–B người đo đã đặt bằng thước (luôn dùng mét, hai chữ số thập phân).</summary>
        public static string TapeDisplay(float meters) => "Thước đo từ A đến B: " + Meters(meters);

        static string Meters(float v) => v.ToString("0.00", s_Fmt) + " m";
        static string Cm(float v) => (v * 100f).ToString("0.0", s_Fmt) + " cm";

        // Nhỏ hơn 1 m thì dùng cm, còn lại dùng m.
        static string Distance(float v) => v < 1f ? Cm(v) : Meters(v);

        // -----------------------------------------------------------------
        // Hướng dẫn theo giai đoạn
        // -----------------------------------------------------------------

        /// <summary>
        /// Hướng dẫn chính cho giai đoạn calibration và lý do thất bại.
        /// Luôn trả về chuỗi khác rỗng.
        /// </summary>
        public static string ForPhase(CalibrationPhase phase, CalibrationFailureReason reason)
        {
            switch (phase)
            {
                case CalibrationPhase.NotStarted:
                    return "Đặt marker A nằm phẳng trên sàn, rồi bấm Quét marker A.";
                case CalibrationPhase.SearchingMarker:
                    return "Đặt marker A nằm phẳng trên sàn, rồi hướng camera vào hình đó.";
                case CalibrationPhase.Sampling:
                    return "Giữ yên máy và hướng vào marker A.";
                case CalibrationPhase.Calibrated:
                    return "Căn chỉnh xong. Sân đã được định vị.";
                case CalibrationPhase.Suspended:
                    return "Mất theo dõi. Hãy từ từ nhìn quanh phòng.";
                case CalibrationPhase.NeedsRescan:
                    return "Mất theo dõi quá lâu. Hãy căn chỉnh lại.";
                case CalibrationPhase.Failed:
                    return ForFailureReason(reason);
                default:
                    return "Trạng thái không xác định.";
            }
        }

        /// <summary>
        /// Hướng dẫn khi chơi một mình, lúc sân đặt được ngay trên sàn mà không cần marker.
        /// Trả về null ở những bước mà hướng dẫn chung đã đủ.
        /// </summary>
        public static string ForFloor(
            CalibrationPhase phase, CalibrationFailureReason reason, bool floorInView, bool originFromMarker)
        {
            string hint = floorInView
                ? "Đã thấy sàn. Quay mặt về phía giữa phòng rồi bấm Đặt sân ở đây."
                : "Đứng thẳng, hướng camera xuống sàn và đưa máy qua lại thật chậm.";
            switch (phase)
            {
                case CalibrationPhase.NotStarted:
                    return hint;
                case CalibrationPhase.NeedsRescan:
                    return "Mất theo dõi quá lâu nên phải đặt lại sân.\n" + hint;
                case CalibrationPhase.Failed:
                    return ForFailureReason(reason) + "\n" + hint;
                case CalibrationPhase.Sampling:
                    return originFromMarker ? null : "Đang đặt sân, hãy giữ yên máy.";
                case CalibrationPhase.Calibrated:
                    return originFromMarker ? null : "Muốn đổi chỗ, hãy ra chỗ mới và nhìn xuống sàn.\n" + hint;
                default:
                    return null;
            }
        }

        /// <summary>Mô tả lý do thất bại calibration. Luôn trả về chuỗi khác rỗng.</summary>
        public static string ForFailureReason(CalibrationFailureReason reason)
        {
            switch (reason)
            {
                case CalibrationFailureReason.None:
                    return "Căn chỉnh thất bại. Hãy thử lại.";
                case CalibrationFailureReason.MarkerNotFound:
                    return "Không tìm thấy marker A. Hãy giữ marker trong tầm nhìn và thử lại.";
                case CalibrationFailureReason.SamplesTooNoisy:
                    return "Các mẫu quá lệch nhau. Hãy giữ máy yên hơn khi nhìn vào marker.";
                case CalibrationFailureReason.AnchorCreationFailed:
                    return "Không tạo được điểm neo. Hãy thử lại.";
                case CalibrationFailureReason.TrackingLost:
                    return "Mất theo dõi trong lúc căn chỉnh. Hãy thử lại.";
                default:
                    return "Căn chỉnh thất bại. Hãy thử lại.";
            }
        }

        /// <summary>Mô tả lý do phép đo sau căn chỉnh hỏng. Luôn trả về chuỗi khác rỗng.</summary>
        public static string ForCheckFailure(
            CalibrationFailureReason reason, MarkerCheckKind kind = MarkerCheckKind.MarkerB)
        {
            if (kind == MarkerCheckKind.Drift)
            {
                switch (reason)
                {
                    case CalibrationFailureReason.MarkerNotFound:
                        return "Không tìm thấy marker A. Hãy giữ marker trong tầm nhìn và đo độ trôi lại.";
                    case CalibrationFailureReason.SamplesTooNoisy:
                        return "Chưa đo được độ trôi vì các mẫu quá lệch nhau. Hãy giữ máy yên hơn và đo lại.";
                    case CalibrationFailureReason.TrackingLost:
                        return "Mất theo dõi khi đang đo độ trôi. Hãy đo lại.";
                    default:
                        return "Đo độ trôi thất bại. Hãy đo lại.";
                }
            }

            switch (reason)
            {
                case CalibrationFailureReason.MarkerNotFound:
                    return "Không tìm thấy marker B. Hãy giữ marker trong tầm nhìn và kiểm tra lại.";
                case CalibrationFailureReason.SamplesTooNoisy:
                    return "Chưa đo được marker B vì các mẫu quá lệch nhau. Hãy giữ máy yên hơn và kiểm tra lại.";
                case CalibrationFailureReason.TrackingLost:
                    return "Mất theo dõi khi đang kiểm tra marker B. Hãy kiểm tra lại.";
                default:
                    return "Kiểm tra marker B thất bại. Hãy kiểm tra lại.";
            }
        }

        /// <summary>Mô tả lý do marker chưa dùng được. Luôn trả về chuỗi khác rỗng.</summary>
        public static string ForViewIssue(MarkerViewIssue issue)
        {
            switch (issue)
            {
                case MarkerViewIssue.None:
                    return "Marker trong tầm nhìn tốt.";
                case MarkerViewIssue.NotVisible:
                    return "Hướng camera vào marker.";
                case MarkerViewIssue.TooFar:
                    return "Marker ở xa quá, hãy lại gần hơn.";
                case MarkerViewIssue.TooClose:
                    return "Marker ở gần quá, hãy lùi ra xa hơn.";
                case MarkerViewIssue.TooOblique:
                    return "Nhìn marker quá nghiêng, hãy đưa máy lên phía trên marker.";
                default:
                    return "Hướng camera vào marker.";
            }
        }

        /// <summary>
        /// Hướng dẫn trong lúc đo marker B hoặc đo độ trôi. Luôn trả về chuỗi khác rỗng.
        /// <paramref name="sampleCount"/> và <paramref name="targetSampleCount"/> dùng khi đang lấy mẫu.
        /// </summary>
        public static string ForCheckPhase(
            MarkerCheckPhase phase, int sampleCount, int targetSampleCount,
            MarkerCheckKind kind = MarkerCheckKind.MarkerB)
        {
            switch (phase)
            {
                case MarkerCheckPhase.Idle:
                    return "Nhấn nút kiểm tra để đo sai số thật.";
                case MarkerCheckPhase.SearchingMarker:
                    return kind == MarkerCheckKind.Drift
                        ? "Đo độ trôi: hướng camera vào marker A."
                        : "Hướng camera vào marker B.";
                case MarkerCheckPhase.Sampling:
                    return "Giữ yên: " + sampleCount.ToString() + "/" + targetSampleCount.ToString();
                default:
                    return "Nhấn nút kiểm tra để đo sai số thật.";
            }
        }

        // -----------------------------------------------------------------
        // Nhãn nút
        // -----------------------------------------------------------------

        /// <summary>
        /// Nhãn nút bắt đầu/thử lại. Trả về null khi nút phải ẩn
        /// (đang tìm marker, đang lấy mẫu, đang tạm mất theo dõi hoặc đang đo marker B).
        /// </summary>
        public static string StartButtonLabel(
            CalibrationPhase phase, MarkerCheckPhase checkPhase, bool originFromMarker = true)
        {
            // Chạm nhầm lúc đang đo marker B sẽ mất cả lần đo lẫn gốc sân.
            if (checkPhase != MarkerCheckPhase.Idle) return null;

            switch (phase)
            {
                case CalibrationPhase.NotStarted:
                    return "Quét marker A";
                case CalibrationPhase.Failed:
                case CalibrationPhase.Calibrated:
                case CalibrationPhase.NeedsRescan:
                    return originFromMarker ? "Quét lại marker A" : "Quét marker A";
                default:
                    // SearchingMarker, Sampling, Suspended
                    return null;
            }
        }

        // -----------------------------------------------------------------
        // Độ dao động mẫu
        // -----------------------------------------------------------------

        /// <summary>
        /// Mô tả độ dao động mẫu của một lần căn chỉnh.
        /// Dùng từ "Độ dao động mẫu" – KHÔNG phải sai số thật.
        /// </summary>
        public static string QualityText(CalibrationQuality quality)
        {
            string pos = Distance(quality.PositionSpreadMeters);
            string yaw = quality.YawSpreadDegrees.ToString("0.0", s_Fmt) + "°";
            return "Độ dao động mẫu: vị trí " + pos + ", góc " + yaw
                + " (" + quality.UsedSampleCount.ToString() + "/"
                + quality.SampleCount.ToString() + " mẫu)";
        }

        // -----------------------------------------------------------------
        // Kết quả kiểm tra marker B
        // -----------------------------------------------------------------

        /// <summary>
        /// Mô tả sai số thật từ kết quả đo marker B.
        /// Dùng từ "Sai số thật" – KHÔNG phải độ dao động mẫu.
        /// Thông báo có đạt giới hạn không và gợi ý căn chỉnh lại nếu không đạt.
        /// </summary>
        public static string ResultText(MarkerCheckResult result, float maxErrorMeters)
        {
            string posErr = Distance(result.PositionErrorMeters);
            string maxErr = Distance(maxErrorMeters);
            bool ok = result.IsWithin(maxErrorMeters);
            string verdict = ok
                ? "trong giới hạn " + maxErr
                : "vượt giới hạn " + maxErr + " – hãy căn chỉnh lại";
            return "Sai số thật: " + posErr + " (" + verdict + ")";
        }

        /// <summary>Sai số thật tách theo từng hướng, để biết nên sửa cách đặt marker hay căn chỉnh lại.</summary>
        public static string ResultDetailText(MarkerCheckResult result)
        {
            return "Máy đo " + Signed(result.DistanceErrorMeters, "xa hơn thước ", "gần hơn thước ")
                + ", lệch " + Signed(result.LateralErrorMeters, "phải ", "trái ")
                + ", " + Signed(result.HeightErrorMeters, "cao hơn ", "thấp hơn ")
                + ", hướng lệch " + Mathf.Abs(result.DirectionErrorDegrees).ToString("0.0", s_Fmt) + "°";
        }

        /// <summary>Độ trôi của gốc sân, tuổi của gốc sân và hướng trôi.</summary>
        public static string DriftText(DriftResult result, float maxDriftMeters)
        {
            string limit = Distance(maxDriftMeters);
            string verdict = result.IsWithin(maxDriftMeters)
                ? "trong giới hạn " + limit
                : "vượt giới hạn " + limit + " – hãy căn chỉnh lại";
            string minutes = (result.SecondsSinceCalibration / 60f).ToString("0.0", s_Fmt);
            return "Độ trôi sau " + minutes + " phút: " + Distance(result.DistanceMeters) + " (" + verdict + ")\n"
                + "Marker A lệch " + Signed(result.Offset.x, "phải ", "trái ")
                + ", " + Signed(result.Offset.z, "về trước ", "về sau ")
                + ", " + Signed(result.Offset.y, "cao hơn ", "thấp hơn ")
                + ", xoay " + Mathf.Abs(result.YawDegrees).ToString("0.0", s_Fmt) + "°";
        }

        // Ghi hướng bằng chữ: người đọc không phải nhớ dấu cộng trừ nghĩa là phía nào.
        static string Signed(float meters, string positive, string negative) =>
            (meters >= 0f ? positive : negative) + Distance(Mathf.Abs(meters));

        /// <summary>
        /// Các dòng số đo dưới phần hướng dẫn: độ dao động mẫu của marker A, rồi kết quả hoặc
        /// lý do hỏng của phép đo gần nhất. Rỗng khi chưa có gốc sân.
        /// </summary>
        public static string Measurements(
            IArenaCalibrationService calibration, float maxErrorMeters, float maxDriftMeters)
        {
            bool hasOrigin = calibration.Phase == CalibrationPhase.Calibrated
                || calibration.Phase == CalibrationPhase.Suspended;
            if (!hasOrigin || !calibration.Quality.HasValue)
                return "";

            string text = QualityText(calibration.Quality.Value);

            // Khi đang đo lại thì kết quả cũ dễ bị đọc nhầm thành kết quả mới.
            if (calibration.CheckPhase != MarkerCheckPhase.Idle)
                return text;

            if (calibration.CheckFailureReason != CalibrationFailureReason.None)
                return text + "\n" + ForCheckFailure(calibration.CheckFailureReason, calibration.CheckKind);

            if (calibration.CheckKind == MarkerCheckKind.Drift)
            {
                return calibration.LastDrift.HasValue
                    ? text + "\n" + DriftText(calibration.LastDrift.Value, maxDriftMeters)
                    : text;
            }

            if (calibration.LastCheck.HasValue)
            {
                MarkerCheckResult check = calibration.LastCheck.Value;
                return text + "\n" + ResultText(check, maxErrorMeters) + "\n" + ResultDetailText(check);
            }

            return text;
        }

        // -----------------------------------------------------------------
        // Hướng dẫn tổng hợp cho CalibrationPanel
        // -----------------------------------------------------------------

        /// <summary>
        /// Hướng dẫn tổng hợp kết hợp nhiều nguồn trạng thái.
        /// Hiển thị thông báo phát hiện sàn, số mẫu và view issue khi phù hợp.
        /// </summary>
        public static string Instruction(
            CalibrationPhase phase,
            CalibrationFailureReason reason,
            MarkerViewIssue viewIssue,
            MarkerCheckPhase checkPhase,
            int sampleCount,
            int targetSampleCount,
            bool floorDetected,
            bool verificationSuggested,
            MarkerCheckKind checkKind = MarkerCheckKind.MarkerB)
        {
            var sb = new StringBuilder();

            // Khi đang đo, ưu tiên hiển thị trạng thái của phép đo.
            if (phase == CalibrationPhase.Calibrated && checkPhase != MarkerCheckPhase.Idle)
            {
                sb.Append(ForCheckPhase(checkPhase, sampleCount, targetSampleCount, checkKind));
                if (checkPhase == MarkerCheckPhase.SearchingMarker
                    && viewIssue != MarkerViewIssue.None && viewIssue != MarkerViewIssue.NotVisible)
                {
                    sb.Append('\n');
                    sb.Append(ForViewIssue(viewIssue));
                }
                return sb.ToString();
            }

            // Cảnh báo chưa phát hiện sàn khi đang tìm hoặc lấy mẫu.
            bool warnFloor = !floorDetected &&
                (phase == CalibrationPhase.SearchingMarker || phase == CalibrationPhase.Sampling);
            if (warnFloor)
            {
                sb.Append("Chưa phát hiện sàn nhà. Hướng camera xuống sàn trước.");
                sb.Append('\n');
            }

            if (phase == CalibrationPhase.Sampling)
            {
                sb.Append("Giữ yên máy: " + sampleCount.ToString() + "/" + targetSampleCount.ToString());
                if (viewIssue != MarkerViewIssue.None)
                {
                    sb.Append('\n');
                    sb.Append(ForViewIssue(viewIssue));
                }
            }
            else if (phase == CalibrationPhase.Calibrated && verificationSuggested)
            {
                sb.Append("Vừa phục hồi. Hãy kiểm tra lại bằng marker B.");
            }
            else
            {
                sb.Append(ForPhase(phase, reason));
                // NotVisible chỉ lặp lại đúng câu vừa ghi ở trên.
                if (phase == CalibrationPhase.SearchingMarker
                    && viewIssue != MarkerViewIssue.None && viewIssue != MarkerViewIssue.NotVisible)
                {
                    sb.Append('\n');
                    sb.Append(ForViewIssue(viewIssue));
                }
            }

            return sb.ToString();
        }
    }
}
