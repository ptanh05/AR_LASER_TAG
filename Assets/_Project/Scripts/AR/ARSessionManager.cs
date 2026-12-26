using System;
using System.Collections;
using ARLaserTag.Core;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Điều phối vòng đời phiên AR: kiểm tra thiết bị → cài dịch vụ → xin quyền camera →
    /// bật ARSession. Triển khai <see cref="IArSessionService"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ARSessionManager : MonoBehaviour, IArSessionService
    {
        [SerializeField] private ARSession _session;
        [SerializeField] private ArTrackingSettings _settings;

        private readonly ArSessionFlow _flow = new ArSessionFlow();
        private ICameraPermission _permission;

        // Số thứ tự của lần chạy hiện tại. Tắt component hoặc chạy lại sẽ tăng số này,
        // nên lần chạy cũ tự nhận ra mình đã hết hiệu lực và dừng.
        private int _runId;

        // ── IArSessionService ───────────────────────────────────────────────

        public ArSessionPhase Phase => _flow.Phase;
        public ArFailureReason FailureReason => _flow.FailureReason;
        public event Action<ArSessionPhase> PhaseChanged;

        /// <summary>Số giây ở menu trước khi phiên AR nghỉ.</summary>
        public float MenuIdleRestSeconds => _settings != null ? _settings.MenuIdleRestSeconds : 60f;

        /// <summary>
        /// Nghỉ: tắt camera AR và trả timeout màn hình về mặc định hệ thống.
        /// Chỉ có tác dụng khi pha đang là <see cref="ArSessionPhase.Running"/> và component đang bật.
        /// Pha không thay đổi — không cần xin quyền lại khi thức dậy.
        /// </summary>
        public void Rest()
        {
            if (!isActiveAndEnabled || _flow.Phase != ArSessionPhase.Running) return;
            if (_session != null) _session.enabled = false;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            Debug.Log("[ARLT] Phiên AR nghỉ (menu không hoạt động)");
        }

        /// <summary>
        /// Thức: bật lại camera AR và giữ màn hình sáng.
        /// Chỉ có tác dụng khi pha đang là <see cref="ArSessionPhase.Running"/> và component đang bật.
        /// Hệ thống tự đặt lại sân (cùng cơ chế như khi ứng dụng trở lại từ nền).
        /// </summary>
        public void Wake()
        {
            if (!isActiveAndEnabled || _flow.Phase != ArSessionPhase.Running) return;
            if (_session != null) _session.enabled = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Debug.Log("[ARLT] Phiên AR thức dậy");
        }

        public void Begin()
        {
            // Kiểm tra pha trước khi tăng số: Begin() gọi thừa không được làm dừng lần chạy hiện tại.
            if (!isActiveAndEnabled || _flow.Phase != ArSessionPhase.NotStarted) return;
            int run = ++_runId;
            if (_flow.TryBegin()) StartRun(run);
        }

        public void Retry()
        {
            if (!isActiveAndEnabled || _flow.Phase != ArSessionPhase.Failed) return;
            // Vô hiệu hoá ARSession trước khi thử lại để đặt lại trạng thái tĩnh
            if (_session != null) _session.enabled = false;
            int run = ++_runId;
            if (_flow.TryRetry()) StartRun(run);
        }

        // ── Inject cho kiểm thử ────────────────────────────────────────────

        /// <summary>Thay thế <see cref="ICameraPermission"/> trước khi gọi Begin (dùng cho test).</summary>
        public void SetPermission(ICameraPermission permission)
        {
            _permission = permission ?? throw new ArgumentNullException(nameof(permission));
        }

        internal bool HasGyroscope { get; set; }

        // ── Unity lifecycle ────────────────────────────────────────────────

        private void Awake()
        {
            _flow.PhaseChanged += OnFlowPhaseChanged;

            // Chúng ta tự điều khiển cài đặt; không để ARSession tự cài
            if (_session != null) _session.attemptUpdate = false;

            _permission = CreateDefaultPermission();
            HasGyroscope = DetectGyroscope();
        }

        private void OnDisable()
        {
            _runId++;
            StopAllCoroutines();
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            if (_session != null) _session.enabled = false;
            // Trả flow về NotStarted để Begin() có thể gọi lại sau khi bật lại component.
            _flow.Stop();
        }

        private void OnDestroy()
        {
            _runId++;
            _flow.PhaseChanged -= OnFlowPhaseChanged;
        }

        /// <summary>
        /// Khi ứng dụng lấy lại focus, kiểm tra xem người dùng đã cấp quyền trong
        /// Cài đặt chưa và tự động thử lại nếu có.
        /// </summary>
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) return;
            TryRetryIfPermissionNowGranted();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) return;
            TryRetryIfPermissionNowGranted();
        }

        // ── Nội bộ ────────────────────────────────────────────────────────

        private static ICameraPermission CreateDefaultPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidCameraPermission();
#else
            return new AlwaysGrantedCameraPermission();
#endif
        }

        // XR Simulation trên máy tính không cần con quay hồi chuyển.
        private static bool DetectGyroscope()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return SystemInfo.supportsGyroscope;
#else
            return true;
#endif
        }

        private void TryRetryIfPermissionNowGranted()
        {
            if (_flow.Phase == ArSessionPhase.Failed &&
                _flow.FailureReason == ArFailureReason.CameraPermissionBlocked &&
                _permission.IsGranted)
            {
                Retry();
            }
        }

        private void StartRun(int run)
        {
            // Nơi nghe PhaseChanged có thể đã tắt component hoặc chạy lại ngay trong sự kiện.
            if (run == _runId) StartCoroutine(RunFlow(run));
        }

        private IEnumerator RunFlow(int run)
        {
            // Bước 1: kiểm tra thiết bị có hỗ trợ AR không
            var check = DetachedRoutine.Start(ARSession.CheckAvailability());
            // Luôn chờ ít nhất một khung hình để Begin() không chạy dồn nhiều pha trong cùng một lời gọi.
            do yield return null; while (!check.IsDone);
            if (run != _runId) yield break;

            if (check.Error != null)
            {
                _flow.ReportFailure(ArFailureReason.Unknown);
                yield break;
            }

            var arState = ARSession.state;
            bool supported = ArSupportCheck.IsSupported(arState, HasGyroscope);
            bool needsInstall = ArSupportCheck.NeedsInstall(arState);
            Debug.Log($"[ARLT] Kiểm tra AR: {arState}, con quay hồi chuyển: {(HasGyroscope ? "có" : "không")}");

            _flow.ReportSupport(supported, needsInstall);
            if (_flow.Phase == ArSessionPhase.Failed || run != _runId) yield break;

            // Bước 2: cài dịch vụ AR nếu cần
            if (needsInstall)
            {
                var install = DetachedRoutine.Start(ARSession.Install());
                while (!install.IsDone) yield return null;
                if (run != _runId) yield break;

                bool installed = install.Error == null && ARSession.state == ARSessionState.Ready;
                _flow.ReportInstallResult(installed);
                if (_flow.Phase == ArSessionPhase.Failed || run != _runId) yield break;
            }

            // Bước 3: xin quyền camera
            CameraPermissionResult permResult = CameraPermissionResult.Denied;
            bool permDone = false;

            _permission.Request(result =>
            {
                permResult = result;
                permDone = true;
            });

            while (!permDone)
            {
                if (run != _runId) yield break;
                yield return null;
            }

            if (run != _runId) yield break;

            _flow.ReportPermission(permResult);
            if (_flow.Phase == ArSessionPhase.Failed || run != _runId) yield break;

            // Bước 4: bật ARSession, chờ cho đến khi chạy hoặc hết timeout
            if (_session != null) _session.enabled = true;

            float elapsed = 0f;
            while (_flow.Phase == ArSessionPhase.Starting)
            {
                if (run != _runId) yield break;

                var state = ARSession.state;
                if (state == ARSessionState.SessionInitializing ||
                    state == ARSessionState.SessionTracking)
                {
                    _flow.ReportRunning();
                    break;
                }

                elapsed += Time.unscaledDeltaTime;
                if (elapsed >= _settings.SessionStartTimeoutSeconds)
                {
                    _flow.ReportFailure(ArFailureReason.Unknown);
                    break;
                }

                yield return null;
            }
        }

        private void OnFlowPhaseChanged(ArSessionPhase phase)
        {
            Debug.Log($"[ARLT] Pha thay đổi: {phase} (lý do: {_flow.FailureReason})");

            // Người chơi cầm máy ngắm mà không chạm màn hình, nên hệ thống sẽ tự khoá máy nếu không giữ sáng.
            bool arActive = phase == ArSessionPhase.Starting || phase == ArSessionPhase.Running;
            Screen.sleepTimeout = arActive ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;

            PhaseChanged?.Invoke(phase);
        }
    }
}
