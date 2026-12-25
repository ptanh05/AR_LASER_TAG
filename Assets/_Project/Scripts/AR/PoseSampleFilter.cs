using System;
using ARLaserTag.Core;
using UnityEngine;

namespace ARLaserTag.AR
{
    /// <summary>Vị trí và góc xoay ngang trung bình sau khi lọc mẫu lệch, cùng chất lượng đo.</summary>
    public readonly struct PoseSampleResult
    {
        public PoseSampleResult(Vector3 position, float yawDegrees, CalibrationQuality quality)
        {
            Position = position;
            YawDegrees = yawDegrees;
            Quality = quality;
        }

        public Vector3 Position { get; }
        public float YawDegrees { get; }
        public CalibrationQuality Quality { get; }
    }

    /// <summary>
    /// Bộ lọc mẫu marker thuần C#: bỏ mẫu lệch khỏi trung vị, lấy trung bình các mẫu còn lại.
    /// Không cấp phát bộ nhớ sau khi khởi tạo.
    /// </summary>
    public sealed class PoseSampleFilter
    {
        private readonly int _capacity;
        private readonly int _minUsedSamples;
        private readonly float _outlierDistanceSq; // so sánh với bình phương khoảng cách tránh sqrt mỗi lần
        private readonly float _outlierYaw;
        private readonly float _maxPositionSpread;
        private readonly float _maxYawSpread;

        // Bộ nhớ cố định; không cấp phát thêm sau khi tạo
        private readonly Vector3[] _positions;
        private readonly float[] _yaws;
        private readonly float[] _sortBuf;
        private readonly bool[] _kept;

        private int _count;

        public PoseSampleFilter(
            int capacity,
            int minUsedSamples,
            float outlierDistanceMeters,
            float outlierYawDegrees,
            float maxPositionSpreadMeters,
            float maxYawSpreadDegrees)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (minUsedSamples < 1) throw new ArgumentOutOfRangeException(nameof(minUsedSamples));
            if (outlierDistanceMeters < 0f) throw new ArgumentOutOfRangeException(nameof(outlierDistanceMeters));
            if (outlierYawDegrees < 0f) throw new ArgumentOutOfRangeException(nameof(outlierYawDegrees));
            if (maxPositionSpreadMeters < 0f) throw new ArgumentOutOfRangeException(nameof(maxPositionSpreadMeters));
            if (maxYawSpreadDegrees < 0f) throw new ArgumentOutOfRangeException(nameof(maxYawSpreadDegrees));

            _capacity = capacity;
            _minUsedSamples = minUsedSamples;
            _outlierDistanceSq = outlierDistanceMeters * outlierDistanceMeters;
            _outlierYaw = outlierYawDegrees;
            _maxPositionSpread = maxPositionSpreadMeters;
            _maxYawSpread = maxYawSpreadDegrees;

            _positions = new Vector3[capacity];
            _yaws = new float[capacity];
            _sortBuf = new float[capacity];
            _kept = new bool[capacity];
        }

        /// <summary>Số mẫu đã thêm.</summary>
        public int Count => _count;

        /// <summary>Xóa toàn bộ mẫu.</summary>
        public void Clear() => _count = 0;

        /// <summary>Thêm mẫu. Ném <see cref="InvalidOperationException"/> nếu đã đầy.</summary>
        public void Add(Vector3 position, float yawDegrees)
        {
            if (_count >= _capacity)
                throw new InvalidOperationException("Bộ đệm mẫu đã đầy.");
            _positions[_count] = position;
            _yaws[_count] = yawDegrees;
            _count++;
        }

        /// <summary>
        /// Tính trung bình vị trí và góc xoay sau khi lọc mẫu lệch.
        /// Trả về true nếu đủ mẫu và độ dao động nằm trong ngưỡng.
        /// <paramref name="result"/> được điền khi có ít nhất một mẫu hợp lệ, mặc định khi không có.
        /// </summary>
        public bool TrySolve(out PoseSampleResult result)
        {
            if (_count == 0)
            {
                result = default;
                return false;
            }

            // Tính trung vị vị trí (theo từng thành phần độc lập)
            Vector3 medianPos = ComputeMedianPosition();

            // Tính trung vị góc xoay ngang (không bị ảnh hưởng bởi nhảy ±180°)
            float medianYaw = ComputeMedianYaw();

            // Đánh dấu mẫu hợp lệ: loại mẫu xa trung vị vị trí HOẶC lệch góc quá ngưỡng
            int keptCount = 0;
            for (int i = 0; i < _count; i++)
            {
                float dx = _positions[i].x - medianPos.x;
                float dy = _positions[i].y - medianPos.y;
                float dz = _positions[i].z - medianPos.z;
                float distSq = dx * dx + dy * dy + dz * dz;
                float yawDelta = Mathf.Abs(Mathf.DeltaAngle(_yaws[i], medianYaw));
                _kept[i] = distSq <= _outlierDistanceSq && yawDelta <= _outlierYaw;
                if (_kept[i]) keptCount++;
            }

            if (keptCount == 0)
            {
                result = default;
                return false;
            }

            // Tính trung bình vị trí và trung bình vòng tròn góc xoay của các mẫu hợp lệ
            Vector3 meanPos = Vector3.zero;
            float sinSum = 0f;
            float cosSum = 0f;
            for (int i = 0; i < _count; i++)
            {
                if (!_kept[i]) continue;
                meanPos.x += _positions[i].x;
                meanPos.y += _positions[i].y;
                meanPos.z += _positions[i].z;
                float rad = _yaws[i] * Mathf.Deg2Rad;
                sinSum += Mathf.Sin(rad);
                cosSum += Mathf.Cos(rad);
            }
            float invKept = 1f / keptCount;
            meanPos.x *= invKept;
            meanPos.y *= invKept;
            meanPos.z *= invKept;

            // atan2 trả về (-π, π] → độ là (-180, 180]
            float meanYaw = Mathf.Atan2(sinSum, cosSum) * Mathf.Rad2Deg;

            // Tính RMS khoảng cách vị trí và RMS lệch góc (trên các mẫu hợp lệ)
            float posRmsSq = 0f;
            float yawRmsSq = 0f;
            for (int i = 0; i < _count; i++)
            {
                if (!_kept[i]) continue;
                float dx = _positions[i].x - meanPos.x;
                float dy = _positions[i].y - meanPos.y;
                float dz = _positions[i].z - meanPos.z;
                posRmsSq += dx * dx + dy * dy + dz * dz;
                float dy2 = Mathf.DeltaAngle(_yaws[i], meanYaw);
                yawRmsSq += dy2 * dy2;
            }
            float posRms = Mathf.Sqrt(posRmsSq * invKept);
            float yawRms = Mathf.Sqrt(yawRmsSq * invKept);

            var quality = new CalibrationQuality(_count, keptCount, posRms, yawRms);
            result = new PoseSampleResult(meanPos, meanYaw, quality);

            return keptCount >= _minUsedSamples
                && posRms <= _maxPositionSpread
                && yawRms <= _maxYawSpread;
        }

        // Tính trung vị từng thành phần x, y, z của vị trí
        private Vector3 ComputeMedianPosition()
        {
            for (int i = 0; i < _count; i++) _sortBuf[i] = _positions[i].x;
            float medX = Median(_count);

            for (int i = 0; i < _count; i++) _sortBuf[i] = _positions[i].y;
            float medY = Median(_count);

            for (int i = 0; i < _count; i++) _sortBuf[i] = _positions[i].z;
            float medZ = Median(_count);

            return new Vector3(medX, medY, medZ);
        }

        // Tính trung vị góc xoay ngang; "mở khóa" tất cả các góc quanh mẫu tham chiếu trước khi sắp xếp
        private float ComputeMedianYaw()
        {
            float reference = _yaws[0];
            for (int i = 0; i < _count; i++)
            {
                // DeltaAngle trả về hiệu góc gần nhất trong (-180, 180]
                _sortBuf[i] = reference + Mathf.DeltaAngle(reference, _yaws[i]);
            }
            float rawMedian = Median(_count);
            return NormalizeAngle(rawMedian);
        }

        // Sắp xếp chèn (insertion sort) trên _sortBuf[0..count-1] rồi trả về trung vị
        private float Median(int count)
        {
            for (int i = 1; i < count; i++)
            {
                float key = _sortBuf[i];
                int j = i - 1;
                while (j >= 0 && _sortBuf[j] > key)
                {
                    _sortBuf[j + 1] = _sortBuf[j];
                    j--;
                }
                _sortBuf[j + 1] = key;
            }
            return (count & 1) == 1
                ? _sortBuf[count / 2]
                : (_sortBuf[count / 2 - 1] + _sortBuf[count / 2]) * 0.5f;
        }

        // Chuẩn hóa góc về (-180, 180]; C# % giữ dấu của số bị chia nên cần +360 để tránh âm
        private static float NormalizeAngle(float angle)
        {
            angle = ((angle % 360f) + 360f) % 360f; // [0, 360)
            if (angle > 180f) angle -= 360f;          // (-180, 180]
            return angle;
        }
    }
}
