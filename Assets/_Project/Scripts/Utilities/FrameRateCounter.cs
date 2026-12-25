using System.Collections.Generic;

namespace ARLaserTag.Utilities
{
    /// <summary>Đếm số khung hình trên giây trong cửa sổ thời gian trượt.</summary>
    public sealed class FrameRateCounter
    {
        private readonly float _windowSeconds;
        private readonly Queue<float> _samples = new Queue<float>();
        private float _total;

        public FrameRateCounter(float windowSeconds)
        {
            _windowSeconds = windowSeconds;
        }

        /// <summary>Số khung hình/giây; 0 cho đến khi cửa sổ đầu tiên được lấp đầy.</summary>
        public float FramesPerSecond { get; private set; }

        /// <summary>Ghi nhận một khung hình. Bỏ qua nếu dt <= 0.</summary>
        public void Tick(float unscaledDeltaTime)
        {
            if (unscaledDeltaTime <= 0f) return;

            _samples.Enqueue(unscaledDeltaTime);
            _total += unscaledDeltaTime;

            // Loại bỏ mẫu cũ, giữ ít nhất một mẫu
            while (_samples.Count > 1 && _total - _samples.Peek() >= _windowSeconds)
            {
                _total -= _samples.Dequeue();
            }

            if (_total >= _windowSeconds)
            {
                FramesPerSecond = _samples.Count / _total;
            }
        }

        public void Reset()
        {
            _samples.Clear();
            _total = 0f;
            FramesPerSecond = 0f;
        }
    }
}
