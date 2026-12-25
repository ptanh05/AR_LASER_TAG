using System;
using ARLaserTag.Core;
using ARLaserTag.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Hiển thị trạng thái phiên AR, tracking, chẩn đoán kỹ thuật và các nút hành động.
    /// Phần chẩn đoán bật tắt riêng, vì xem được cả khi đang bắn.
    /// </summary>
    public sealed class SessionStatusPanel : MonoBehaviour
    {
        [SerializeField] GameObject _content;
        [SerializeField] TMP_Text _statusText;
        [SerializeField] TMP_Text _diagnosticsText;
        [SerializeField] Button _retryButton;
        [SerializeField] Button _openSettingsButton;
        [SerializeField] Button _homeButton;

        // arCamera được truyền vào lúc Setup để tránh tham chiếu tuần hoàn trong scene.
        Transform _arCamera;
        IArSessionService _sessionService;
        ITrackingMonitor _trackingMonitor;
        FrameRateCounter _fpsCounter;

        // Làm mới chẩn đoán tối đa 4 lần/giây.
        const float k_DiagInterval = 0.25f;
        float _diagTimer;

        /// <summary>Người chơi muốn rời phần đặt sân và về trang chủ.</summary>
        public event Action HomeRequested;

        /// <summary>
        /// Gọi một lần sau khi người dùng chấp nhận cảnh báo an toàn.
        /// Nhận interface thay vì class cụ thể để dễ kiểm thử.
        /// </summary>
        public void Setup(IArSessionService sessionService, ITrackingMonitor trackingMonitor, Transform arCamera)
        {
            _sessionService = sessionService;
            _trackingMonitor = trackingMonitor;
            _arCamera = arCamera;
            _fpsCounter = new FrameRateCounter(1f);

            _sessionService.PhaseChanged += OnPhaseChanged;
            _trackingMonitor.StatusChanged += OnTrackingChanged;

            _retryButton.onClick.AddListener(OnRetry);
            _openSettingsButton.onClick.AddListener(OnOpenSettings);
            _homeButton.onClick.AddListener(() => HomeRequested?.Invoke());

            RefreshStatus();
            gameObject.SetActive(true);
        }

        public void SetOpen(bool open) => _content.SetActive(open);

        public void ShowDiagnostics(bool visible) => _diagnosticsText.gameObject.SetActive(visible);

        void OnDestroy()
        {
            if (_sessionService != null)
                _sessionService.PhaseChanged -= OnPhaseChanged;
            if (_trackingMonitor != null)
                _trackingMonitor.StatusChanged -= OnTrackingChanged;
        }

        void Update()
        {
            if (_fpsCounter == null) return;
            _fpsCounter.Tick(Time.unscaledDeltaTime);
            _diagTimer -= Time.unscaledDeltaTime;
            if (_diagTimer <= 0f)
            {
                _diagTimer = k_DiagInterval;
                RefreshDiagnostics();
            }
        }

        void OnPhaseChanged(ArSessionPhase _) => RefreshStatus();
        void OnTrackingChanged(TrackingStatus _) => RefreshStatus();

        void RefreshStatus()
        {
            if (_sessionService == null) return;

            var phase = _sessionService.Phase;
            var reason = _sessionService.FailureReason;
            var tracking = _trackingMonitor != null
                ? _trackingMonitor.Status
                : TrackingStatus.NotAvailable;

            string text = phase == ArSessionPhase.Running
                ? ArStatusText.ForTracking(tracking)
                : ArStatusText.ForPhase(phase, reason);

            if (_statusText != null)
                _statusText.text = text;

            // "Thử lại": chỉ khi Failed và không phải hai trường hợp không thể retry
            bool showRetry = phase == ArSessionPhase.Failed
                && reason != ArFailureReason.DeviceNotSupported
                && reason != ArFailureReason.CameraPermissionBlocked;

            // "Mở Cài đặt": chỉ khi quyền bị chặn ở cấp hệ thống
            bool showSettings = phase == ArSessionPhase.Failed
                && reason == ArFailureReason.CameraPermissionBlocked;

            if (_retryButton != null)
                _retryButton.gameObject.SetActive(showRetry);
            if (_openSettingsButton != null)
                _openSettingsButton.gameObject.SetActive(showSettings);
        }

        void RefreshDiagnostics()
        {
            if (!_diagnosticsText.gameObject.activeInHierarchy) return;

            var pos = _arCamera != null ? _arCamera.position : Vector3.zero;
            float fps = _fpsCounter != null ? _fpsCounter.FramesPerSecond : 0f;
            _diagnosticsText.text =
                ArStatusText.Diagnostics(pos, fps, SystemInfo.graphicsDeviceType.ToString());
        }

        void OnRetry() => _sessionService?.Retry();

        void OnOpenSettings()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            OpenAndroidAppSettings();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // Mở trang cài đặt của ứng dụng này trên Android.
        static void OpenAndroidAppSettings()
        {
            using (var intent = new AndroidJavaObject("android.content.Intent"))
            {
                // setAction/setData trả về chính Intent; phải gọi bản có kiểu trả về rồi giải phóng tham chiếu.
                using (intent.Call<AndroidJavaObject>(
                    "setAction", "android.settings.APPLICATION_DETAILS_SETTINGS")) { }

                using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                using (var uri = uriClass.CallStatic<AndroidJavaObject>(
                    "parse", "package:" + Application.identifier))
                {
                    using (intent.Call<AndroidJavaObject>("setData", uri)) { }
                }

                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    activity.Call("startActivity", intent);
                }
            }
        }
#endif
    }
}
