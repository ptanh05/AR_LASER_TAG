using System;
using ARLaserTag.Core;
using UnityEngine;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Điều phối toàn bộ luồng căn chỉnh sân: tìm marker A, lọc mẫu hoặc lấy mặt sàn, tạo anchor,
    /// đo sai số thật bằng marker B và đo độ trôi của gốc sân. Thuần C#, không có MonoBehaviour, có thể kiểm thử độc lập.
    /// </summary>
    public sealed class ArenaCalibration : IArenaCalibrationService, IDisposable
    {
        private readonly CalibrationSettings _settings;
        private readonly IMarkerTracker _markers;
        private readonly IArenaAnchorFactory _anchors;
        private readonly ITrackingMonitor _tracking;
        private readonly ArenaCoordinateSystem _arena;
        private readonly Func<Pose> _cameraWorldPose;
        private readonly IFloorProbe _floor;

        // Máy trạng thái phụ cho các pha căn chỉnh chính
        private readonly CalibrationFlow _flow;

        // Bộ lọc mẫu cho căn chỉnh và cho phép đo sau căn chỉnh
        private readonly PoseSampleFilter _filter;
        private readonly PoseSampleFilter _checkFilter;

        // Trạng thái lấy mẫu căn chỉnh
        private float _sampleTimer;
        private float _markerLostTimer;
        private bool _waitingForAnchor;

        // Đếm thế hệ để hủy callback anchor đến muộn
        private int _anchorGeneration;

        // Trạng thái bị mất theo dõi khi đã căn chỉnh
        private float _anchorLostTimer;

        // Tuổi của gốc sân hiện tại, để biết độ trôi tích lũy trong bao lâu
        private float _secondsSinceCalibration;

        // Trạng thái của phép đo sau căn chỉnh (marker B hoặc độ trôi)
        private MarkerCheckKind _checkKind = MarkerCheckKind.MarkerB;
        private MarkerCheckPhase _checkPhase = MarkerCheckPhase.Idle;
        private float _checkSearchTimer;
        private float _checkSampleTimer;
        private float _checkMarkerLostTimer;
        private float _tapeDistance;

        // Thuộc tính hiển thị qua interface (ngoài Phase và FailureReason từ flow)
        private MarkerViewIssue _viewIssue = MarkerViewIssue.None;
        private CalibrationQuality? _quality;
        private MarkerCheckResult? _lastCheck;
        private DriftResult? _lastDrift;
        private CalibrationFailureReason _checkFailureReason;
        private bool _verificationSuggested;
        private bool _floorInView;
        private bool _originFromMarker = true;
        private bool _detectingMarkers;
        private bool _disposed;

        // Gom sự kiện Changed: chỉ phát một lần sau mỗi lệnh hoặc Tick
        private int _changeDepth;
        private bool _changePending;

        // ── Khởi tạo ──────────────────────────────────────────────────────

        public ArenaCalibration(
            CalibrationSettings settings,
            IMarkerTracker markers,
            IArenaAnchorFactory anchors,
            ITrackingMonitor tracking,
            ArenaCoordinateSystem arena,
            Func<Pose> cameraWorldPose,
            IFloorProbe floor = null)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (markers == null) throw new ArgumentNullException(nameof(markers));
            if (anchors == null) throw new ArgumentNullException(nameof(anchors));
            if (tracking == null) throw new ArgumentNullException(nameof(tracking));
            if (arena == null) throw new ArgumentNullException(nameof(arena));
            if (cameraWorldPose == null) throw new ArgumentNullException(nameof(cameraWorldPose));

            _settings = settings;
            _markers = markers;
            _anchors = anchors;
            _tracking = tracking;
            _arena = arena;
            _cameraWorldPose = cameraWorldPose;
            _floor = floor;

            _flow = new CalibrationFlow(settings.SearchTimeoutSeconds, settings.RecoveryTimeoutSeconds);
            _filter = new PoseSampleFilter(
                settings.TargetSampleCount,
                settings.MinUsedSampleCount,
                settings.OutlierDistanceMeters,
                settings.OutlierYawDegrees,
                settings.MaxPositionSpreadMeters,
                settings.MaxYawSpreadDegrees);
            _checkFilter = new PoseSampleFilter(
                settings.TargetSampleCount,
                settings.MinUsedSampleCount,
                settings.OutlierDistanceMeters,
                settings.OutlierYawDegrees,
                settings.MaxPositionSpreadMeters,
                settings.MaxYawSpreadDegrees);
        }

        // ── IArenaCalibrationService ───────────────────────────────────────

        public CalibrationPhase Phase => _flow.Phase;
        public CalibrationFailureReason FailureReason => _flow.FailureReason;
        public MarkerViewIssue ViewIssue => _viewIssue;
        public int SampleCount
        {
            get
            {
                if (_checkPhase == MarkerCheckPhase.Sampling) return _checkFilter.Count;
                if (_flow.Phase == CalibrationPhase.Sampling) return _filter.Count;
                return 0;
            }
        }
        public int TargetSampleCount => _settings.TargetSampleCount;
        public CalibrationQuality? Quality => _quality;
        public MarkerCheckPhase CheckPhase => _checkPhase;
        public MarkerCheckKind CheckKind => _checkKind;
        public CalibrationFailureReason CheckFailureReason => _checkFailureReason;
        public MarkerCheckResult? LastCheck => _lastCheck;
        public DriftResult? LastDrift => _lastDrift;
        public bool VerificationSuggested => _verificationSuggested;
        public bool FloorInView => _floorInView;
        public bool OriginFromMarker => _originFromMarker;

        public event Action<CalibrationPhase> PhaseChanged;
        public event Action Changed;
        public event Action<MarkerCheckResult> MarkerChecked;
        public event Action<DriftResult> DriftMeasured;

        // ── Lệnh công khai ─────────────────────────────────────────────────

        /// <inheritdoc/>
        public bool StartCalibration()
        {
            if (_disposed) return false;
            BeginChange();
            try
            {
                if (!_flow.TryStart()) return false;

                ForgetOrigin();
                _originFromMarker = true;
                RaisePhaseChanged(CalibrationPhase.SearchingMarker);
                return true;
            }
            finally { EndChange(); }
        }

        /// <inheritdoc/>
        public bool PlaceOnFloor()
        {
            return !_disposed && TryGetFloorOrigin(out Pose origin) && PlaceAt(origin);
        }

        /// <inheritdoc/>
        public bool PlaceAroundPlayer()
        {
            if (_disposed || _tracking.Status.Quality != TrackingQuality.Good) return false;

            Pose camera = _cameraWorldPose();
            float floorY = camera.position.y - _settings.AssumedFloorDropMeters;
            if (_floor != null && _floor.TryGetFloor(
                new Ray(camera.position, Vector3.down), _settings.MinFloorDropMeters, out Vector3 floor))
                floorY = floor.y;
            return PlaceAt(OriginInFrontOf(camera, floorY));
        }

        private bool PlaceAt(Pose origin)
        {
            BeginChange();
            try
            {
                // Người chơi có thể đổi ý khi đang tìm marker A mà không thấy.
                if (_flow.Phase != CalibrationPhase.SearchingMarker && !_flow.TryStart()) return false;

                ForgetOrigin();
                _originFromMarker = false;
                _flow.ReportMarkerSeen(); // SearchingMarker → Sampling, chỉ để chờ anchor
                RaisePhaseChanged(CalibrationPhase.Sampling);
                CreateOrigin(origin, null);
                return true;
            }
            finally { EndChange(); }
        }

        // Bỏ gốc sân cũ cùng mọi số đo và phép đo gắn với nó.
        private void ForgetOrigin()
        {
            _anchorGeneration++;
            _waitingForAnchor = false;

            if (_checkPhase != MarkerCheckPhase.Idle)
                SetCheckIdle(CalibrationFailureReason.None);

            _quality = null;
            _lastCheck = null;
            _lastDrift = null;
            _checkFailureReason = CalibrationFailureReason.None;
            _verificationSuggested = false;
            _filter.Clear();
            _sampleTimer = 0f;
            _markerLostTimer = 0f;

            _arena.Clear();
            UpdateViewIssue(MarkerViewIssue.None);
            MarkChanged();
        }

        private bool TryGetFloorOrigin(out Pose origin)
        {
            origin = default;
            if (_floor == null || _tracking.Status.Quality != TrackingQuality.Good) return false;

            Pose camera = _cameraWorldPose();
            Vector3 forward = camera.rotation * Vector3.forward;
            if (!_floor.TryGetFloor(new Ray(camera.position, forward), _settings.MinFloorDropMeters, out Vector3 floor))
                return false;

            origin = OriginInFrontOf(camera, floor.y);
            return true;
        }

        // Người chơi đứng ngay trong mép gần, sân trải ra theo hướng đang nhìn.
        private Pose OriginInFrontOf(Pose camera, float floorY)
        {
            // Máy càng chúc xuống thì forward càng mất hướng ngang; lúc đó cạnh trên của máy mới chỉ hướng.
            Vector3 forward = camera.rotation * Vector3.forward;
            Vector3 heading = forward - camera.rotation * Vector3.up * forward.y;
            heading.y = 0f;
            Quaternion rotation = Quaternion.LookRotation(heading, Vector3.up);
            Vector3 feet = new Vector3(camera.position.x, floorY, camera.position.z);
            return new Pose(feet - rotation * Vector3.forward * _settings.FloorStandoffMeters, rotation);
        }

        /// <inheritdoc/>
        public bool StartMarkerCheck(float tapeDistanceMeters)
        {
            if (_disposed) return false;
            if (float.IsNaN(tapeDistanceMeters) || tapeDistanceMeters <= 0f)
                throw new ArgumentOutOfRangeException(nameof(tapeDistanceMeters));

            if (!TryStartCheck(MarkerCheckKind.MarkerB)) return false;
            _tapeDistance = tapeDistanceMeters;
            return true;
        }

        /// <inheritdoc/>
        public bool StartDriftCheck() => !_disposed && TryStartCheck(MarkerCheckKind.Drift);

        private bool TryStartCheck(MarkerCheckKind kind)
        {
            BeginChange();
            try
            {
                if (_flow.Phase != CalibrationPhase.Calibrated || _checkPhase != MarkerCheckPhase.Idle)
                    return false;
                if (!_originFromMarker) return false;

                _checkKind = kind;
                _checkFailureReason = CalibrationFailureReason.None;
                _checkFilter.Clear();
                _checkSampleTimer = 0f;
                _checkSearchTimer = 0f;
                _checkMarkerLostTimer = 0f;
                _checkPhase = MarkerCheckPhase.SearchingMarker;

                MarkChanged();
                return true;
            }
            finally { EndChange(); }
        }

        /// <summary>
        /// Đặt lại về NotStarted: xóa gốc sân, hủy kiểm tra, bỏ anchor đang chờ.
        /// Phát sự kiện nếu trạng thái thay đổi.
        /// </summary>
        public void Reset()
        {
            if (_disposed) return;

            bool wasNotStarted = _flow.Phase == CalibrationPhase.NotStarted;
            bool hadVisibleState = _quality.HasValue
                || _lastCheck.HasValue
                || _lastDrift.HasValue
                || _verificationSuggested
                || _checkPhase != MarkerCheckPhase.Idle
                || _checkFailureReason != CalibrationFailureReason.None
                || _viewIssue != MarkerViewIssue.None;

            BeginChange();
            try
            {
                _anchorGeneration++;
                _waitingForAnchor = false;
                _quality = null;
                _lastCheck = null;
                _lastDrift = null;
                _verificationSuggested = false;
                _checkPhase = MarkerCheckPhase.Idle;
                _checkFailureReason = CalibrationFailureReason.None;
                _filter.Clear();
                _checkFilter.Clear();
                _sampleTimer = 0f;
                _markerLostTimer = 0f;
                _checkSearchTimer = 0f;
                _checkSampleTimer = 0f;
                _checkMarkerLostTimer = 0f;
                _anchorLostTimer = 0f;
                _viewIssue = MarkerViewIssue.None;
                _originFromMarker = true;

                _arena.Clear();
                _flow.Reset(); // Phát flow.PhaseChanged nếu không ở NotStarted (không ai lắng nghe)

                bool somethingChanged = !wasNotStarted || hadVisibleState;
                if (somethingChanged) MarkChanged();

                if (!wasNotStarted)
                    RaisePhaseChanged(CalibrationPhase.NotStarted);
            }
            finally { EndChange(); }
        }

        /// <summary>Như Reset nhưng không phát sự kiện nào.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _anchorGeneration++;
            _waitingForAnchor = false;
            _checkPhase = MarkerCheckPhase.Idle;
            _filter.Clear();
            _checkFilter.Clear();
            _sampleTimer = 0f;
            _markerLostTimer = 0f;
            _checkSearchTimer = 0f;
            _checkSampleTimer = 0f;
            _checkMarkerLostTimer = 0f;
            _anchorLostTimer = 0f;
            _flow.Reset(); // Không có subscriber nên không phát sự kiện ngoài
            _arena.Clear();
            SyncDetection();
        }

        // ── Tick ──────────────────────────────────────────────────────────

        /// <summary>Gọi mỗi frame để cập nhật bộ đếm, lấy mẫu và kiểm tra chuyển pha.</summary>
        public void Tick(float deltaTime)
        {
            if (_disposed) return;
            BeginChange();
            try
            {
                switch (_flow.Phase)
                {
                    case CalibrationPhase.SearchingMarker: TickSearchingMarker(deltaTime); break;
                    case CalibrationPhase.Sampling:         TickSampling(deltaTime);         break;
                    case CalibrationPhase.Calibrated:       TickCalibrated(deltaTime);       break;
                    case CalibrationPhase.Suspended:        TickSuspended(deltaTime);        break;
                }
                UpdateFloorInView();
            }
            finally { EndChange(); }
        }

        private void UpdateFloorInView()
        {
            bool canPlace = _flow.Phase != CalibrationPhase.Sampling
                && _flow.Phase != CalibrationPhase.Suspended
                && _checkPhase == MarkerCheckPhase.Idle;
            bool inView = canPlace && TryGetFloorOrigin(out _);
            if (inView == _floorInView) return;
            _floorInView = inView;
            MarkChanged();
        }

        // ── Tick theo pha ─────────────────────────────────────────────────

        private void TickSearchingMarker(float deltaTime)
        {
            bool usable = TryGetUsableMarkerPose(_settings.OriginMarkerName, out Pose markerPose, out MarkerViewIssue issue);
            UpdateViewIssue(issue);

            if (usable)
            {
                // Mẫu đầu tiên được lấy ngay trong cùng tick với lần thấy marker
                _sampleTimer = 0f;
                _markerLostTimer = 0f;
                _flow.ReportMarkerSeen(); // SearchingMarker → Sampling (flow.Phase đã được cập nhật)
                _filter.Add(markerPose.position, ArenaFrame.HorizontalYaw(markerPose.rotation));
                MarkChanged();
                RaisePhaseChanged(CalibrationPhase.Sampling);
            }
            else
            {
                // Tích lũy bộ đếm thời gian tìm kiếm; tự động → Failed khi hết giờ
                CalibrationPhase before = _flow.Phase;
                _flow.Tick(deltaTime);
                if (_flow.Phase == CalibrationPhase.Failed && before == CalibrationPhase.SearchingMarker)
                {
                    UpdateViewIssue(MarkerViewIssue.None); // Không còn tìm kiếm nữa
                    RaisePhaseChanged(CalibrationPhase.Failed);
                }
            }
        }

        private void TickSampling(float deltaTime)
        {
            // Đang chờ tạo anchor: bỏ qua mọi cập nhật marker
            if (_waitingForAnchor)
            {
                UpdateViewIssue(MarkerViewIssue.None);
                return;
            }

            _flow.Tick(deltaTime); // Thời gian lấy mẫu cũng tính vào thời gian tìm marker

            bool usable = TryGetUsableMarkerPose(_settings.OriginMarkerName, out Pose markerPose, out MarkerViewIssue issue);
            UpdateViewIssue(issue);

            if (usable)
            {
                _markerLostTimer = 0f;
                _sampleTimer += deltaTime;
                if (_filter.Count < _settings.TargetSampleCount && _sampleTimer >= _settings.SampleIntervalSeconds)
                {
                    _sampleTimer = 0f;
                    _filter.Add(markerPose.position, ArenaFrame.HorizontalYaw(markerPose.rotation));
                    MarkChanged();
                }
            }
            else
            {
                _markerLostTimer += deltaTime;
                if (_markerLostTimer >= _settings.MarkerLostConfirmSeconds)
                {
                    // Mất marker quá lâu: bỏ mẫu và tìm lại từ đầu
                    _filter.Clear();
                    _sampleTimer = 0f;
                    _markerLostTimer = 0f;
                    _flow.ReportMarkerLost(); // Sampling → SearchingMarker
                    MarkChanged();
                    RaisePhaseChanged(CalibrationPhase.SearchingMarker);
                    return;
                }
            }

            // Kiểm tra đủ mẫu để giải
            if (_filter.Count >= _settings.TargetSampleCount)
                TrySolveAndCreateAnchor();
        }

        private void TickCalibrated(float deltaTime)
        {
            _secondsSinceCalibration += deltaTime;

            // Cập nhật ViewIssue khi không có kiểm tra đang chạy
            if (_checkPhase == MarkerCheckPhase.Idle)
                UpdateViewIssue(MarkerViewIssue.None);

            bool qualityGood = _tracking.Status.Quality == TrackingQuality.Good;
            bool anchorTracking = _arena.IsAnchorTracking;

            // Kiểm tra điều kiện cần chuyển sang Suspended
            bool shouldSuspend = false;
            if (!qualityGood)
            {
                shouldSuspend = true;
            }
            else if (!anchorTracking)
            {
                _anchorLostTimer += deltaTime;
                if (_anchorLostTimer >= _settings.AnchorLostConfirmSeconds)
                    shouldSuspend = true;
            }
            else
            {
                _anchorLostTimer = 0f;
            }

            if (shouldSuspend)
            {
                _arena.SetReliable(false);
                if (_checkPhase != MarkerCheckPhase.Idle)
                    SetCheckIdle(CalibrationFailureReason.TrackingLost);
                _anchorLostTimer = 0f;
                _flow.ReportTrackingLost(); // Calibrated → Suspended
                UpdateViewIssue(MarkerViewIssue.None);
                MarkChanged();
                RaisePhaseChanged(CalibrationPhase.Suspended);
                return;
            }

            // Xử lý phép đo nếu đang chạy
            if (_checkPhase != MarkerCheckPhase.Idle)
                TickCheck(deltaTime);
        }

        private void TickSuspended(float deltaTime)
        {
            _secondsSinceCalibration += deltaTime;
            UpdateViewIssue(MarkerViewIssue.None); // Không tìm kiếm gì khi đang mất theo dõi

            bool qualityGood = _tracking.Status.Quality == TrackingQuality.Good;
            bool anchorTracking = _arena.IsAnchorTracking;

            if (qualityGood && anchorTracking)
            {
                // Phục hồi thắng hơn hết giờ trong cùng một tick
                _arena.SetReliable(true);
                _verificationSuggested = _originFromMarker;
                _anchorLostTimer = 0f;
                MarkChanged();
                _flow.ReportTrackingRecovered(); // Suspended → Calibrated
                RaisePhaseChanged(CalibrationPhase.Calibrated);
            }
            else
            {
                // Tích lũy bộ đếm thời gian phục hồi; tự động → NeedsRescan khi hết giờ
                CalibrationPhase before = _flow.Phase;
                _flow.Tick(deltaTime);
                if (_flow.Phase == CalibrationPhase.NeedsRescan && before == CalibrationPhase.Suspended)
                {
                    _arena.Clear();
                    _lastCheck = null;
                    _lastDrift = null;
                    _verificationSuggested = false;
                    MarkChanged();
                    RaisePhaseChanged(CalibrationPhase.NeedsRescan);
                }
            }
        }

        // ── Lấy mẫu và tạo anchor ─────────────────────────────────────────

        private void TrySolveAndCreateAnchor()
        {
            if (!_filter.TrySolve(out PoseSampleResult result))
            {
                _flow.ReportFailure(CalibrationFailureReason.SamplesTooNoisy);
                UpdateViewIssue(MarkerViewIssue.None);
                RaisePhaseChanged(CalibrationPhase.Failed);
                return;
            }

            CreateOrigin(
                new Pose(result.Position, Quaternion.AngleAxis(result.YawDegrees, Vector3.up)), result.Quality);
        }

        // Tạo anchor làm gốc sân; callback có thể đến ngay trong lời gọi này (đồng bộ).
        private void CreateOrigin(Pose anchorPose, CalibrationQuality? quality)
        {
            int capturedGen = _anchorGeneration;
            _waitingForAnchor = true;
            UpdateViewIssue(MarkerViewIssue.None); // Không còn lấy mẫu trong lúc chờ
            MarkChanged();

            _anchors.Create(anchorPose, anchor =>
            {
                // Hủy nếu đã Reset/Dispose kể từ khi gọi Create
                if (_disposed || _anchorGeneration != capturedGen)
                {
                    anchor?.Remove();
                    return;
                }

                BeginChange();
                try
                {
                    _waitingForAnchor = false;
                    if (anchor == null)
                    {
                        _flow.ReportFailure(CalibrationFailureReason.AnchorCreationFailed);
                        RaisePhaseChanged(CalibrationPhase.Failed);
                    }
                    else
                    {
                        _arena.SetOrigin(anchor);
                        _quality = quality;
                        _anchorLostTimer = 0f;
                        _secondsSinceCalibration = 0f;
                        _flow.ReportCalibrated(); // Sampling → Calibrated
                        MarkChanged();
                        RaisePhaseChanged(CalibrationPhase.Calibrated);
                    }
                }
                finally { EndChange(); }
            });
        }

        // ── Đo marker B hoặc độ trôi ─────────────────────────────────────────────

        private void TickCheck(float deltaTime)
        {
            // Tính từ lúc bắt đầu kiểm tra, gồm cả lúc lấy mẫu; chỉ báo hết giờ khi đang tìm
            _checkSearchTimer += deltaTime;

            string markerName = _checkKind == MarkerCheckKind.Drift
                ? _settings.OriginMarkerName
                : _settings.CheckMarkerName;
            bool usable = TryGetUsableMarkerPose(markerName, out Pose markerPose, out MarkerViewIssue issue);
            UpdateViewIssue(issue);

            if (_checkPhase == MarkerCheckPhase.SearchingMarker)
            {
                if (usable)
                {
                    // Mẫu đầu tiên lấy ngay khi thấy marker
                    _checkSampleTimer = 0f;
                    _checkMarkerLostTimer = 0f;
                    AddCheckSample(markerPose);
                    _checkPhase = MarkerCheckPhase.Sampling;
                    MarkChanged();
                }
                else if (_checkSearchTimer >= _settings.SearchTimeoutSeconds)
                {
                    SetCheckIdle(CalibrationFailureReason.MarkerNotFound);
                    return;
                }
            }
            else if (_checkPhase == MarkerCheckPhase.Sampling)
            {
                if (usable)
                {
                    _checkMarkerLostTimer = 0f;
                    _checkSampleTimer += deltaTime;
                    if (_checkFilter.Count < _settings.TargetSampleCount && _checkSampleTimer >= _settings.SampleIntervalSeconds)
                    {
                        _checkSampleTimer = 0f;
                        AddCheckSample(markerPose);
                        MarkChanged();
                    }
                }
                else
                {
                    _checkMarkerLostTimer += deltaTime;
                    if (_checkMarkerLostTimer >= _settings.MarkerLostConfirmSeconds)
                    {
                        // Mất marker: bỏ mẫu và tìm lại từ đầu trong kiểm tra
                        _checkFilter.Clear();
                        _checkSampleTimer = 0f;
                        _checkMarkerLostTimer = 0f;
                        _checkPhase = MarkerCheckPhase.SearchingMarker;
                        MarkChanged();
                        return;
                    }
                }

                // Kiểm tra đủ mẫu để giải
                if (_checkPhase == MarkerCheckPhase.Sampling && _checkFilter.Count >= _settings.TargetSampleCount)
                    CompleteCheck();
            }
        }

        // Chuyển mẫu marker sang tọa độ sân và thêm vào bộ lọc kiểm tra
        private void AddCheckSample(Pose markerWorldPose)
        {
            ArenaFrame frame = _arena.Frame;
            Pose arenaPose = frame.WorldToArena(markerWorldPose);
            float arenaYaw = ArenaFrame.HorizontalYaw(arenaPose.rotation);
            _checkFilter.Add(arenaPose.position, arenaYaw);
        }

        private void CompleteCheck()
        {
            if (!_checkFilter.TrySolve(out PoseSampleResult result))
            {
                SetCheckIdle(CalibrationFailureReason.SamplesTooNoisy);
                return;
            }

            _checkPhase = MarkerCheckPhase.Idle;
            _checkFailureReason = CalibrationFailureReason.None;
            UpdateViewIssue(MarkerViewIssue.None);
            MarkChanged();

            if (_checkKind == MarkerCheckKind.Drift)
            {
                var drift = new DriftResult(
                    result.Position, result.YawDegrees, _secondsSinceCalibration, result.Quality);
                _lastDrift = drift;
                if (drift.IsWithin(_settings.MaxDriftMeters)) _verificationSuggested = false;
                DriftMeasured?.Invoke(drift);
            }
            else
            {
                var check = MarkerCheckResult.Compute(
                    result.Position, result.YawDegrees, _tapeDistance, result.Quality);
                _lastCheck = check;
                if (check.IsWithin(_settings.MaxCheckErrorMeters)) _verificationSuggested = false;
                MarkerChecked?.Invoke(check);
            }
        }

        // Đặt CheckPhase về Idle với lý do lỗi; không phát PhaseChanged (CheckPhase không phải pha chính)
        private void SetCheckIdle(CalibrationFailureReason reason)
        {
            _checkFilter.Clear();
            _checkPhase = MarkerCheckPhase.Idle;
            _checkFailureReason = reason;
            _checkSearchTimer = 0f;
            _checkSampleTimer = 0f;
            _checkMarkerLostTimer = 0f;
            UpdateViewIssue(MarkerViewIssue.None);
            MarkChanged();
        }

        // ── Kiểm tra điều kiện nhìn marker ────────────────────────────────

        private bool TryGetUsableMarkerPose(string markerName, out Pose worldPose, out MarkerViewIssue issue)
        {
            worldPose = default;
            issue = MarkerViewIssue.None;

            if (_tracking.Status.Quality != TrackingQuality.Good)
            {
                issue = MarkerViewIssue.NotVisible;
                return false;
            }

            if (!_markers.TryGetMarkerPose(markerName, out worldPose))
            {
                issue = MarkerViewIssue.NotVisible;
                return false;
            }

            Vector3 cameraPos = _cameraWorldPose().position;
            float dist = Vector3.Distance(cameraPos, worldPose.position);

            if (dist > _settings.MaxDistanceMeters)
            {
                issue = MarkerViewIssue.TooFar;
                return false;
            }

            if (dist < _settings.MinDistanceMeters)
            {
                issue = MarkerViewIssue.TooClose;
                return false;
            }

            // Góc giữa pháp tuyến marker (pose.up) và hướng từ marker tới camera
            Vector3 toCamera = (cameraPos - worldPose.position);
            float lenSq = toCamera.x * toCamera.x + toCamera.y * toCamera.y + toCamera.z * toCamera.z;
            if (lenSq > 0f) toCamera /= Mathf.Sqrt(lenSq);
            Vector3 normal = worldPose.up; // rotation * Vector3.up
            float cosAngle = Vector3.Dot(normal, toCamera);
            float angleDeg = Mathf.Acos(Mathf.Clamp(cosAngle, -1f, 1f)) * Mathf.Rad2Deg;

            if (angleDeg > _settings.MaxViewAngleDegrees)
            {
                issue = MarkerViewIssue.TooOblique;
                return false;
            }

            return true;
        }

        // ── Quản lý sự kiện Changed ────────────────────────────────────────

        private void BeginChange() => _changeDepth++;

        private void EndChange()
        {
            _changeDepth--;
            if (_changeDepth == 0) SyncDetection();
            if (_changeDepth == 0 && _changePending && !_disposed)
            {
                _changePending = false;
                Changed?.Invoke();
            }
        }

        // Nhận diện ảnh tốn CPU suốt ván chơi, nên chỉ bật đúng lúc đang tìm hoặc lấy mẫu marker.
        private void SyncDetection()
        {
            bool needed = !_disposed
                && (_flow.Phase == CalibrationPhase.SearchingMarker
                    || (_flow.Phase == CalibrationPhase.Sampling && !_waitingForAnchor)
                    || _checkPhase != MarkerCheckPhase.Idle);
            if (needed == _detectingMarkers) return;
            _detectingMarkers = needed;
            if (needed) _markers.StartDetection();
            else _markers.StopDetection();
        }

        private void MarkChanged() => _changePending = true;

        private void RaisePhaseChanged(CalibrationPhase phase)
        {
            PhaseChanged?.Invoke(phase);
            MarkChanged();
        }

        private void UpdateViewIssue(MarkerViewIssue issue)
        {
            if (_viewIssue == issue) return;
            _viewIssue = issue;
            MarkChanged();
        }
    }
}
