using UnityEngine;

namespace ARLaserTag.Core
{
    /// <summary>
    /// Sai số thật tại marker B: so vị trí máy đo được với vị trí đo bằng thước.
    /// Marker B phải nằm trên một trục của marker A (trước, sau, trái hoặc phải) và cùng chiều với A.
    /// </summary>
    public readonly struct MarkerCheckResult
    {
        MarkerCheckResult(
            Vector3 measured, Vector3 expected, float tapeDistance, float distanceError,
            float lateralError, float yawError, float directionError, CalibrationQuality quality)
        {
            MeasuredPosition = measured;
            ExpectedPosition = expected;
            TapeDistanceMeters = tapeDistance;
            DistanceErrorMeters = distanceError;
            LateralErrorMeters = lateralError;
            YawErrorDegrees = yawError;
            DirectionErrorDegrees = directionError;
            Quality = quality;
        }

        /// <summary>Vị trí marker B trong tọa độ sân, theo máy đo.</summary>
        public Vector3 MeasuredPosition { get; }

        /// <summary>Vị trí marker B trong tọa độ sân, theo thước.</summary>
        public Vector3 ExpectedPosition { get; }

        public float TapeDistanceMeters { get; }

        /// <summary>Khoảng cách ba chiều giữa vị trí máy đo và vị trí theo thước.</summary>
        public float PositionErrorMeters => Vector3.Distance(MeasuredPosition, ExpectedPosition);

        /// <summary>Lệch dọc theo hướng A → B; dương là máy đo xa hơn thước.</summary>
        public float DistanceErrorMeters { get; }

        /// <summary>Lệch ngang so với hướng A → B; dương là lệch về bên phải.</summary>
        public float LateralErrorMeters { get; }

        /// <summary>Lệch độ cao; dương là máy đo cao hơn gốc sân.</summary>
        public float HeightErrorMeters => MeasuredPosition.y - ExpectedPosition.y;

        /// <summary>Góc xoay ngang của marker B trong sân; đúng ra phải bằng 0.</summary>
        public float YawErrorDegrees { get; }

        /// <summary>Góc giữa hướng A → B máy đo được và hướng thật; dương là lệch về bên phải.</summary>
        public float DirectionErrorDegrees { get; }

        /// <summary>Độ dao động của các mẫu marker B trong lần đo này.</summary>
        public CalibrationQuality Quality { get; }

        public bool IsWithin(float maxErrorMeters) => PositionErrorMeters <= maxErrorMeters;

        /// <param name="arenaPosition">Vị trí marker B trong tọa độ sân.</param>
        /// <param name="arenaYawDegrees">Góc xoay ngang của marker B trong tọa độ sân.</param>
        /// <param name="tapeDistanceMeters">Khoảng cách A–B đo bằng thước.</param>
        public static MarkerCheckResult Compute(
            Vector3 arenaPosition, float arenaYawDegrees, float tapeDistanceMeters, CalibrationQuality quality)
        {
            // Người đo không phải khai báo hướng: chọn trục sân gần với vị trí đo được nhất.
            Vector3 axis = Mathf.Abs(arenaPosition.z) >= Mathf.Abs(arenaPosition.x)
                ? new Vector3(0f, 0f, arenaPosition.z >= 0f ? 1f : -1f)
                : new Vector3(arenaPosition.x >= 0f ? 1f : -1f, 0f, 0f);
            Vector3 right = new(axis.z, 0f, -axis.x);

            float along = Vector3.Dot(arenaPosition, axis);
            float lateral = Vector3.Dot(arenaPosition, right);

            return new MarkerCheckResult(
                arenaPosition,
                axis * tapeDistanceMeters,
                tapeDistanceMeters,
                along - tapeDistanceMeters,
                lateral,
                Mathf.DeltaAngle(0f, arenaYawDegrees),
                Mathf.Atan2(lateral, along) * Mathf.Rad2Deg,
                quality);
        }
    }
}
