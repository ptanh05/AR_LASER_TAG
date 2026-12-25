using UnityEngine;

namespace ARLaserTag.Core
{
    /// <summary>
    /// Độ trôi của gốc sân: marker A không di chuyển, nên vị trí máy đo được lúc này
    /// trong tọa độ sân chính là phần gốc sân đã lệch.
    /// </summary>
    public readonly struct DriftResult
    {
        public DriftResult(
            Vector3 offset, float yawDegrees, float secondsSinceCalibration, CalibrationQuality quality)
        {
            Offset = offset;
            YawDegrees = Mathf.DeltaAngle(0f, yawDegrees);
            SecondsSinceCalibration = secondsSinceCalibration;
            Quality = quality;
        }

        /// <summary>Vị trí marker A trong tọa độ sân (mét); đúng ra phải bằng 0.</summary>
        public Vector3 Offset { get; }

        public float DistanceMeters => Offset.magnitude;

        /// <summary>Góc xoay ngang của marker A trong sân; đúng ra phải bằng 0.</summary>
        public float YawDegrees { get; }

        public float SecondsSinceCalibration { get; }

        /// <summary>Độ dao động của các mẫu trong lần đo này.</summary>
        public CalibrationQuality Quality { get; }

        public bool IsWithin(float maxDriftMeters) => DistanceMeters <= maxDriftMeters;
    }
}
