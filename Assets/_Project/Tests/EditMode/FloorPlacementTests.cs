using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Đặt sân trên sàn không cần marker, và chỉ bật nhận diện ảnh khi thật sự cần.</summary>
    [TestFixture]
    public class FloorPlacementTests
    {
        private const float k_Tick = 0.1f;
        private const float k_FloorY = -1.4f;

        private CalibrationSettings _settings;
        private FakeMarkerTracker _markers;
        private FakeSyncAnchorFactory _anchors;
        private FakeTrackingMonitor _tracking;
        private ArenaCoordinateSystem _arena;
        private FakeFloor _floor;
        private Pose _camera;
        private ArenaCalibration _calibration;

        [SetUp]
        public void SetUp()
        {
            _settings = CalibrationSettingsFactory.Make();
            _markers = new FakeMarkerTracker();
            _anchors = new FakeSyncAnchorFactory();
            _tracking = new FakeTrackingMonitor();
            _arena = new ArenaCoordinateSystem();
            _floor = new FakeFloor { Height = k_FloorY };
            _camera = new Pose(new Vector3(2f, 0f, 3f), Quaternion.Euler(45f, 90f, 0f));
            Build(_anchors);
        }

        [TearDown]
        public void TearDown()
        {
            _calibration.Dispose();
            Object.DestroyImmediate(_settings);
        }

        private void Build(IArenaAnchorFactory anchors)
        {
            _calibration?.Dispose();
            _calibration = new ArenaCalibration(
                _settings, _markers, anchors, _tracking, _arena, () => _camera, _floor);
        }

        private void CalibrateWithMarker()
        {
            _markers.SetMarker(_settings.OriginMarkerName, new Pose(_camera.position + Vector3.down, Quaternion.identity));
            Assert.IsTrue(_calibration.StartCalibration());
            for (int i = 0; i < 10; i++) _calibration.Tick(k_Tick);
            Assert.AreEqual(CalibrationPhase.Calibrated, _calibration.Phase);
        }

        [TestCase(10f)]
        [TestCase(45f)]
        [TestCase(89.9f)]
        [TestCase(90f)]
        [TestCase(110f)]
        public void Place_PutsPlayerJustInsideNearEdge_FacingTheSameWay(float pitch)
        {
            _camera.rotation = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(pitch, 0f, 0f);
            Assert.IsTrue(_calibration.PlaceOnFloor());

            Assert.AreEqual(CalibrationPhase.Calibrated, _calibration.Phase);
            Assert.IsFalse(_calibration.OriginFromMarker);
            Assert.IsNull(_calibration.Quality, "không lấy mẫu thì không có số đo để khoe");
            Assert.IsTrue(_arena.IsReliable);

            Pose origin = _anchors.LastCreatedPose;
            Assert.Less(Vector3.Distance(new Vector3(2f - _settings.FloorStandoffMeters, k_FloorY, 3f), origin.position), 1e-3f);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), origin.rotation), 0.1f);
        }

        [Test]
        public void Place_NeedsFloorAndTracking()
        {
            _floor.Height = null;
            Assert.IsFalse(_calibration.PlaceOnFloor(), "chưa thấy sàn");
            _floor.Height = -_settings.MinFloorDropMeters + 0.05f;
            Assert.IsFalse(_calibration.PlaceOnFloor(), "mặt bàn");
            _floor.Height = k_FloorY;
            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            Assert.IsFalse(_calibration.PlaceOnFloor(), "mất theo dõi");
            Assert.AreEqual(CalibrationPhase.NotStarted, _calibration.Phase);
            Assert.AreEqual(0, _anchors.CreateCallCount);
        }

        [TestCase(0f)]
        [TestCase(-60f)]
        [TestCase(80f)]
        public void PlaceAroundPlayer_WorksWithoutSeeingTheFloor(float pitch)
        {
            _floor.Height = null;
            _camera.rotation = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(pitch, 0f, 0f);
            Assert.IsTrue(_calibration.PlaceAroundPlayer());

            Assert.AreEqual(CalibrationPhase.Calibrated, _calibration.Phase);
            Assert.IsFalse(_calibration.OriginFromMarker);
            Pose origin = _anchors.LastCreatedPose;
            var expected = new Vector3(2f - _settings.FloorStandoffMeters, -_settings.AssumedFloorDropMeters, 3f);
            Assert.Less(Vector3.Distance(expected, origin.position), 1e-3f);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), origin.rotation), 0.1f);
        }

        [Test]
        public void PlaceAroundPlayer_UsesTheRealFloor_AndNeedsTracking()
        {
            _floor.Height = -1.1f;
            _camera.rotation = Quaternion.identity; // nhìn ngang, sàn ở ngay dưới chân
            Assert.IsTrue(_calibration.PlaceAroundPlayer());
            Assert.AreEqual(-1.1f, _anchors.LastCreatedPose.position.y, 1e-3f);

            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            Assert.IsFalse(_calibration.PlaceAroundPlayer());
            Assert.AreEqual(1, _anchors.CreateCallCount);
        }

        [Test]
        public void AutoPlacer_WaitsForAnchor_AndDoesNotHammerAfterFailure()
        {
            var late = new FakeLateAnchorFactory();
            Build(late);
            var placer = new AutoArenaPlacer(_calibration, 1f);
            placer.Begin();
            Assert.IsFalse(placer.Tick(k_Tick), "đang chờ anchor");
            Assert.IsFalse(placer.Tick(k_Tick));
            late.Fail();
            Assert.IsFalse(placer.Tick(k_Tick));
            Assert.AreEqual(CalibrationPhase.Failed, _calibration.Phase, "chưa tới lúc thử lại");

            for (int i = 0; i < 12; i++) Assert.IsFalse(placer.Tick(k_Tick));
            Assert.AreEqual(CalibrationPhase.Sampling, _calibration.Phase, "đã thử lại");
            late.Complete();
            Assert.IsTrue(placer.Tick(k_Tick));
        }

        [Test]
        public void AutoPlacer_ReplacesAnOldOrigin()
        {
            CalibrateWithMarker();
            var placer = new AutoArenaPlacer(_calibration, 1f);
            placer.Begin();
            Assert.IsTrue(placer.Tick(k_Tick));
            Assert.IsFalse(_calibration.OriginFromMarker, "không được dùng lại sân cũ");
        }

        [Test]
        public void FloorInView_RaisesChangedOnlyWhenItChanges()
        {
            int changes = 0;
            _calibration.Changed += () => changes++;
            _calibration.Tick(k_Tick);
            _calibration.Tick(k_Tick);
            Assert.IsTrue(_calibration.FloorInView);
            Assert.AreEqual(1, changes);

            _camera.rotation = Quaternion.identity; // nhìn ngang
            _calibration.Tick(k_Tick);
            Assert.IsFalse(_calibration.FloorInView);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void Place_WhileSearchingMarker_StopsSearching()
        {
            _calibration.StartCalibration();
            Assert.IsTrue(_markers.DetectionStarted);
            Assert.IsTrue(_calibration.PlaceOnFloor());
            Assert.IsFalse(_markers.DetectionStarted);
            Assert.AreEqual(CalibrationPhase.Calibrated, _calibration.Phase);
        }

        [Test]
        public void Place_WaitsForLateAnchor_AndReportsFailure()
        {
            var late = new FakeLateAnchorFactory();
            Build(late);
            Assert.IsTrue(_calibration.PlaceOnFloor());
            _calibration.Tick(k_Tick);
            Assert.AreEqual(CalibrationPhase.Sampling, _calibration.Phase);
            Assert.IsFalse(_calibration.PlaceOnFloor(), "đang chờ anchor");
            Assert.IsFalse(_markers.DetectionStarted);

            late.Fail();
            Assert.AreEqual(CalibrationPhase.Failed, _calibration.Phase);
            Assert.AreEqual(CalibrationFailureReason.AnchorCreationFailed, _calibration.FailureReason);
            Assert.IsTrue(_calibration.PlaceOnFloor(), "thử lại được ngay");
            late.Complete();
            Assert.AreEqual(CalibrationPhase.Calibrated, _calibration.Phase);
        }

        [Test]
        public void FloorOrigin_HasNoMarkerChecksOrReminder()
        {
            _calibration.PlaceOnFloor();
            Assert.IsFalse(_calibration.StartMarkerCheck(5f));
            Assert.IsFalse(_calibration.StartDriftCheck());

            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            _calibration.Tick(k_Tick);
            Assert.AreEqual(CalibrationPhase.Suspended, _calibration.Phase);
            _tracking.Set(TrackingStatus.Good);
            _calibration.Tick(k_Tick);
            Assert.AreEqual(CalibrationPhase.Calibrated, _calibration.Phase);
            Assert.IsFalse(_calibration.VerificationSuggested);
        }

        [Test]
        public void SwitchingBetweenMarkerAndFloor_ReplacesTheOrigin()
        {
            CalibrateWithMarker();
            Assert.IsTrue(_calibration.OriginFromMarker);
            Assert.IsNotNull(_calibration.Quality);

            Assert.IsTrue(_calibration.PlaceOnFloor());
            Assert.IsFalse(_calibration.OriginFromMarker);
            Assert.IsNull(_calibration.Quality);

            CalibrateWithMarker();
            Assert.IsTrue(_calibration.OriginFromMarker);
        }

        [Test]
        public void MarkerDetection_RunsOnlyWhileItIsNeeded()
        {
            CalibrateWithMarker();
            Assert.IsFalse(_markers.DetectionStarted, "căn chỉnh xong");
            Assert.IsTrue(_calibration.StartDriftCheck());
            Assert.IsTrue(_markers.DetectionStarted, "đang đo độ trôi");
            for (int i = 0; i < 10; i++) _calibration.Tick(k_Tick);
            Assert.IsTrue(_calibration.LastDrift.HasValue);
            Assert.IsFalse(_markers.DetectionStarted, "đo xong");

            _calibration.StartCalibration();
            _calibration.Dispose();
            Assert.IsFalse(_markers.DetectionStarted, "đã hủy");
        }
    }
}
