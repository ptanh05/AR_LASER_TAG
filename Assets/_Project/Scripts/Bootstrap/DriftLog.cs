using System;
using ARLaserTag.Core;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Ghi mỗi lần đo độ trôi ra file CSV, kèm quãng đường đã đi từ lúc căn chỉnh.
    /// Chỉ được tạo khi Debug.isDebugBuild; hãy gọi Dispose() trong OnDestroy.
    /// </summary>
    public sealed class DriftLog : IDisposable
    {
        private const string k_Header =
            "timestamp,device,minutes_since_calibration,walked_m,drift_m,drift_x,drift_y,drift_z," +
            "drift_yaw_deg,sample_count,used_count,pos_spread_m,yaw_spread_deg";

        // Lớn hơn rung tay khi đứng yên, nhỏ hơn một bước chân.
        private const float k_MinStepMeters = 0.1f;

        private readonly IArenaCalibrationService _calibration;
        private readonly IArenaCoordinateSystem _arena;
        private readonly Func<DateTime> _utcNow;
        private readonly string _deviceModel;
        private readonly CsvLogFile _file;
        private readonly WalkedDistance _walked = new WalkedDistance(k_MinStepMeters);

        public DriftLog(
            string directory,
            IArenaCalibrationService calibration,
            IArenaCoordinateSystem arena,
            Func<DateTime> utcNow = null,
            string deviceModel = null)
        {
            _calibration = calibration;
            _arena = arena;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
            _deviceModel = deviceModel ?? SystemInfo.deviceModel;
            _file = new CsvLogFile(directory, "arlt-drift.csv", k_Header);
            _calibration.DriftMeasured += OnDriftMeasured;
        }

        public void Dispose() => _calibration.DriftMeasured -= OnDriftMeasured;

        /// <summary>Gọi mỗi khung hình với vị trí camera trong tọa độ thế giới.</summary>
        public void Tick(Vector3 cameraPosition)
        {
            if (!_arena.HasOrigin)
                _walked.Reset();
            else if (!_arena.IsReliable)
                _walked.Break();
            else
                _walked.Add(_arena.Frame.WorldToArena(cameraPosition));
        }

        private void OnDriftMeasured(DriftResult r)
        {
            _file.Append(
                CsvLogFile.Time(_utcNow()),
                _deviceModel,
                CsvLogFile.Number(r.SecondsSinceCalibration / 60f),
                CsvLogFile.Number(_walked.Meters),
                CsvLogFile.Number(r.DistanceMeters),
                CsvLogFile.Number(r.Offset.x),
                CsvLogFile.Number(r.Offset.y),
                CsvLogFile.Number(r.Offset.z),
                CsvLogFile.Number(r.YawDegrees),
                CsvLogFile.Number(r.Quality.SampleCount),
                CsvLogFile.Number(r.Quality.UsedSampleCount),
                CsvLogFile.Number(r.Quality.PositionSpreadMeters),
                CsvLogFile.Number(r.Quality.YawSpreadDegrees));
        }
    }
}
