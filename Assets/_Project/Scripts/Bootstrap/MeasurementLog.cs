using System;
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
        private const string k_Header =
            "timestamp,device,tape_m,error_3d_m,error_along_m,error_lateral_m," +
            "error_height_m,error_yaw_deg,error_direction_deg," +
            "measured_x,measured_y,measured_z,expected_x,expected_y,expected_z," +
            "sample_count,used_count,pos_spread_m,yaw_spread_deg";

        private readonly CsvLogFile _file;
        private readonly string _deviceModel;
        private readonly Func<DateTime> _utcNow;
        private readonly IArenaCalibrationService _calibration;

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
            _file = new CsvLogFile(directory, "arlt-marker-checks.csv", k_Header);
            _calibration = calibration;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
            _deviceModel = deviceModel ?? SystemInfo.deviceModel;
            _calibration.MarkerChecked += OnMarkerChecked;
        }

        public void Dispose() => _calibration.MarkerChecked -= OnMarkerChecked;

        private void OnMarkerChecked(MarkerCheckResult r)
        {
            _file.Append(
                CsvLogFile.Time(_utcNow()),
                _deviceModel,
                CsvLogFile.Number(r.TapeDistanceMeters),
                CsvLogFile.Number(r.PositionErrorMeters),
                CsvLogFile.Number(r.DistanceErrorMeters),
                CsvLogFile.Number(r.LateralErrorMeters),
                CsvLogFile.Number(r.HeightErrorMeters),
                CsvLogFile.Number(r.YawErrorDegrees),
                CsvLogFile.Number(r.DirectionErrorDegrees),
                CsvLogFile.Number(r.MeasuredPosition.x),
                CsvLogFile.Number(r.MeasuredPosition.y),
                CsvLogFile.Number(r.MeasuredPosition.z),
                CsvLogFile.Number(r.ExpectedPosition.x),
                CsvLogFile.Number(r.ExpectedPosition.y),
                CsvLogFile.Number(r.ExpectedPosition.z),
                CsvLogFile.Number(r.Quality.SampleCount),
                CsvLogFile.Number(r.Quality.UsedSampleCount),
                CsvLogFile.Number(r.Quality.PositionSpreadMeters),
                CsvLogFile.Number(r.Quality.YawSpreadDegrees));
        }
    }
}
