using System;

namespace ARLaserTag.Multiplayer
{
    /// <summary>
    /// Ước lượng giờ của chủ phòng từ các gói nhận được. Gói tới nhanh nhất cho giờ sát nhất, nên giữ độ lệch
    /// lớn nhất và chỉ cho giảm từ từ để bù hai đồng hồ chạy lệch nhau.
    /// </summary>
    internal sealed class HostClock
    {
        private const double k_DriftPerSecond = 0.002;

        private double _offset;
        private double _lastSample;

        public bool HasSample { get; private set; }

        public void Reset() => HasSample = false;

        public void AddSample(double hostTime, double localTime)
        {
            double offset = hostTime - localTime;
            if (HasSample)
                offset = Math.Max(offset, _offset - (localTime - _lastSample) * k_DriftPerSecond);
            _offset = offset;
            _lastSample = localTime;
            HasSample = true;
        }

        public double ToHost(double localTime) => localTime + _offset;
    }
}
