using UnityEngine;

namespace ARLaserTag.AR
{
    /// <summary>Mọi ngưỡng dùng khi căn chỉnh sân và đo marker B.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Calibration Settings", fileName = "CalibrationSettings")]
    public sealed class CalibrationSettings : ScriptableObject
    {
        [Header("Marker (tên trong thư viện ảnh)")]
        [SerializeField] private string _originMarkerName = "ArenaMarker_A";
        [SerializeField] private string _checkMarkerName = "ArenaMarker_B";

        [Header("Lấy mẫu")]
        [SerializeField, Min(1)] private int _targetSampleCount = 30;
        [SerializeField, Min(1)] private int _minUsedSampleCount = 15;
        [SerializeField, Min(0f)] private float _sampleIntervalSeconds = 0.1f;

        [Header("Điều kiện nhìn marker")]
        [SerializeField, Min(0f)] private float _minDistanceMeters = 0.25f;
        [SerializeField, Min(0f)] private float _maxDistanceMeters = 1.5f;
        [SerializeField, Range(0f, 89f)] private float _maxViewAngleDegrees = 45f;

        [Header("Lọc mẫu lệch")]
        [SerializeField, Min(0f)] private float _outlierDistanceMeters = 0.03f;
        [SerializeField, Min(0f)] private float _outlierYawDegrees = 5f;
        [SerializeField, Min(0f)] private float _maxPositionSpreadMeters = 0.02f;
        [SerializeField, Min(0f)] private float _maxYawSpreadDegrees = 1.5f;

        [Header("Thời gian chờ (giây)")]
        [SerializeField, Min(0f)] private float _searchTimeoutSeconds = 30f;
        [SerializeField, Min(0f)] private float _markerLostConfirmSeconds = 0.5f;
        [SerializeField, Min(0f)] private float _anchorLostConfirmSeconds = 0.5f;
        [SerializeField, Min(0f)] private float _recoveryTimeoutSeconds = 20f;

        [Header("Kiểm tra bằng marker B")]
        [SerializeField, Min(0f)] private float _maxCheckErrorMeters = 0.1f;
        [SerializeField, Min(0f)] private float _defaultTapeDistanceMeters = 5f;
        [SerializeField, Min(0f)] private float _minTapeDistanceMeters = 1f;
        [SerializeField, Min(0f)] private float _maxTapeDistanceMeters = 8f;
        [SerializeField, Min(0.01f)] private float _tapeDistanceStepMeters = 0.05f;

        [Header("Đặt sân trên sàn, không cần marker")]
        [SerializeField, Min(0f)] private float _minFloorDropMeters = 0.8f;
        [SerializeField, Min(0f)] private float _floorStandoffMeters = 0.75f;
        [SerializeField, Min(0f)] private float _assumedFloorDropMeters = 1.4f;
        [SerializeField, Min(0f)] private float _placeRetrySeconds = 1f;

        [Header("Đo độ trôi của gốc sân")]
        [SerializeField, Min(0f)] private float _maxDriftMeters = 0.1f;

        public string OriginMarkerName => _originMarkerName;
        public string CheckMarkerName => _checkMarkerName;

        public int TargetSampleCount => _targetSampleCount;
        public int MinUsedSampleCount => _minUsedSampleCount;
        public float SampleIntervalSeconds => _sampleIntervalSeconds;

        public float MinDistanceMeters => _minDistanceMeters;
        public float MaxDistanceMeters => _maxDistanceMeters;
        public float MaxViewAngleDegrees => _maxViewAngleDegrees;

        public float OutlierDistanceMeters => _outlierDistanceMeters;
        public float OutlierYawDegrees => _outlierYawDegrees;
        public float MaxPositionSpreadMeters => _maxPositionSpreadMeters;
        public float MaxYawSpreadDegrees => _maxYawSpreadDegrees;

        public float SearchTimeoutSeconds => _searchTimeoutSeconds;

        /// <summary>Marker không dùng được liên tục chừng này thì bỏ các mẫu và tìm lại.</summary>
        public float MarkerLostConfirmSeconds => _markerLostConfirmSeconds;

        /// <summary>Anchor mất theo dõi liên tục chừng này thì coi tọa độ sân không còn đáng tin.</summary>
        public float AnchorLostConfirmSeconds => _anchorLostConfirmSeconds;
        public float RecoveryTimeoutSeconds => _recoveryTimeoutSeconds;

        public float MaxCheckErrorMeters => _maxCheckErrorMeters;
        public float DefaultTapeDistanceMeters => _defaultTapeDistanceMeters;
        public float MinTapeDistanceMeters => _minTapeDistanceMeters;
        public float MaxTapeDistanceMeters => _maxTapeDistanceMeters;
        public float TapeDistanceStepMeters => _tapeDistanceStepMeters;

        /// <summary>Mặt phẳng phải thấp hơn camera chừng này mới coi là sàn, để không nhận nhầm mặt bàn.</summary>
        public float MinFloorDropMeters => _minFloorDropMeters;

        /// <summary>Mép gần của sân nằm sau lưng người chơi chừng này, để vừa đặt xong không bị báo sát biên.</summary>
        public float FloorStandoffMeters => _floorStandoffMeters;

        /// <summary>Độ cao cầm máy khi đứng, dùng để đoán mặt sàn lúc máy chưa nhìn thấy sàn.</summary>
        public float AssumedFloorDropMeters => _assumedFloorDropMeters;

        /// <summary>Tự đặt sân bị hỏng thì chờ chừng này rồi thử lại.</summary>
        public float PlaceRetrySeconds => _placeRetrySeconds;

        /// <summary>Gốc sân trôi quá mức này thì cần căn chỉnh lại.</summary>
        public float MaxDriftMeters => _maxDriftMeters;
    }
}
