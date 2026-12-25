using System;
using System.Collections.Generic;
using ARLaserTag.AR;
using ARLaserTag.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra ArenaCalibration đầu cuối bằng fakes: số lần tick chính xác, khoảng hở ngắn/dài,
    /// mọi ViewIssue, noisy/null-anchor/anchor muộn, tracking lost/recovery/timeout,
    /// mất anchor có confirm, kiểm tra marker B, dịch chuyển thế giới, VerificationSuggested,
    /// Changed tối đa một lần mỗi tick, tái nhập, Dispose không phát sự kiện.
    /// </summary>
    [TestFixture]
    public class ArenaCalibrationLogicTests
    {
        const float k_Eps = 1e-4f;
        const float k_DeltaTime = 0.1f; // = sampleIntervalSeconds mặc định trong fixture

        CalibrationSettings _settings;
        FakeMarkerTracker _tracker;
        FakeSyncAnchorFactory _syncFactory;
        FakeTrackingMonitor _tracking;
        ArenaCoordinateSystem _arena;

        // Camera có thể thay đổi từng test
        Vector3 _cameraPos;

        ArenaCalibration _calibration;
        IArenaCalibrationService _service;

        // Pose marker A mặc định: nằm ở gốc sân, mặt ngửa lên
        // Camera tại (0, 1, 0): distance=1m, angle=0° – usable
        static readonly Pose k_MarkerAPose = new Pose(Vector3.zero, Quaternion.identity);

        // Pose marker B mặc định: 5m phía trước, camera tại (0, 1, 4)
        // Camera tại (0, 1, 4): distance=sqrt(2)≈1.41m, angle=45° – usable
        static readonly Pose k_MarkerBPose = new Pose(new Vector3(0f, 0f, 5f), Quaternion.identity);

        [SetUp]
        public void SetUp()
        {
            _settings = CalibrationSettingsFactory.Make(
                targetSampleCount: 3,
                minUsedSampleCount: 2,
                sampleIntervalSeconds: k_DeltaTime,
                minDistanceMeters: 0.3f,
                maxDistanceMeters: 2.0f,
                maxViewAngleDegrees: 60f,
                outlierDistanceMeters: 2.0f,
                outlierYawDegrees: 90f,
                maxPositionSpreadMeters: 2.0f,
                maxYawSpreadDegrees: 90f,
                searchTimeoutSeconds: 1.0f,
                markerLostConfirmSeconds: 0.3f,
                anchorLostConfirmSeconds: 0.3f,
                recoveryTimeoutSeconds: 1.0f,
                maxCheckErrorMeters: 0.1f);

            _tracker = new FakeMarkerTracker();
            _syncFactory = new FakeSyncAnchorFactory();
            _tracking = new FakeTrackingMonitor();
            _arena = new ArenaCoordinateSystem();
            _cameraPos = new Vector3(0f, 1f, 0f);

            RebuildCalibration(_syncFactory);
        }

        [TearDown]
        public void TearDown()
        {
            _calibration?.Dispose();
            if (_settings != null)
                Object.DestroyImmediate(_settings);
        }

        void RebuildCalibration(IArenaAnchorFactory factory)
        {
            _calibration?.Dispose();
            _calibration = new ArenaCalibration(
                _settings, _tracker, factory, _tracking, _arena,
                () => new Pose(_cameraPos, Quaternion.identity));
            _service = _calibration;
        }

        // ---------------------------------------------------------------------------
        // Tham số ctor null
        // ---------------------------------------------------------------------------

        [Test]
        public void Ctor_NullSettings_Throws()
        {
            var ex = Assert.Throws<ArgumentNullException>(() =>
                new ArenaCalibration(null, _tracker, _syncFactory, _tracking, _arena,
                    () => new Pose(_cameraPos, Quaternion.identity)));
            Assert.That(ex.ParamName, Does.Contain("settings").IgnoreCase,
                "Tham số null phải là settings");
        }

        [Test]
        public void Ctor_NullMarkers_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new ArenaCalibration(_settings, null, _syncFactory, _tracking, _arena,
                    () => new Pose(_cameraPos, Quaternion.identity)));
        }

        [Test]
        public void Ctor_NullAnchors_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new ArenaCalibration(_settings, _tracker, null, _tracking, _arena,
                    () => new Pose(_cameraPos, Quaternion.identity)));
        }

        [Test]
        public void Ctor_NullTracking_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new ArenaCalibration(_settings, _tracker, _syncFactory, null, _arena,
                    () => new Pose(_cameraPos, Quaternion.identity)));
        }

        [Test]
        public void Ctor_NullArena_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new ArenaCalibration(_settings, _tracker, _syncFactory, _tracking, null,
                    () => new Pose(_cameraPos, Quaternion.identity)));
        }

        [Test]
        public void Ctor_NullCameraFunc_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new ArenaCalibration(_settings, _tracker, _syncFactory, _tracking, _arena, null));
        }

        // ---------------------------------------------------------------------------
        // StartCalibration – giai đoạn hợp lệ
        // ---------------------------------------------------------------------------

        [Test]
        public void StartCalibration_FromNotStarted_ReturnsTrue_SearchingMarker()
        {
            bool ok = _calibration.StartCalibration();
            Assert.IsTrue(ok, "StartCalibration từ NotStarted phải trả true");
            Assert.AreEqual(CalibrationPhase.SearchingMarker, _service.Phase);
        }

        [Test]
        public void StartCalibration_ClearsArena()
        {
            // Giả lập arena có gốc sân
            _arena.SetOrigin(new FakeArenaAnchor());
            _calibration.StartCalibration();
            Assert.IsFalse(_arena.HasOrigin, "StartCalibration phải xóa gốc sân cũ");
        }

        [Test]
        public void StartCalibration_StartsDetection()
        {
            _calibration.StartCalibration();
            Assert.IsTrue(_tracker.DetectionStarted,
                "StartCalibration phải gọi StartDetection trên IMarkerTracker");
        }

        [Test]
        public void StartCalibration_FromSearchingMarker_ReturnsFalse()
        {
            _calibration.StartCalibration();
            bool ok = _calibration.StartCalibration();
            Assert.IsFalse(ok, "StartCalibration trong SearchingMarker phải trả false");
            Assert.AreEqual(CalibrationPhase.SearchingMarker, _service.Phase);
        }

        [Test]
        public void StartCalibration_FromSampling_ReturnsFalse()
        {
            _calibration.StartCalibration();
            SetupUsableMarkerA();
            _calibration.Tick(k_DeltaTime); // -> Sampling
            bool ok = _calibration.StartCalibration();
            Assert.IsFalse(ok, "StartCalibration trong Sampling phải trả false");
        }

        [Test]
        public void StartCalibration_FromSuspended_ReturnsFalse()
        {
            ReachCalibrated();
            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            _calibration.Tick(k_DeltaTime); // -> Suspended
            bool ok = _calibration.StartCalibration();
            Assert.IsFalse(ok, "StartCalibration trong Suspended phải trả false");
        }

        // ---------------------------------------------------------------------------
        // Luồng căn chỉnh đầy đủ với sync anchor
        // ---------------------------------------------------------------------------

        [Test]
        public void FullCalibration_SyncAnchor_ReachesCalibrated()
        {
            SetupUsableMarkerA();
            _calibration.StartCalibration();
            RunSamplingToCompletion();
            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase,
                "Căn chỉnh đầy đủ với anchor đồng bộ phải đạt Calibrated");
            Assert.IsNotNull(_service.Quality, "Quality phải không null sau khi căn chỉnh");
            Assert.IsTrue(_arena.HasOrigin, "Arena phải có gốc sân sau khi căn chỉnh");
            Assert.IsTrue(_arena.IsReliable, "IsReliable phải true ngay sau khi căn chỉnh");
        }

        // ---------------------------------------------------------------------------
        // Số lần tick chính xác: TargetSampleCount ticks
        // ---------------------------------------------------------------------------

        [Test]
        public void Sampling_ExactTickCount_TargetSampleCountTicksFinishSampling()
        {
            // Giả thuyết: 1 SearchingMarker tick (sample 1) + (N-1) Sampling tick = N tổng
            SetupUsableMarkerA();
            _calibration.StartCalibration();
            int n = _settings.TargetSampleCount;

            for (int i = 0; i < n - 1; i++)
                _calibration.Tick(k_DeltaTime);

            // Chưa phải Calibrated sau n-1 ticks
            Assert.AreNotEqual(CalibrationPhase.Calibrated, _service.Phase,
                $"Sau {n - 1} tick chưa phải Calibrated");

            _calibration.Tick(k_DeltaTime);
            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase,
                $"Sau đúng {n} tick (TargetSampleCount) phải Calibrated");
        }

        [Test]
        public void Sampling_SampleCountIncrements_EachTick()
        {
            SetupUsableMarkerA();
            _calibration.StartCalibration();
            _calibration.Tick(k_DeltaTime); // -> Sampling, sample 1
            Assert.AreEqual(1, _service.SampleCount, "Sau tick đầu: SampleCount=1");
            _calibration.Tick(k_DeltaTime);
            Assert.AreEqual(2, _service.SampleCount, "Sau tick 2: SampleCount=2");
        }

        // ---------------------------------------------------------------------------
        // Khoảng hở ngắn giữ mẫu
        // ---------------------------------------------------------------------------

        [Test]
        public void Sampling_ShortMarkerGap_KeepsSamples()
        {
            // TargetSampleCount=5 để có chỗ kiểm tra
            Object.DestroyImmediate(_settings);
            _settings = CalibrationSettingsFactory.Make(
                targetSampleCount: 5, minUsedSampleCount: 3, sampleIntervalSeconds: k_DeltaTime,
                markerLostConfirmSeconds: 0.3f);
            RebuildCalibration(_syncFactory);

            SetupUsableMarkerA();
            _calibration.StartCalibration();
            _calibration.Tick(k_DeltaTime); // sample 1
            _calibration.Tick(k_DeltaTime); // sample 2
            int countBefore = _service.SampleCount;
            Assert.AreEqual(2, countBefore);

            // Khoảng hở ngắn: 0.2s < 0.3s MarkerLostConfirmSeconds
            _tracker.HideMarker(_settings.OriginMarkerName);
            _calibration.Tick(0.2f);
            Assert.AreEqual(CalibrationPhase.Sampling, _service.Phase,
                "Khoảng hở 0.2s < 0.3s: vẫn Sampling");
            Assert.AreEqual(countBefore, _service.SampleCount,
                "Khoảng hở ngắn không được xóa mẫu");

            // Thấy lại marker: tiếp tục lấy mẫu
            SetupUsableMarkerA();
            _calibration.Tick(k_DeltaTime);
            Assert.AreEqual(countBefore + 1, _service.SampleCount,
                "Sau khoảng hở ngắn, mẫu tiếp theo được thêm vào");
        }

        // ---------------------------------------------------------------------------
        // Khoảng hở dài xóa mẫu
        // ---------------------------------------------------------------------------

        [Test]
        public void Sampling_LongMarkerGap_DropsSamples_BackToSearchingMarker()
        {
            Object.DestroyImmediate(_settings);
            _settings = CalibrationSettingsFactory.Make(
                targetSampleCount: 5, minUsedSampleCount: 3, sampleIntervalSeconds: k_DeltaTime,
                markerLostConfirmSeconds: 0.3f);
            RebuildCalibration(_syncFactory);

            SetupUsableMarkerA();
            _calibration.StartCalibration();
            _calibration.Tick(k_DeltaTime); // sample 1
            _calibration.Tick(k_DeltaTime); // sample 2

            // Khoảng hở dài: 0.4s >= 0.3s MarkerLostConfirmSeconds
            _tracker.HideMarker(_settings.OriginMarkerName);
            _calibration.Tick(0.4f);
            Assert.AreEqual(CalibrationPhase.SearchingMarker, _service.Phase,
                "Khoảng hở 0.4s >= MarkerLostConfirmSeconds: phải quay về SearchingMarker");
            Assert.AreEqual(0, _service.SampleCount,
                "Khoảng hở dài phải xóa hết mẫu (SampleCount=0)");
        }

        // ---------------------------------------------------------------------------
        // Marker chập chờn: không được kẹt mãi ở bước tìm
        // ---------------------------------------------------------------------------

        [Test]
        public void Calibration_FlickeringMarker_FailsAfterSearchTimeout()
        {
            _calibration.StartCalibration();
            float elapsed = 0f;
            // Mỗi vòng: thấy marker 1 tick, mất 0.4s (>= MarkerLostConfirmSeconds 0.3s)
            for (int i = 0; i < 10 && _service.Phase != CalibrationPhase.Failed; i++)
            {
                SetupUsableMarkerA();
                _calibration.Tick(k_DeltaTime);
                _tracker.HideMarker(_settings.OriginMarkerName);
                for (int j = 0; j < 4; j++) _calibration.Tick(k_DeltaTime);
                elapsed += 5 * k_DeltaTime;
            }
            Assert.AreEqual(CalibrationPhase.Failed, _service.Phase, "Marker chập chờn mãi: phải Failed");
            Assert.AreEqual(CalibrationFailureReason.MarkerNotFound, _service.FailureReason);
            Assert.LessOrEqual(elapsed, _settings.SearchTimeoutSeconds + 5 * k_DeltaTime + k_Eps,
                "Phải báo hỏng trong vòng một chu kỳ sau khi hết giờ");
        }

        [Test]
        public void MarkerCheck_FlickeringMarker_FailsAfterSearchTimeout()
        {
            ReachCalibrated();
            _tracker.HideMarker(_settings.CheckMarkerName);
            _calibration.StartMarkerCheck(5f);
            for (int i = 0; i < 10 && _service.CheckPhase != MarkerCheckPhase.Idle; i++)
            {
                SetupUsableMarkerBAndCamera();
                _calibration.Tick(k_DeltaTime);
                _tracker.HideMarker(_settings.CheckMarkerName);
                for (int j = 0; j < 4; j++) _calibration.Tick(k_DeltaTime);
            }
            Assert.AreEqual(MarkerCheckPhase.Idle, _service.CheckPhase, "Marker B chập chờn mãi: phải dừng kiểm tra");
            Assert.AreEqual(CalibrationFailureReason.MarkerNotFound, _service.CheckFailureReason);
            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase, "Gốc sân không bị ảnh hưởng");
        }

        [Test]
        public void SingleSampleSettings_CalibrateAndCheck_DoNotOverflowFilter()
        {
            Object.DestroyImmediate(_settings);
            _settings = CalibrationSettingsFactory.Make(
                targetSampleCount: 1, minUsedSampleCount: 1, sampleIntervalSeconds: 0f);
            RebuildCalibration(_syncFactory);

            ReachCalibrated();
            SetupUsableMarkerBAndCamera();
            _calibration.StartMarkerCheck(5f);
            RunCheckSamplingToCompletion();
            Assert.IsNotNull(_service.LastCheck, "Một mẫu là đủ: phải có kết quả đo marker B");
        }

        // ---------------------------------------------------------------------------
        // ViewIssue
        // ---------------------------------------------------------------------------

        [Test]
        public void ViewIssue_NotVisible_WhenTrackingNotGood()
        {
            _calibration.StartCalibration();
            SetupUsableMarkerA();
            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            _calibration.Tick(k_DeltaTime);
            Assert.AreEqual(MarkerViewIssue.NotVisible, _service.ViewIssue,
                "Tracking không Good: ViewIssue phải NotVisible");
        }

        [Test]
        public void ViewIssue_NotVisible_WhenMarkerNotSeen()
        {
            _calibration.StartCalibration();
            _tracker.HideMarker(_settings.OriginMarkerName);
            _calibration.Tick(k_DeltaTime);
            Assert.AreEqual(MarkerViewIssue.NotVisible, _service.ViewIssue,
                "Marker không thấy: ViewIssue phải NotVisible");
        }

        [Test]
        public void ViewIssue_TooFar_WhenCameraTooFar()
        {
            // Camera 3m: vượt maxDist=2m
            _cameraPos = new Vector3(0f, 3f, 0f);
            _calibration.StartCalibration();
            _tracker.SetMarker(_settings.OriginMarkerName, k_MarkerAPose);
            _calibration.Tick(k_DeltaTime);
            Assert.AreEqual(MarkerViewIssue.TooFar, _service.ViewIssue,
                "Camera quá xa (3m > maxDist=2m): ViewIssue phải TooFar");
        }

        [Test]
        public void ViewIssue_TooClose_WhenCameraTooClose()
        {
            // Camera 0.1m: nhỏ hơn minDist=0.3m
            _cameraPos = new Vector3(0f, 0.1f, 0f);
            _calibration.StartCalibration();
            _tracker.SetMarker(_settings.OriginMarkerName, k_MarkerAPose);
            _calibration.Tick(k_DeltaTime);
            Assert.AreEqual(MarkerViewIssue.TooClose, _service.ViewIssue,
                "Camera quá gần (0.1m < minDist=0.3m): ViewIssue phải TooClose");
        }

        [Test]
        public void ViewIssue_TooOblique_WhenAngleTooLarge()
        {
            // Camera sang ngang 1m: góc giữa markerUp=(0,1,0) và (1,0,0) = 90° > 60°
            _cameraPos = new Vector3(1f, 0f, 0f);
            _calibration.StartCalibration();
            _tracker.SetMarker(_settings.OriginMarkerName, k_MarkerAPose);
            _calibration.Tick(k_DeltaTime);
            Assert.AreEqual(MarkerViewIssue.TooOblique, _service.ViewIssue,
                "Góc nhìn quá xiên (90° > maxViewAngle=60°): ViewIssue phải TooOblique");
        }

        [Test]
        public void ViewIssue_None_WhenUsable()
        {
            SetupUsableMarkerA();
            _calibration.StartCalibration();
            _calibration.Tick(k_DeltaTime);
            Assert.AreEqual(MarkerViewIssue.None, _service.ViewIssue,
                "Marker usable: ViewIssue phải None");
        }

        [Test]
        public void ViewIssue_None_WhenNotSearchingOrSampling()
        {
            // Trong Calibrated: ViewIssue phải None dù marker không thấy
            ReachCalibrated();
            _tracker.HideMarker(_settings.OriginMarkerName);
            _calibration.Tick(k_DeltaTime);
            Assert.AreEqual(MarkerViewIssue.None, _service.ViewIssue,
                "Không tìm kiếm/lấy mẫu: ViewIssue phải None");
        }

        [Test]
        public void ViewIssue_TooFar_CheckedBeforeAngle()
        {
            // Distance quá xa VÀ góc quá xiên: TooFar phải được ưu tiên
            _cameraPos = new Vector3(3f, 0f, 0f); // TooFar VÀ góc=90°
            _calibration.StartCalibration();
            _tracker.SetMarker(_settings.OriginMarkerName, k_MarkerAPose);
            _calibration.Tick(k_DeltaTime);
            Assert.AreEqual(MarkerViewIssue.TooFar, _service.ViewIssue,
                "Khoảng cách được kiểm tra trước góc: TooFar phải được ưu tiên");
        }

        // ---------------------------------------------------------------------------
        // Marker nghiêng và dời chỗ không ảnh hưởng đến tọa độ sân
        // ---------------------------------------------------------------------------

        [Test]
        public void TiltedMarker_CalibratesWithUprightArena()
        {
            // Giấy bị vênh: xoay ngang 45° rồi nghiêng 20° quanh trục phải của chính marker.
            var tilted = new Pose(new Vector3(0.1f, 0f, 0.1f), Quaternion.Euler(20f, 45f, 0f));
            _tracker.SetMarker(_settings.OriginMarkerName, tilted);

            _calibration.StartCalibration();
            RunSamplingToCompletion();

            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase);
            Pose anchor = _syncFactory.LastCreatedPose;
            Assert.Less(Vector3.Distance(tilted.position, anchor.position), k_Eps);
            Assert.Less(Vector3.Angle(Vector3.up, anchor.rotation * Vector3.up), 0.01f,
                "Anchor của sân phải đứng thẳng dù marker nghiêng");
            Assert.AreEqual(45f, ArenaFrame.HorizontalYaw(anchor.rotation), 0.01f);
        }

        // ---------------------------------------------------------------------------
        // Ngưỡng mặc định: fixture chung dùng ngưỡng rất lỏng nên không kiểm được phần lọc
        // ---------------------------------------------------------------------------

        [Test]
        public void DefaultThresholds_OneFarSample_IsIgnored()
        {
            UseDefaultThresholds();
            _calibration.StartCalibration();

            // Một mẫu lệch 20 cm giữa các mẫu đúng: phải bị bỏ, không được kéo gốc sân đi.
            FeedOriginSamples(i => i == 10 ? new Vector3(0.2f, 0f, 0f) : Vector3.zero);

            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase);
            Assert.Less(_syncFactory.LastCreatedPose.position.magnitude, k_Eps);
            Assert.AreEqual(30, _service.Quality.Value.SampleCount);
            Assert.AreEqual(29, _service.Quality.Value.UsedSampleCount);
        }

        [Test]
        public void DefaultThresholds_SpreadWithinLimit_Calibrates()
        {
            UseDefaultThresholds();
            _calibration.StartCalibration();

            // Dao động ±1 cm quanh gốc: nhỏ hơn giới hạn 2 cm.
            FeedOriginSamples(i => new Vector3((i % 3 - 1) * 0.01f, 0f, 0f));

            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase);
            Assert.AreEqual(0.01f * Mathf.Sqrt(2f / 3f), _service.Quality.Value.PositionSpreadMeters, k_Eps);
        }

        [Test]
        public void DefaultThresholds_SpreadOverLimit_FailsWithSamplesTooNoisy()
        {
            UseDefaultThresholds();
            _calibration.StartCalibration();

            // Dao động ±2,8 cm: từng mẫu còn trong ngưỡng 3 cm nhưng độ dao động chung vượt 2 cm.
            FeedOriginSamples(i => new Vector3((i % 3 - 1) * 0.028f, 0f, 0f));

            Assert.AreEqual(CalibrationPhase.Failed, _service.Phase);
            Assert.AreEqual(CalibrationFailureReason.SamplesTooNoisy, _service.FailureReason);
            Assert.IsNull(_service.Quality);
        }

        void UseDefaultThresholds()
        {
            Object.DestroyImmediate(_settings);
            _settings = ScriptableObject.CreateInstance<CalibrationSettings>();
            RebuildCalibration(_syncFactory);
        }

        void FeedOriginSamples(Func<int, Vector3> positionOfSample)
        {
            for (int i = 0; i < _settings.TargetSampleCount; i++)
            {
                _tracker.SetMarker(_settings.OriginMarkerName, new Pose(positionOfSample(i), Quaternion.identity));
                _calibration.Tick(_settings.SampleIntervalSeconds);
            }
        }

        // ---------------------------------------------------------------------------
        // Mẫu nhiễu -> Failed
        // ---------------------------------------------------------------------------

        [Test]
        public void Sampling_NoisySamples_FailsWithSamplesTooNoisy()
        {
            // Dùng settings rất chặt: maxPositionSpread=0.001m
            Object.DestroyImmediate(_settings);
            _settings = CalibrationSettingsFactory.Make(
                targetSampleCount: 3, minUsedSampleCount: 2,
                sampleIntervalSeconds: k_DeltaTime,
                outlierDistanceMeters: 100f, // không lọc outlier
                maxPositionSpreadMeters: 0.001f); // rất chặt
            RebuildCalibration(_syncFactory);

            // Marker có vị trí thay đổi từng tick (mô phỏng nhiễu lớn)
            _calibration.StartCalibration();

            // Tick 1: marker ở (0,0,0) – SearchingMarker -> Sampling, sample 1
            _tracker.SetMarker(_settings.OriginMarkerName, new Pose(Vector3.zero, Quaternion.identity));
            _calibration.Tick(k_DeltaTime);

            // Tick 2: marker ở (0.5,0,0) – nhiễu 0.5m (camera=(0,1,0): dist≈1.1m, angle≈27°, usable)
            _tracker.SetMarker(_settings.OriginMarkerName, new Pose(new Vector3(0.5f, 0f, 0f), Quaternion.identity));
            _calibration.Tick(k_DeltaTime);

            // Tick 3: marker ở (1,0,0) – nhiễu 1m (camera=(0,1,0): dist≈1.4m, angle=45°, usable) -> TrySolve -> SamplesTooNoisy
            _tracker.SetMarker(_settings.OriginMarkerName, new Pose(new Vector3(1f, 0f, 0f), Quaternion.identity));
            _calibration.Tick(k_DeltaTime);

            Assert.AreEqual(CalibrationPhase.Failed, _service.Phase,
                "Mẫu quá nhiễu: phải Failed");
            Assert.AreEqual(CalibrationFailureReason.SamplesTooNoisy, _service.FailureReason,
                "Lý do phải là SamplesTooNoisy");
        }

        // ---------------------------------------------------------------------------
        // Null anchor -> Failed
        // ---------------------------------------------------------------------------

        [Test]
        public void AnchorCreation_NullResult_FailsWithAnchorCreationFailed()
        {
            RebuildCalibration(new FakeNullAnchorFactory());
            SetupUsableMarkerA();
            _calibration.StartCalibration();
            RunSamplingToCompletion();
            Assert.AreEqual(CalibrationPhase.Failed, _service.Phase,
                "Anchor tạo thất bại (null): phải Failed");
            Assert.AreEqual(CalibrationFailureReason.AnchorCreationFailed, _service.FailureReason,
                "Lý do phải là AnchorCreationFailed");
        }

        // ---------------------------------------------------------------------------
        // Anchor muộn
        // ---------------------------------------------------------------------------

        [Test]
        public void AnchorCreation_LateCallback_CalibratesCorrectly()
        {
            var lateFactory = new FakeLateAnchorFactory();
            RebuildCalibration(lateFactory);
            SetupUsableMarkerA();
            _calibration.StartCalibration();

            // Lấy đủ mẫu
            int n = _settings.TargetSampleCount;
            for (int i = 0; i < n; i++)
                _calibration.Tick(k_DeltaTime);

            // Vẫn Sampling (đang chờ anchor)
            Assert.AreEqual(CalibrationPhase.Sampling, _service.Phase,
                "Đang chờ anchor muộn: phải vẫn Sampling");
            Assert.IsTrue(lateFactory.HasPending, "Factory phải có callback đang chờ");

            // Phát anchor
            lateFactory.Complete();
            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase,
                "Sau khi nhận anchor muộn: phải Calibrated");
        }

        // ---------------------------------------------------------------------------
        // Anchor muộn sau Reset bị Remove
        // ---------------------------------------------------------------------------

        [Test]
        public void AnchorCreation_LateCallbackAfterReset_AnchorIsRemoved()
        {
            var lateFactory = new FakeLateAnchorFactory();
            RebuildCalibration(lateFactory);
            SetupUsableMarkerA();
            _calibration.StartCalibration();
            int n = _settings.TargetSampleCount;
            for (int i = 0; i < n; i++)
                _calibration.Tick(k_DeltaTime);

            Assert.IsTrue(lateFactory.HasPending);

            // Reset trong khi đang chờ anchor
            _calibration.Reset();
            Assert.AreEqual(CalibrationPhase.NotStarted, _service.Phase);

            // Phát anchor muộn sau Reset
            lateFactory.Complete();

            // Anchor phải bị Remove và phase không thay đổi
            Assert.AreEqual(1, lateFactory.Anchor.RemoveCallCount,
                "Anchor đến muộn sau Reset phải bị Remove");
            Assert.AreEqual(CalibrationPhase.NotStarted, _service.Phase,
                "Anchor muộn sau Reset không được thay đổi Phase");
            Assert.IsFalse(_arena.HasOrigin,
                "Anchor muộn sau Reset không được đặt gốc sân");
        }

        // ---------------------------------------------------------------------------
        // Tracking lost -> Suspended với IsReliable=false đúng lúc PhaseChanged
        // ---------------------------------------------------------------------------

        [Test]
        public void TrackingLost_TransitionsToSuspended_IsReliableFalseAtEvent()
        {
            ReachCalibrated();
            bool isReliableAtEvent = true;
            _service.PhaseChanged += phase =>
            {
                if (phase == CalibrationPhase.Suspended)
                    isReliableAtEvent = _arena.IsReliable;
            };

            _tracking.Set(TrackingStatus.Lost(TrackingIssue.ExcessiveMotion));
            _calibration.Tick(k_DeltaTime);

            Assert.AreEqual(CalibrationPhase.Suspended, _service.Phase,
                "Tracking mất: phải chuyển sang Suspended");
            Assert.IsFalse(isReliableAtEvent,
                "IsReliable phải false khi PhaseChanged phát Suspended");
        }

        // ---------------------------------------------------------------------------
        // Recovery -> Calibrated với VerificationSuggested
        // ---------------------------------------------------------------------------

        [Test]
        public void TrackingRecovery_FromSuspended_SetsVerificationSuggested()
        {
            ReachCalibrated();
            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            _calibration.Tick(k_DeltaTime); // -> Suspended

            _tracking.Set(TrackingStatus.Good);
            _calibration.Tick(k_DeltaTime); // -> Calibrated
            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase,
                "Khôi phục tracking: phải trở về Calibrated");
            Assert.IsTrue(_service.VerificationSuggested,
                "Sau khi khôi phục: VerificationSuggested phải true");
        }

        [Test]
        public void Recovery_WinsOverTimeout_InSameTick()
        {
            ReachCalibrated();
            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            _calibration.Tick(k_DeltaTime); // -> Suspended (timer=0)

            // Tick lớn hơn recoveryTimeout nhưng recovery cũng xảy ra
            _tracking.Set(TrackingStatus.Good); // recovery wins
            _calibration.Tick(10f); // delta lớn hơn timeout
            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase,
                "Recovery thắng timeout trong cùng tick: phải Calibrated không phải NeedsRescan");
        }

        // ---------------------------------------------------------------------------
        // Suspended timeout -> NeedsRescan, arena bị xóa
        // ---------------------------------------------------------------------------

        [Test]
        public void SuspendedTimeout_TransitionsToNeedsRescan_ClearsArena()
        {
            ReachCalibrated();
            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            _calibration.Tick(k_DeltaTime); // -> Suspended

            // Hết recoveryTimeout=1s
            _calibration.Tick(_settings.RecoveryTimeoutSeconds);
            Assert.AreEqual(CalibrationPhase.NeedsRescan, _service.Phase,
                "Hết thời gian khôi phục: phải NeedsRescan");
            Assert.IsFalse(_arena.HasOrigin,
                "NeedsRescan: arena phải bị xóa");
            Assert.IsNull(_service.LastCheck,
                "NeedsRescan: LastCheck phải null");
            Assert.IsFalse(_service.VerificationSuggested,
                "NeedsRescan: VerificationSuggested phải false");
        }

        // ---------------------------------------------------------------------------
        // Anchor mất liên tục >= AnchorLostConfirmSeconds -> Suspended
        // ---------------------------------------------------------------------------

        [Test]
        public void AnchorLost_ContinuouslyBeyondConfirmTime_GoesToSuspended()
        {
            ReachCalibrated();
            // Chỉ anchor mất, tracking vẫn Good
            _syncFactory.Anchor.IsTracking = false;
            _calibration.Tick(_settings.AnchorLostConfirmSeconds - 0.001f);
            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase,
                "Anchor mất nhưng chưa quá confirm time: vẫn Calibrated");

            _calibration.Tick(0.002f); // vượt qua confirm time
            Assert.AreEqual(CalibrationPhase.Suspended, _service.Phase,
                "Anchor mất >= AnchorLostConfirmSeconds: phải Suspended");
        }

        [Test]
        public void AnchorLost_TimerResets_WhenAnchorRecoveres()
        {
            ReachCalibrated();
            _syncFactory.Anchor.IsTracking = false;
            _calibration.Tick(_settings.AnchorLostConfirmSeconds - 0.05f); // gần hết thời gian
            _syncFactory.Anchor.IsTracking = true;  // anchor lấy lại
            _calibration.Tick(0.1f); // timer phải reset
            _syncFactory.Anchor.IsTracking = false;
            _calibration.Tick(_settings.AnchorLostConfirmSeconds - 0.05f);
            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase,
                "Timer anchor lost phải reset khi anchor phục hồi");
        }

        // ---------------------------------------------------------------------------
        // Kiểm tra marker B – thành công
        // ---------------------------------------------------------------------------

        [Test]
        public void MarkerCheck_Success_SetsLastCheck()
        {
            ReachCalibrated();
            SetupUsableMarkerBAndCamera();
            bool started = _calibration.StartMarkerCheck(5f);
            Assert.IsTrue(started, "StartMarkerCheck trong Calibrated phải trả true");

            RunCheckSamplingToCompletion();

            Assert.IsNotNull(_service.LastCheck, "LastCheck phải không null sau khi kiểm tra xong");
            Assert.AreEqual(MarkerCheckPhase.Idle, _service.CheckPhase,
                "CheckPhase phải Idle sau khi hoàn thành");
        }

        [Test]
        public void MarkerCheck_ExactPosition_NoError()
        {
            ReachCalibrated();
            SetupUsableMarkerBAndCamera();
            _calibration.StartMarkerCheck(5f);
            RunCheckSamplingToCompletion();

            Assert.That(_service.LastCheck.Value.PositionErrorMeters, Is.EqualTo(0f).Within(0.01f),
                "Marker B đúng vị trí 5m: lỗi vị trí phải gần 0");
        }

        [Test]
        public void MarkerCheck_10cmError_ReportsCorrectError()
        {
            ReachCalibrated();
            // Marker B tại 5.1m thay vì 5m: lỗi khoảng cách = 0.1m = 10cm
            _cameraPos = new Vector3(0f, 1f, 4f);
            _tracker.SetMarker(_settings.CheckMarkerName,
                new Pose(new Vector3(0f, 0f, 5.1f), Quaternion.identity));
            _calibration.StartMarkerCheck(5f);
            RunCheckSamplingToCompletion();

            Assert.That(_service.LastCheck.Value.DistanceErrorMeters,
                Is.EqualTo(0.1f).Within(0.01f),
                "Marker B xa hơn 10cm: DistanceError phải ≈ 0.1m");
            Assert.That(_service.LastCheck.Value.PositionErrorMeters,
                Is.EqualTo(0.1f).Within(0.01f),
                "Lỗi vị trí 3D phải ≈ 0.1m = 10cm");
        }

        // ---------------------------------------------------------------------------
        // Kiểm tra marker B – không tìm thấy trong thời gian
        // ---------------------------------------------------------------------------

        [Test]
        public void MarkerCheck_NotFound_SetsCheckFailureReason()
        {
            ReachCalibrated();
            _tracker.HideMarker(_settings.CheckMarkerName);
            _calibration.StartMarkerCheck(5f);
            _calibration.Tick(_settings.SearchTimeoutSeconds + 0.1f);
            Assert.AreEqual(MarkerCheckPhase.Idle, _service.CheckPhase,
                "Không tìm thấy marker B: CheckPhase phải Idle");
            Assert.AreEqual(CalibrationFailureReason.MarkerNotFound, _service.CheckFailureReason,
                "Không tìm thấy marker B: CheckFailureReason phải MarkerNotFound");
        }

        // ---------------------------------------------------------------------------
        // Kiểm tra marker B – mẫu nhiễu
        // ---------------------------------------------------------------------------

        [Test]
        public void MarkerCheck_NoisySamples_SetsCheckFailureReasonSamplesTooNoisy()
        {
            Object.DestroyImmediate(_settings);
            _settings = CalibrationSettingsFactory.Make(
                targetSampleCount: 3, minUsedSampleCount: 2,
                sampleIntervalSeconds: k_DeltaTime,
                outlierDistanceMeters: 100f,
                maxPositionSpreadMeters: 0.001f); // rất chặt
            RebuildCalibration(_syncFactory);

            // Căn chỉnh A bình thường
            _cameraPos = new Vector3(0f, 1f, 0f);
            _tracker.SetMarker(_settings.OriginMarkerName, k_MarkerAPose);
            _calibration.StartCalibration();
            RunSamplingToCompletion();
            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase);

            // Kiểm tra B với marker nhiễu
            _cameraPos = new Vector3(0f, 1f, 4f);
            _calibration.StartMarkerCheck(5f);

            // Các tick với marker B tại vị trí thay đổi – tất cả trong vùng maxDist=2m từ camera (0,1,4)
            // (0,0,5): dist=sqrt(2)≈1.41m, angle=45° – usable
            _tracker.SetMarker(_settings.CheckMarkerName, new Pose(new Vector3(0f, 0f, 5f), Quaternion.identity));
            _calibration.Tick(k_DeltaTime);
            // (0.5,0,5): dist=sqrt(2.25)=1.5m, angle≈48° – usable
            _tracker.SetMarker(_settings.CheckMarkerName, new Pose(new Vector3(0.5f, 0f, 5f), Quaternion.identity));
            _calibration.Tick(k_DeltaTime);
            // (1,0,5): dist=sqrt(3)≈1.73m, angle≈55° – usable
            _tracker.SetMarker(_settings.CheckMarkerName, new Pose(new Vector3(1f, 0f, 5f), Quaternion.identity));
            _calibration.Tick(k_DeltaTime);

            Assert.AreEqual(CalibrationFailureReason.SamplesTooNoisy, _service.CheckFailureReason,
                "Mẫu B nhiễu: CheckFailureReason phải SamplesTooNoisy");
            Assert.AreEqual(MarkerCheckPhase.Idle, _service.CheckPhase);
        }

        // ---------------------------------------------------------------------------
        // Kiểm tra marker B – tracking mất trong khi đang kiểm tra
        // ---------------------------------------------------------------------------

        [Test]
        public void MarkerCheck_TrackingLost_EndsWith_TrackingLostReason()
        {
            ReachCalibrated();
            SetupUsableMarkerBAndCamera();
            _calibration.StartMarkerCheck(5f);
            _calibration.Tick(k_DeltaTime); // vào SearchingMarker cho B

            _tracking.Set(TrackingStatus.Lost(TrackingIssue.ExcessiveMotion));
            _calibration.Tick(k_DeltaTime);

            Assert.AreEqual(MarkerCheckPhase.Idle, _service.CheckPhase,
                "Tracking mất khi kiểm tra B: CheckPhase phải Idle");
            Assert.AreEqual(CalibrationFailureReason.TrackingLost, _service.CheckFailureReason,
                "Tracking mất khi kiểm tra B: CheckFailureReason phải TrackingLost");
            Assert.AreEqual(CalibrationPhase.Suspended, _service.Phase,
                "Tracking mất khi kiểm tra B: Phase chính phải Suspended");
        }

        // ---------------------------------------------------------------------------
        // StartMarkerCheck từ chối khi không ở Calibrated
        // ---------------------------------------------------------------------------

        [Test]
        public void StartMarkerCheck_WhenNotCalibrated_ReturnsFalse()
        {
            // NotStarted
            Assert.IsFalse(_calibration.StartMarkerCheck(5f),
                "StartMarkerCheck khi NotStarted phải false");

            _calibration.StartCalibration();
            Assert.IsFalse(_calibration.StartMarkerCheck(5f),
                "StartMarkerCheck khi SearchingMarker phải false");
        }

        [Test]
        public void StartMarkerCheck_WhenCheckAlreadyRunning_ReturnsFalse()
        {
            ReachCalibrated();
            SetupUsableMarkerBAndCamera();
            Assert.IsTrue(_calibration.StartMarkerCheck(5f));
            Assert.IsFalse(_calibration.StartMarkerCheck(5f),
                "StartMarkerCheck khi đang chạy kiểm tra khác phải false");
        }

        // ---------------------------------------------------------------------------
        // StartMarkerCheck tape không hợp lệ
        // ---------------------------------------------------------------------------

        [Test]
        public void StartMarkerCheck_ZeroTape_Throws()
        {
            ReachCalibrated();
            Assert.Throws<ArgumentOutOfRangeException>(() => _calibration.StartMarkerCheck(0f),
                "tape=0 phải ném ArgumentOutOfRangeException");
        }

        [Test]
        public void StartMarkerCheck_NegativeTape_Throws()
        {
            ReachCalibrated();
            Assert.Throws<ArgumentOutOfRangeException>(() => _calibration.StartMarkerCheck(-1f),
                "tape âm phải ném ArgumentOutOfRangeException");
        }

        [Test]
        public void StartMarkerCheck_NaNTape_Throws()
        {
            ReachCalibrated();
            Assert.Throws<ArgumentOutOfRangeException>(() => _calibration.StartMarkerCheck(float.NaN),
                "tape=NaN phải ném ArgumentOutOfRangeException");
        }

        // ---------------------------------------------------------------------------
        // Dịch chuyển thế giới giữa các mẫu B không gây lỗi
        // ---------------------------------------------------------------------------

        [Test]
        public void MarkerCheck_WorldShiftBetweenSamples_NoError()
        {
            // Mẫu B được đổi sang tọa độ sân trong mỗi tick, nên dịch chuyển thế giới không ảnh hưởng
            Object.DestroyImmediate(_settings);
            _settings = CalibrationSettingsFactory.Make(
                targetSampleCount: 4, minUsedSampleCount: 2, sampleIntervalSeconds: k_DeltaTime,
                outlierDistanceMeters: 2f, maxPositionSpreadMeters: 2f, maxCheckErrorMeters: 0.05f);
            RebuildCalibration(_syncFactory);

            // Căn chỉnh A: anchor tại (0,0,0)
            _cameraPos = new Vector3(0f, 1f, 0f);
            _tracker.SetMarker(_settings.OriginMarkerName, k_MarkerAPose);
            _calibration.StartCalibration();
            RunSamplingToCompletion();
            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase);

            // Bắt đầu kiểm tra B
            _cameraPos = new Vector3(0f, 1f, 4f);
            _tracker.SetMarker(_settings.CheckMarkerName, new Pose(new Vector3(0f, 0f, 5f), Quaternion.identity));
            _calibration.StartMarkerCheck(5f);

            // Lấy 2 mẫu trước khi dịch chuyển
            _calibration.Tick(k_DeltaTime);
            _calibration.Tick(k_DeltaTime);

            // "Dịch chuyển thế giới": anchor di chuyển (1,0,0), marker B cũng di chuyển theo
            _syncFactory.Anchor.WorldPose = new Pose(new Vector3(1f, 0f, 0f), Quaternion.identity);
            _tracker.SetMarker(_settings.CheckMarkerName, new Pose(new Vector3(1f, 0f, 5f), Quaternion.identity));
            _cameraPos = new Vector3(1f, 1f, 4f);

            // Lấy 2 mẫu sau khi dịch chuyển
            _calibration.Tick(k_DeltaTime);
            _calibration.Tick(k_DeltaTime);

            // Kết quả: tất cả mẫu trong tọa độ sân đều là (0,0,5) -> lỗi gần 0
            Assert.IsNotNull(_service.LastCheck, "Phải có kết quả kiểm tra sau 4 mẫu");
            Assert.That(_service.LastCheck.Value.PositionErrorMeters, Is.EqualTo(0f).Within(0.05f),
                "Dịch chuyển thế giới không gây lỗi vì mẫu được đổi sang tọa độ sân trong mỗi tick");
        }

        // ---------------------------------------------------------------------------
        // VerificationSuggested lifecycle
        // ---------------------------------------------------------------------------

        [Test]
        public void VerificationSuggested_InitiallyFalse()
        {
            Assert.IsFalse(_service.VerificationSuggested,
                "VerificationSuggested phải false ban đầu");
        }

        [Test]
        public void VerificationSuggested_TrueAfterRecovery()
        {
            ReachCalibrated();
            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            _calibration.Tick(k_DeltaTime);
            _tracking.Set(TrackingStatus.Good);
            _calibration.Tick(k_DeltaTime);
            Assert.IsTrue(_service.VerificationSuggested,
                "VerificationSuggested phải true sau khi khôi phục từ Suspended");
        }

        [Test]
        public void VerificationSuggested_FalseAfterSuccessfulCheck()
        {
            ReachCalibrated();
            // Tạo trạng thái VerificationSuggested=true
            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            _calibration.Tick(k_DeltaTime);
            _tracking.Set(TrackingStatus.Good);
            _calibration.Tick(k_DeltaTime);
            Assert.IsTrue(_service.VerificationSuggested);

            // Kiểm tra thành công trong ngưỡng
            SetupUsableMarkerBAndCamera();
            _calibration.StartMarkerCheck(5f);
            RunCheckSamplingToCompletion();

            Assert.IsNotNull(_service.LastCheck, "Kiểm tra B phải hoàn thành");
            Assert.IsTrue(_service.LastCheck.Value.IsWithin(_settings.MaxCheckErrorMeters),
                "Lỗi vị trí phải nằm trong ngưỡng MaxCheckError để test VerificationSuggested");
            Assert.IsFalse(_service.VerificationSuggested,
                "VerificationSuggested phải false sau kiểm tra thành công trong ngưỡng");
        }

        [Test]
        public void VerificationSuggested_StaysTrueAfterCheckOverLimit()
        {
            ReachCalibrated();
            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            _calibration.Tick(k_DeltaTime);
            _tracking.Set(TrackingStatus.Good);
            _calibration.Tick(k_DeltaTime);
            Assert.IsTrue(_service.VerificationSuggested);

            float overLimit = 5f + _settings.MaxCheckErrorMeters * 2f;
            _cameraPos = new Vector3(0f, 1f, 4f);
            _tracker.SetMarker(_settings.CheckMarkerName,
                new Pose(new Vector3(0f, 0f, overLimit), Quaternion.identity));
            _calibration.StartMarkerCheck(5f);
            RunCheckSamplingToCompletion();

            Assert.IsNotNull(_service.LastCheck, "Kiểm tra B phải hoàn thành");
            Assert.IsFalse(_service.LastCheck.Value.IsWithin(_settings.MaxCheckErrorMeters));
            Assert.IsTrue(_service.VerificationSuggested,
                "Đo ra vượt giới hạn thì sân vẫn chưa được xác nhận lại");
        }

        // ---------------------------------------------------------------------------
        // Changed phát tối đa một lần mỗi Tick
        // ---------------------------------------------------------------------------

        [Test]
        public void Changed_FiredAtMostOncePerTick()
        {
            SetupUsableMarkerA();
            _calibration.StartCalibration();

            int changedCount = 0;
            _service.Changed += () => changedCount++;

            // Tick gây ra chuyển SearchingMarker -> Sampling (Phase + SampleCount + ViewIssue thay đổi)
            _calibration.Tick(k_DeltaTime);
            Assert.That(changedCount, Is.LessThanOrEqualTo(1),
                "Changed phải phát tối đa 1 lần mỗi Tick dù nhiều thuộc tính thay đổi");
        }

        [Test]
        public void Changed_NotFired_WhenNothingChanges()
        {
            int changedCount = 0;
            _service.Changed += () => changedCount++;
            // Phase là NotStarted, không có marker, không tracking
            _calibration.Tick(k_DeltaTime);
            Assert.AreEqual(0, changedCount,
                "Changed không được phát khi không có gì thay đổi");
        }

        [Test]
        public void Changed_FiredOnce_WhenCommandChangesState()
        {
            int changedCount = 0;
            _service.Changed += () => changedCount++;
            _calibration.StartCalibration();
            Assert.AreEqual(1, changedCount,
                "StartCalibration thành công: Changed phải phát đúng 1 lần");
        }

        [Test]
        public void Changed_NotFired_WhenCommandDoesNotChangeState()
        {
            int changedCount = 0;
            _calibration.StartCalibration(); // phase=SearchingMarker
            _service.Changed += () => changedCount++;
            bool result = _calibration.StartCalibration(); // false, không thay đổi
            Assert.IsFalse(result);
            Assert.AreEqual(0, changedCount,
                "StartCalibration thất bại: Changed không được phát");
        }

        // ---------------------------------------------------------------------------
        // Tái nhập: StartCalibration từ trong PhaseChanged handler
        // ---------------------------------------------------------------------------

        [Test]
        public void Reentrancy_StartCalibration_FromPhaseChangedHandler()
        {
            SetupUsableMarkerA();
            bool restarted = false;
            _service.PhaseChanged += phase =>
            {
                if (phase == CalibrationPhase.Calibrated && !restarted)
                {
                    // Gọi StartCalibration từ trong handler: hợp lệ, không được crash
                    restarted = _calibration.StartCalibration();
                }
            };

            _calibration.StartCalibration();
            // Dừng ngay ở tick mà handler bắt đầu lại; chạy tiếp thì marker A còn đó sẽ căn chỉnh xong lần hai
            for (int i = 0; i < 50 && !restarted; i++)
                _calibration.Tick(k_DeltaTime);

            Assert.IsTrue(restarted, "Handler phải bắt đầu lại được từ pha Calibrated");
            Assert.AreEqual(CalibrationPhase.SearchingMarker, _service.Phase,
                "Sau tái nhập StartCalibration từ handler Calibrated: phải SearchingMarker");
            Assert.IsFalse(_arena.HasOrigin,
                "Tái nhập StartCalibration phải xóa gốc sân");

            RunSamplingToCompletion();
            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase,
                "Lần căn chỉnh thứ hai phải hoàn thành bình thường");
            Assert.IsTrue(_arena.HasOrigin, "Lần căn chỉnh thứ hai phải đặt lại gốc sân");
        }

        // ---------------------------------------------------------------------------
        // Dispose không phát sự kiện
        // ---------------------------------------------------------------------------

        [Test]
        public void Dispose_RaisesNoEvents()
        {
            ReachCalibrated();
            int eventCount = 0;
            _service.PhaseChanged += _ => eventCount++;
            _service.MarkerChecked += _ => eventCount++;
            _service.Changed += () => eventCount++;

            _calibration.Dispose();
            Assert.AreEqual(0, eventCount,
                "Dispose không được phát bất kỳ sự kiện nào");
        }

        [Test]
        public void Dispose_FromSampling_RaisesNoEvents()
        {
            SetupUsableMarkerA();
            _calibration.StartCalibration();
            _calibration.Tick(k_DeltaTime); // -> Sampling

            int eventCount = 0;
            _service.PhaseChanged += _ => eventCount++;
            _service.Changed += () => eventCount++;

            _calibration.Dispose();
            Assert.AreEqual(0, eventCount,
                "Dispose từ Sampling không được phát sự kiện");
        }

        // ---------------------------------------------------------------------------
        // Reset – phase về NotStarted, có sự kiện
        // ---------------------------------------------------------------------------

        [Test]
        public void Reset_FromCalibrated_GoesToNotStarted_ClearsArena()
        {
            ReachCalibrated();
            Assert.IsTrue(_arena.HasOrigin);
            _calibration.Reset();
            Assert.AreEqual(CalibrationPhase.NotStarted, _service.Phase,
                "Reset từ Calibrated phải về NotStarted");
            Assert.IsFalse(_arena.HasOrigin,
                "Reset phải xóa gốc sân");
        }

        [Test]
        public void Reset_FromNotStarted_NoEvent()
        {
            int events = 0;
            _service.PhaseChanged += _ => events++;
            _calibration.Reset();
            Assert.AreEqual(0, events,
                "Reset từ NotStarted không được phát sự kiện");
        }

        // ---------------------------------------------------------------------------
        // MarkerChecked event
        // ---------------------------------------------------------------------------

        [Test]
        public void MarkerChecked_FiredAfterSuccessfulCheck()
        {
            ReachCalibrated();
            SetupUsableMarkerBAndCamera();
            MarkerCheckResult? captured = null;
            _service.MarkerChecked += r => captured = r;
            _calibration.StartMarkerCheck(5f);
            RunCheckSamplingToCompletion();
            Assert.IsNotNull(captured, "MarkerChecked phải được phát sau khi kiểm tra xong");
        }

        // ---------------------------------------------------------------------------
        // TargetSampleCount thuộc tính giao diện
        // ---------------------------------------------------------------------------

        [Test]
        public void TargetSampleCount_MatchesSettings()
        {
            Assert.AreEqual(_settings.TargetSampleCount, _service.TargetSampleCount,
                "TargetSampleCount phải bằng giá trị trong settings");
        }

        // ---------------------------------------------------------------------------
        // Đo độ trôi bằng marker A
        // ---------------------------------------------------------------------------

        [Test]
        public void DriftCheck_AnchorMoved_MeasuresExactDrift()
        {
            ReachCalibrated();
            // AR đẩy gốc sân đi 10 cm và 2° trong khi marker thật đứng yên.
            _syncFactory.Anchor.WorldPose = new Pose(new Vector3(0.1f, 0f, 0f), Quaternion.Euler(0f, 2f, 0f));

            DriftResult drift = RunDriftCheck();

            Assert.AreEqual(0.1f, drift.DistanceMeters, 1e-3f);
            Assert.AreEqual(-2f, drift.YawDegrees, 1e-2f);
            Assert.Less(drift.Offset.x, 0f, "Gốc sân trôi sang phải nên marker nằm bên trái gốc sân");
            Assert.IsFalse(_service.LastCheck.HasValue, "Đo độ trôi không được tạo kết quả marker B");
        }

        [Test]
        public void DriftCheck_NoMovement_IsZeroAndClearsSuggestion()
        {
            ReachCalibrated();
            _syncFactory.Anchor.WorldPose = k_MarkerAPose;
            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            _calibration.Tick(k_DeltaTime);
            _tracking.Set(TrackingStatus.Good);
            _calibration.Tick(k_DeltaTime);
            Assert.IsTrue(_service.VerificationSuggested);

            Assert.AreEqual(0f, RunDriftCheck().DistanceMeters, k_Eps);
            Assert.IsFalse(_service.VerificationSuggested, "Độ trôi trong giới hạn thì không cần nhắc kiểm tra nữa");
        }

        [Test]
        public void DriftCheck_OverLimit_KeepsSuggestion()
        {
            ReachCalibrated();
            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            _calibration.Tick(k_DeltaTime);
            _tracking.Set(TrackingStatus.Good);
            _calibration.Tick(k_DeltaTime);
            _syncFactory.Anchor.WorldPose = new Pose(new Vector3(0.5f, 0f, 0f), Quaternion.identity);

            RunDriftCheck();
            Assert.IsTrue(_service.VerificationSuggested);
        }

        [Test]
        public void DriftCheck_AgeCountsTimeWhileSuspended()
        {
            ReachCalibrated();
            float before = RunDriftCheck().SecondsSinceCalibration;
            _tracking.Set(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            for (int i = 0; i < 5; i++) _calibration.Tick(k_DeltaTime);
            _tracking.Set(TrackingStatus.Good);
            _calibration.Tick(k_DeltaTime);

            Assert.GreaterOrEqual(RunDriftCheck().SecondsSinceCalibration, before + 6 * k_DeltaTime - k_Eps);
        }

        [Test]
        public void DriftCheck_BeforeCalibration_ReturnsFalse()
        {
            Assert.IsFalse(_calibration.StartDriftCheck());
        }

        [Test]
        public void DriftCheck_WhileCheckingMarkerB_ReturnsFalse()
        {
            ReachCalibrated();
            Assert.IsTrue(_calibration.StartMarkerCheck(5f));
            Assert.IsFalse(_calibration.StartDriftCheck());
            Assert.AreEqual(MarkerCheckKind.MarkerB, _service.CheckKind);
        }

        [Test]
        public void DriftCheck_MarkerAHidden_FailsWithMarkerNotFound()
        {
            ReachCalibrated();
            _tracker.HideMarker(_settings.OriginMarkerName);
            Assert.IsTrue(_calibration.StartDriftCheck());
            for (int i = 0; i < 15; i++) _calibration.Tick(k_DeltaTime);

            Assert.AreEqual(MarkerCheckPhase.Idle, _service.CheckPhase);
            Assert.AreEqual(CalibrationFailureReason.MarkerNotFound, _service.CheckFailureReason);
            Assert.IsFalse(_service.LastDrift.HasValue);
        }

        [Test]
        public void StartCalibration_ClearsLastDrift()
        {
            ReachCalibrated();
            RunDriftCheck();
            Assert.IsTrue(_calibration.StartCalibration());
            Assert.IsFalse(_service.LastDrift.HasValue);
        }

        DriftResult RunDriftCheck()
        {
            DriftResult? raised = null;
            void OnMeasured(DriftResult r) => raised = r;
            _service.DriftMeasured += OnMeasured;
            SetupUsableMarkerA();
            Assert.IsTrue(_calibration.StartDriftCheck(), "[Tiện ích] Phải bắt đầu đo được");
            for (int i = 0; i < 30 && _service.CheckPhase != MarkerCheckPhase.Idle; i++)
                _calibration.Tick(k_DeltaTime);
            _service.DriftMeasured -= OnMeasured;

            Assert.IsTrue(raised.HasValue, "[Tiện ích] Phải phát DriftMeasured");
            Assert.AreEqual(raised.Value.Offset, _service.LastDrift.Value.Offset);
            return raised.Value;
        }

        // ---------------------------------------------------------------------------
        // Phương thức tiện ích
        // ---------------------------------------------------------------------------

        void SetupUsableMarkerA()
        {
            _cameraPos = new Vector3(0f, 1f, 0f);
            _tracker.SetMarker(_settings.OriginMarkerName, k_MarkerAPose);
        }

        void SetupUsableMarkerBAndCamera()
        {
            _cameraPos = new Vector3(0f, 1f, 4f);
            _tracker.SetMarker(_settings.CheckMarkerName, k_MarkerBPose);
        }

        void ReachCalibrated()
        {
            SetupUsableMarkerA();
            _calibration.StartCalibration();
            RunSamplingToCompletion();
            Assert.AreEqual(CalibrationPhase.Calibrated, _service.Phase,
                "[Tiện ích] Phải đạt Calibrated");
        }

        void RunSamplingToCompletion()
        {
            int maxTicks = _settings.TargetSampleCount * 4 + 10;
            for (int i = 0; i < maxTicks; i++)
            {
                if (_service.Phase == CalibrationPhase.Calibrated ||
                    _service.Phase == CalibrationPhase.Failed)
                    return;
                _calibration.Tick(k_DeltaTime);
            }
        }

        void RunCheckSamplingToCompletion()
        {
            int maxTicks = _settings.TargetSampleCount * 4 + 10;
            for (int i = 0; i < maxTicks; i++)
            {
                if (_service.CheckPhase == MarkerCheckPhase.Idle)
                    return;
                _calibration.Tick(k_DeltaTime);
            }
        }
    }
}
