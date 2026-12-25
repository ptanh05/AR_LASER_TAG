using System;
using ARLaserTag.Core;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Lọc nhiễu trạng thái tracking bằng cửa sổ xác nhận: Good→Lost sau
    /// <c>lossConfirmSeconds</c>, Lost→Good sau <c>recoveryConfirmSeconds</c>.
    /// Chuyển sang/từ NotAvailable luôn tức thì; thay đổi vấn đề khi Lost báo ngay.
    /// </summary>
    public sealed class TrackingStatusFilter
    {
        private readonly float _lossConfirmSeconds;
        private readonly float _recoveryConfirmSeconds;
        private float _pendingTimer;

        public TrackingStatusFilter(float lossConfirmSeconds, float recoveryConfirmSeconds)
        {
            if (lossConfirmSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(lossConfirmSeconds));
            if (recoveryConfirmSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(recoveryConfirmSeconds));

            _lossConfirmSeconds = lossConfirmSeconds;
            _recoveryConfirmSeconds = recoveryConfirmSeconds;
            Current = TrackingStatus.NotAvailable;
        }

        public TrackingStatus Current { get; private set; }

        /// <summary>
        /// Cập nhật bộ lọc. Trả về <c>true</c> nếu <see cref="Current"/> thay đổi.
        /// </summary>
        public bool Update(TrackingStatus raw, float deltaTime)
        {
            var previous = Current;

            // Chuyển sang NotAvailable luôn tức thì
            if (raw.Quality == TrackingQuality.NotAvailable)
            {
                _pendingTimer = 0f;
                Current = TrackingStatus.NotAvailable;
                return Current != previous;
            }

            // Từ NotAvailable sang bất kỳ trạng thái nào cũng tức thì
            if (Current.Quality == TrackingQuality.NotAvailable)
            {
                _pendingTimer = 0f;
                Current = raw;
                return Current != previous;
            }

            if (Current.Quality == TrackingQuality.Good)
            {
                if (raw.Quality == TrackingQuality.Lost)
                {
                    _pendingTimer += deltaTime;
                    if (_pendingTimer >= _lossConfirmSeconds)
                    {
                        _pendingTimer = 0f;
                        Current = raw; // dùng vấn đề mới nhất
                        return true;
                    }
                    return false;
                }

                // raw vẫn Good: đặt lại bộ đếm nếu có
                _pendingTimer = 0f;
                return false;
            }

            // Current == Lost
            if (raw.Quality == TrackingQuality.Good)
            {
                _pendingTimer += deltaTime;
                if (_pendingTimer >= _recoveryConfirmSeconds)
                {
                    _pendingTimer = 0f;
                    Current = TrackingStatus.Good;
                    return true;
                }
                return false;
            }

            // raw vẫn Lost: đặt lại bộ đếm phục hồi; báo thay đổi vấn đề ngay
            _pendingTimer = 0f;
            if (raw.Issue != Current.Issue)
            {
                Current = raw;
                return true;
            }
            return false;
        }

        public void Reset()
        {
            Current = TrackingStatus.NotAvailable;
            _pendingTimer = 0f;
        }
    }
}
