using System;
using System.Collections.Generic;
using ARLaserTag.AR;
using ARLaserTag.Core;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    // ---------------------------------------------------------------------------
    // FakeArenaAnchor
    // ---------------------------------------------------------------------------

    /// <summary>Anchor giả: vị trí và trạng thái theo dõi có thể thay đổi từ bên ngoài.</summary>
    internal sealed class FakeArenaAnchor : IArenaAnchor
    {
        public Pose WorldPose { get; set; }
        public bool IsTracking { get; set; } = true;
        public int RemoveCallCount { get; private set; }

        public void Remove() => RemoveCallCount++;
    }

    // ---------------------------------------------------------------------------
    // FakeSyncAnchorFactory – gọi callback ngay trong Create()
    // ---------------------------------------------------------------------------

    /// <summary>Factory anchor đồng bộ: callback được gọi ngay, trả về anchor đã cho.</summary>
    internal sealed class FakeSyncAnchorFactory : IArenaAnchorFactory
    {
        public FakeArenaAnchor Anchor { get; } = new FakeArenaAnchor();
        public int CreateCallCount { get; private set; }
        public Pose LastCreatedPose { get; private set; }

        public void Create(Pose worldPose, Action<IArenaAnchor> onCompleted)
        {
            CreateCallCount++;
            LastCreatedPose = worldPose;
            onCompleted(Anchor);
        }
    }

    // ---------------------------------------------------------------------------
    // FakeLateAnchorFactory – callback hoãn lại, kích hoạt thủ công
    // ---------------------------------------------------------------------------

    /// <summary>Factory anchor bất đồng bộ: callback được lưu lại và phát sau.</summary>
    internal sealed class FakeLateAnchorFactory : IArenaAnchorFactory
    {
        public FakeArenaAnchor Anchor { get; } = new FakeArenaAnchor();
        public Action<IArenaAnchor> PendingCallback { get; private set; }
        public bool HasPending => PendingCallback != null;
        public int CreateCallCount { get; private set; }

        public void Create(Pose worldPose, Action<IArenaAnchor> onCompleted)
        {
            CreateCallCount++;
            PendingCallback = onCompleted;
        }

        /// <summary>Phát callback với anchor thành công.</summary>
        public void Complete()
        {
            var cb = PendingCallback;
            PendingCallback = null;
            cb?.Invoke(Anchor);
        }

        /// <summary>Phát callback với null (tạo anchor thất bại).</summary>
        public void Fail()
        {
            var cb = PendingCallback;
            PendingCallback = null;
            cb?.Invoke(null);
        }
    }

    // ---------------------------------------------------------------------------
    // FakeNullAnchorFactory – callback luôn trả null
    // ---------------------------------------------------------------------------

    /// <summary>Factory anchor luôn thất bại: callback nhận null.</summary>
    internal sealed class FakeNullAnchorFactory : IArenaAnchorFactory
    {
        public int CreateCallCount { get; private set; }

        public void Create(Pose worldPose, Action<IArenaAnchor> onCompleted)
        {
            CreateCallCount++;
            onCompleted(null);
        }
    }

    // ---------------------------------------------------------------------------
    // FakeMarkerTracker
    // ---------------------------------------------------------------------------

    /// <summary>Tracker marker giả: kiểm soát marker nào đang hiện và ở đâu.</summary>
    internal sealed class FakeMarkerTracker : IMarkerTracker
    {
        private readonly Dictionary<string, (bool visible, Pose pose)> _state =
            new Dictionary<string, (bool, Pose)>();

        public bool DetectionStarted { get; private set; }

        public void StartDetection() => DetectionStarted = true;
        public void StopDetection() => DetectionStarted = false;

        /// <summary>Đặt marker tại vị trí cho sẵn và đánh dấu là đang thấy.</summary>
        public void SetMarker(string name, Pose pose) => _state[name] = (true, pose);

        /// <summary>Ẩn marker: TryGetMarkerPose trả về false.</summary>
        public void HideMarker(string name) => _state[name] = (false, default);

        public bool TryGetMarkerPose(string name, out Pose worldPose)
        {
            if (_state.TryGetValue(name, out var v) && v.visible)
            {
                worldPose = v.pose;
                return true;
            }

            worldPose = default;
            return false;
        }
    }

    // ---------------------------------------------------------------------------
    // FakeFloor
    // ---------------------------------------------------------------------------

    /// <summary>Sàn giả rộng vô hạn ở một độ cao; <c>Height = null</c> là chưa phát hiện sàn.</summary>
    internal sealed class FakeFloor : IFloorProbe
    {
        public float? Height { get; set; } = 0f;

        public bool TryGetFloor(Ray view, float minDropMeters, out Vector3 worldPoint)
        {
            worldPoint = default;
            if (!Height.HasValue || view.direction.y >= 0f) return false;
            float drop = view.origin.y - Height.Value;
            if (drop < minDropMeters) return false;
            worldPoint = view.origin + view.direction * (drop / -view.direction.y);
            return true;
        }
    }

    // ---------------------------------------------------------------------------
    // FakeTrackingMonitor
    // ---------------------------------------------------------------------------

    /// <summary>Monitor theo dõi giả: có thể đổi chất lượng bằng tay.</summary>
    internal sealed class FakeTrackingMonitor : ITrackingMonitor
    {
        public TrackingStatus Status { get; private set; } = TrackingStatus.Good;

        public event Action<TrackingStatus> StatusChanged;

        /// <summary>Thay đổi trạng thái và phát sự kiện.</summary>
        public void Set(TrackingStatus status)
        {
            Status = status;
            StatusChanged?.Invoke(status);
        }
    }

    // ---------------------------------------------------------------------------
    // CalibrationSettingsFactory – tạo ScriptableObject với giá trị kiểm tra
    // ---------------------------------------------------------------------------

    /// <summary>Trợ giúp tạo CalibrationSettings cho EditMode test.</summary>
    internal static class CalibrationSettingsFactory
    {
        /// <summary>
        /// Tạo CalibrationSettings với ngưỡng lỏng lẻo phù hợp cho phần lớn test.
        /// Gọi Object.DestroyImmediate trên kết quả trong TearDown.
        /// </summary>
        public static CalibrationSettings Make(
            int targetSampleCount = 3,
            int minUsedSampleCount = 2,
            float sampleIntervalSeconds = 0.1f,
            float minDistanceMeters = 0.3f,
            float maxDistanceMeters = 2.0f,
            float maxViewAngleDegrees = 60f,
            float outlierDistanceMeters = 2.0f,
            float outlierYawDegrees = 90f,
            float maxPositionSpreadMeters = 2.0f,
            float maxYawSpreadDegrees = 90f,
            float searchTimeoutSeconds = 1.0f,
            float markerLostConfirmSeconds = 0.3f,
            float anchorLostConfirmSeconds = 0.3f,
            float recoveryTimeoutSeconds = 1.0f,
            float maxCheckErrorMeters = 0.1f)
        {
            var s = UnityEngine.ScriptableObject.CreateInstance<CalibrationSettings>();
            var so = new SerializedObject(s);
            so.FindProperty("_targetSampleCount").intValue = targetSampleCount;
            so.FindProperty("_minUsedSampleCount").intValue = minUsedSampleCount;
            so.FindProperty("_sampleIntervalSeconds").floatValue = sampleIntervalSeconds;
            so.FindProperty("_minDistanceMeters").floatValue = minDistanceMeters;
            so.FindProperty("_maxDistanceMeters").floatValue = maxDistanceMeters;
            so.FindProperty("_maxViewAngleDegrees").floatValue = maxViewAngleDegrees;
            so.FindProperty("_outlierDistanceMeters").floatValue = outlierDistanceMeters;
            so.FindProperty("_outlierYawDegrees").floatValue = outlierYawDegrees;
            so.FindProperty("_maxPositionSpreadMeters").floatValue = maxPositionSpreadMeters;
            so.FindProperty("_maxYawSpreadDegrees").floatValue = maxYawSpreadDegrees;
            so.FindProperty("_searchTimeoutSeconds").floatValue = searchTimeoutSeconds;
            so.FindProperty("_markerLostConfirmSeconds").floatValue = markerLostConfirmSeconds;
            so.FindProperty("_anchorLostConfirmSeconds").floatValue = anchorLostConfirmSeconds;
            so.FindProperty("_recoveryTimeoutSeconds").floatValue = recoveryTimeoutSeconds;
            so.FindProperty("_maxCheckErrorMeters").floatValue = maxCheckErrorMeters;
            so.ApplyModifiedPropertiesWithoutUndo();
            return s;
        }
    }
}
