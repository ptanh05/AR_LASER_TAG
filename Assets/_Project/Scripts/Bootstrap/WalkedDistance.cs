using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Quãng đường người chơi đã đi trên mặt sàn. Chỉ cộng khi đã rời điểm cuối một đoạn đủ dài,
    /// nếu không thì tay rung lúc đứng yên cũng bị tính là đi.
    /// </summary>
    public sealed class WalkedDistance
    {
        private readonly float _minStepMeters;
        private Vector3 _last;
        private bool _hasLast;

        public WalkedDistance(float minStepMeters) => _minStepMeters = minStepMeters;

        public float Meters { get; private set; }

        public void Reset()
        {
            Meters = 0f;
            _hasLast = false;
        }

        /// <summary>Ngắt quãng khi mất theo dõi: đoạn nhảy vị trí sau đó không được tính.</summary>
        public void Break() => _hasLast = false;

        public void Add(Vector3 position)
        {
            position.y = 0f;
            if (!_hasLast)
            {
                _last = position;
                _hasLast = true;
                return;
            }

            float step = Vector3.Distance(_last, position);
            if (step < _minStepMeters) return;
            Meters += step;
            _last = position;
        }
    }
}
