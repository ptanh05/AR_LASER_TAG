using System;
using ARLaserTag.Core;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Tự đặt sân quanh người chơi ngay khi máy theo dõi tốt, để chơi một mình không phải làm bước nào.
    /// </summary>
    public sealed class AutoArenaPlacer
    {
        private readonly IArenaCalibrationService _calibration;
        private readonly float _retrySeconds;
        private float _wait;
        private bool _placed;

        public AutoArenaPlacer(IArenaCalibrationService calibration, float retrySeconds)
        {
            _calibration = calibration ?? throw new ArgumentNullException(nameof(calibration));
            _retrySeconds = retrySeconds;
        }

        /// <summary>Bắt đầu một lần đặt mới; gốc sân cũ chỉ bị bỏ khi đặt được gốc mới.</summary>
        public void Begin()
        {
            _placed = false;
            _wait = 0f;
        }

        /// <summary>Gọi mỗi khung hình trong lúc chờ. Trả về true khi sân mới đã dùng được.</summary>
        public bool Tick(float deltaTime)
        {
            if (_placed && _calibration.Phase == CalibrationPhase.Calibrated) return true;
            if (_calibration.Phase == CalibrationPhase.Sampling) return false;

            // Tạo gốc sân hỏng thì nghỉ một chút rồi mới thử lại, không thử dồn dập mỗi khung hình.
            _wait -= deltaTime;
            if (_wait > 0f || !_calibration.PlaceAroundPlayer()) return false;
            _placed = true;
            _wait = _retrySeconds;
            return _calibration.Phase == CalibrationPhase.Calibrated;
        }
    }
}
