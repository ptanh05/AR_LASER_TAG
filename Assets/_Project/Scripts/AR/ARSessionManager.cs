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

        // Cờ dừng coroutine khi component bị vô hiệu hoá hoặc bị huỷ
        private bool _active;

        // ── IArSessionService ───────────────────────────────────────────────

        public ArSessionPhase Phase => _flow.Phase;
        public ArFailureReason FailureReason => _flow.FailureReason;
        public event Action<ArSessionPhase> PhaseChanged;

        public void Begin()
        {
            if (!_flow.TryBegin()) return;
            _active = true;
            StartCoroutine(RunFlow());
        }

        public void Retry()
        {
            if (_flow.Phase != ArSessionPhase.Failed) return;
            // Vô hiệu hoá ARSession trước khi thử lại để đặt lại trạng thái tĩnh
            if (_session != null) _session.enabled = false;
            _active = true;
            _flow.TryRetry();
            StartCoroutine(RunFlow());
        }

        // ── Inject cho kiểm thử ────────────────────────────────────────────

        /// <summary>Thay thế <see cref="ICameraPermission"/> trước khi gọi Begin (dùng cho test).</summary>
        public void SetPermission(ICameraPermission permission)
        {
            _permission = permission ?? throw new ArgumentNullException(nameof(permission));
        }

        // ── Unity lifecycle ────────────────────────────────────────────────

        private void Awake()
        {
            _flow.PhaseChanged += OnFlowPhaseChanged;

            // Chúng ta tự điều khiển cài đặt; không để ARSession tự cài
            if (_session != null) _session.attemptUpdate = false;

            _permission = CreateDefaultPermission();
        }

        private void OnDisable()
        {
            _active = false;
            StopAllCoroutines();
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        private void OnDestroy()
        {
            _active = false;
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

        private void TryRetryIfPermissionNowGranted()
        {
            if (_flow.Phase == ArSessionPhase.Failed &&
                _flow.FailureReason == ArFailureReason.CameraPermissionBlocked &&
                _permission.IsGranted)
            {
                Retry();
            }
        }

        private IEnumerator RunFlow()
        {
            // Bước 1: kiểm tra thiết bị có hỗ trợ AR không
            yield return ARSession.CheckAvailability();
            if (!_active) yield break;

            var arState = ARSession.state;
            bool supported = arState != ARSessionState.Unsupported &&
                             arState != ARSessionState.None;
            bool needsInstall = arState == ARSessionState.NeedsInstall;

            _flow.ReportSupport(supported, needsInstall);
            if (_flow.Phase == ArSessionPhase.Failed || !_active) yield break;

            // Bước 2: cài dịch vụ AR nếu cần
            if (needsInstall)
            {
                yield return ARSession.Install();
                if (!_active) yield break;

                bool installed = ARSession.state == ARSessionState.Ready;
                _flow.ReportInstallResult(installed);
                if (_flow.Phase == ArSessionPhase.Failed || !_active) yield break;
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
                if (!_active) yield break;
                yield return null;
            }

            if (!_active) yield break;

            _flow.ReportPermission(permResult);
            if (_flow.Phase == ArSessionPhase.Failed || !_active) yield break;

            // Bước 4: bật ARSession, chờ cho đến khi chạy hoặc hết timeout
            if (_session != null) _session.enabled = true;

            float elapsed = 0f;
            while (_flow.Phase == ArSessionPhase.Starting)
            {
                if (!_active) yield break;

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
