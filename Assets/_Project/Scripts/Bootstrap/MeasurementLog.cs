using System;
using System.Globalization;
using System.IO;
using System.Text;
using ARLaserTag.Core;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Ghi mỗi kết quả kiểm tra marker B ra file CSV để phân tích ngoại tuyến.
    /// Chỉ được tạo khi Debug.isDebugBuild; hãy gọi Dispose() trong OnDestroy.
    /// </summary>
    public sealed class MeasurementLog : IDisposable
    {
        static readonly string k_Header =
            "timestamp,device,tape_m,error_3d_m,error_along_m,error_lateral_m," +
            "error_height_m,error_yaw_deg,error_direction_deg," +
            "measured_x,measured_y,measured_z,expected_x,expected_y,expected_z," +
            "sample_count,used_count,pos_spread_m,yaw_spread_deg";

        private readonly string _filePath;
        private readonly string _deviceModel;
        private readonly Func<DateTime> _utcNow;
        private readonly IArenaCalibrationService _calibration;
        private bool _disposed;

        /// <param name="directory">Thư mục chứa file CSV.</param>
        /// <param name="calibration">Dịch vụ căn chỉnh để đăng ký sự kiện MarkerChecked.</param>
        /// <param name="utcNow">Hàm lấy giờ UTC; null thì dùng DateTime.UtcNow (cho phép test kiểm soát thời gian).</param>
        /// <param name="deviceModel">Nhãn thiết bị; null thì dùng SystemInfo.deviceModel.</param>
        public MeasurementLog(
            string directory,
            IArenaCalibrationService calibration,
            Func<DateTime> utcNow = null,
            string deviceModel = null)
        {
            _filePath = Path.Combine(directory, "arlt-marker-checks.csv");
            _calibration = calibration;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
            _deviceModel = deviceModel ?? SystemInfo.deviceModel;
            _calibration.MarkerChecked += OnMarkerChecked;
            Debug.Log("[ARLT] Nhật ký kiểm tra marker: " + _filePath);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _calibration.MarkerChecked -= OnMarkerChecked;
        }

        private void OnMarkerChecked(MarkerCheckResult result)
        {
            if (_disposed) return;
            try
            {
                bool isNew = !File.Exists(_filePath);
                using (var sw = new StreamWriter(_filePath, append: true, encoding: new UTF8Encoding(false)))
                {
                    if (isNew)
                        sw.WriteLine(k_Header);
                    sw.WriteLine(BuildLine(result));
                }
                Debug.Log("[ARLT] Đã ghi kết quả kiểm tra marker vào " + _filePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ARLT] Không ghi được nhật ký kiểm tra: " + ex.Message);
            }
        }

        private string BuildLine(MarkerCheckResult r)
        {
            var sb = new StringBuilder();
            var q = r.Quality;

            Append(sb, _utcNow().ToString("o", CultureInfo.InvariantCulture));
            sb.Append(',');
            Append(sb, _deviceModel);
            sb.Append(',');
            sb.Append(r.TapeDistanceMeters.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.PositionErrorMeters.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.DistanceErrorMeters.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.LateralErrorMeters.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.HeightErrorMeters.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.YawErrorDegrees.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.DirectionErrorDegrees.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.MeasuredPosition.x.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.MeasuredPosition.y.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.MeasuredPosition.z.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.ExpectedPosition.x.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.ExpectedPosition.y.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.ExpectedPosition.z.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(q.SampleCount.ToString(CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(q.UsedSampleCount.ToString(CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(q.PositionSpreadMeters.ToString("G", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(q.YawSpreadDegrees.ToString("G", CultureInfo.InvariantCulture));

            return sb.ToString();
        }

        // Bọc trong nháy kép nếu trường chứa dấu phẩy, nháy kép hoặc dòng mới.
        private static void Append(StringBuilder sb, string field)
        {
            if (field == null) field = "";
            bool needsQuote = field.IndexOf(',') >= 0
                || field.IndexOf('"') >= 0
                || field.IndexOf('\n') >= 0
                || field.IndexOf('\r') >= 0;
            if (needsQuote)
            {
                sb.Append('"');
                sb.Append(field.Replace("\"", "\"\""));
                sb.Append('"');
            }
            else
            {
                sb.Append(field);
            }
        }
    }
}
