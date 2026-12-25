// Các bài kiểm thử PlayMode chạy trong Editor với XR Simulation.
// Yêu cầu: scene ARSmokeTest.unity đã tồn tại tại Assets/_Project/Scenes/.
//
// XR được khởi tạo thủ công để tránh phụ thuộc vào ProjectSettings.
// Mỗi bài kiểm thử độc lập: tải scene mới và dọn dẹp hoàn toàn sau khi xong.

using System;
using System.Collections;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Management;
using UnityEngine.XR.Simulation;

#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Kiểm thử tích hợp PlayMode cho ARSmokeTest.unity với XR Simulation.
    /// </summary>
    [TestFixture]
    public class ARSmokeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/ARSmokeTest.unity";
        private const float TimeoutSeconds = 15f;

        // Trạng thái XR được thiết lập thủ công
        private XRManagerSettings _xrManager;
        private SimulationLoader _simulationLoader;
        private bool _xrInitialized;
        private bool _usesProjectLoader;

#if UNITY_EDITOR
        private XRGeneralSettings _savedXRGeneralSettings;
        private bool _savedInitManagerOnStart;
#endif

        // ---------------------------------------------------------------------------
        // Thiết lập / dọn dẹp XR
        // ---------------------------------------------------------------------------

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            SetupXR();
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            TeardownXR();
        }

        private void SetupXR()
        {
#if UNITY_EDITOR
            // Lưu trạng thái XRGeneralSettings hiện tại
            _savedXRGeneralSettings = XRGeneralSettings.Instance;
            if (_savedXRGeneralSettings != null)
                _savedInitManagerOnStart = _savedXRGeneralSettings.InitManagerOnStart;

            // Tắt tự khởi tạo để kiểm soát thủ công
            if (_savedXRGeneralSettings != null)
                _savedXRGeneralSettings.InitManagerOnStart = false;
#endif

            // Nếu project đã tự khởi tạo XR Simulation khi vào Play Mode thì dùng luôn,
            // không tạo loader thứ hai.
            var current = XRGeneralSettings.Instance;
            if (current != null && current.Manager != null && current.Manager.activeLoader is SimulationLoader)
            {
                _usesProjectLoader = true;
                return;
            }

            _xrManager = ScriptableObject.CreateInstance<XRManagerSettings>();
            _simulationLoader = ScriptableObject.CreateInstance<SimulationLoader>();

#pragma warning disable CS0618 // loaders đã deprecated nhưng là cách duy nhất không dùng AssetDatabase
            _xrManager.loaders.Add(_simulationLoader);
#pragma warning restore CS0618

            _xrManager.InitializeLoaderSync();
            if (_xrManager.activeLoader == null)
                return; // LoadScene() sẽ báo FAIL rõ ràng

            _xrManager.StartSubsystems();
            _xrInitialized = true;

#if UNITY_EDITOR
            // Gắn manager vào XRGeneralSettings để ARSession có thể dùng
            var generalSettings = ScriptableObject.CreateInstance<XRGeneralSettings>();
            generalSettings.Manager = _xrManager;
            generalSettings.InitManagerOnStart = false;
            XRGeneralSettings.Instance = generalSettings;
#endif
        }

        private void TeardownXR()
        {
            if (_xrInitialized)
            {
                _xrManager.StopSubsystems();
                _xrManager.DeinitializeLoader();
                _xrInitialized = false;
            }

            if (_xrManager != null)
            {
                UnityEngine.Object.DestroyImmediate(_xrManager);
                _xrManager = null;
            }

            if (_simulationLoader != null)
            {
                UnityEngine.Object.DestroyImmediate(_simulationLoader);
                _simulationLoader = null;
            }

#if UNITY_EDITOR
            // Khôi phục XRGeneralSettings
            if (XRGeneralSettings.Instance != null &&
                XRGeneralSettings.Instance != _savedXRGeneralSettings)
            {
                UnityEngine.Object.DestroyImmediate(XRGeneralSettings.Instance);
            }
            XRGeneralSettings.Instance = _savedXRGeneralSettings;
            if (_savedXRGeneralSettings != null)
                _savedXRGeneralSettings.InitManagerOnStart = _savedInitManagerOnStart;
#endif
        }

        // ---------------------------------------------------------------------------
        // Trợ giúp tải scene
        // ---------------------------------------------------------------------------

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            // Không khởi tạo được XR thì phải FAIL, không được bỏ qua: bỏ qua sẽ trông như đã đạt.
            Assert.IsTrue(_usesProjectLoader || _xrInitialized, "XR Simulation không khởi tạo được");

#if UNITY_EDITOR
            var loadParams = new LoadSceneParameters(LoadSceneMode.Single);
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, loadParams);
            while (!op.isDone)
                yield return null;
#else
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
#endif
            // Chờ một frame để MonoBehaviour Awake/Start chạy
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator UnloadScene()
        {
            // Tạo scene rỗng để giải phóng GameObjects của bài kiểm thử trước
            // (không dùng LoadScene vì scene trống chưa nằm trong Build Settings)
            var emptyScene = SceneManager.CreateScene("_TestCleanup");
            SceneManager.SetActiveScene(emptyScene);
            var testScene = SceneManager.GetSceneByName("ARSmokeTest");
            if (testScene.IsValid())
                yield return SceneManager.UnloadSceneAsync(testScene);
            yield return null;
        }

        // ---------------------------------------------------------------------------
        // Trợ giúp tìm UI
        // ---------------------------------------------------------------------------

        private static T FindInScene<T>() where T : Component =>
            UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

        private static Button FindButtonByLabel(Component root, string label)
        {
            var buttons = root.GetComponentsInChildren<Button>(true);
            foreach (var btn in buttons)
            {
                var tmp = btn.GetComponentInChildren<TMP_Text>(true);
                if (tmp != null && tmp.text.Trim() == label)
                    return btn;
            }
            return null;
        }

        private static IEnumerator WaitUntilOrTimeout(Func<bool> condition, float timeoutSec, string message)
        {
            float elapsed = 0f;
            while (!condition() && elapsed < timeoutSec)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsTrue(condition(), $"Hết thời gian ({timeoutSec}s): {message}");
        }

        // ---------------------------------------------------------------------------
        // Bài 1: Happy path – chấp nhận cảnh báo → chờ Running + Good tracking
        // ---------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator HappyPath_AcceptWarning_ReachesRunningAndGoodTracking()
        {
            LogAssert.ignoreFailingMessages = false;

            // Tìm SafetyWarningPanel
            var safetyPanel = FindInScene<SafetyWarningPanel>();
            Assert.IsNotNull(safetyPanel, "Không tìm thấy SafetyWarningPanel trong scene");

            // Tìm SessionStatusPanel để lấy IArSessionService
            var sessionPanel = FindInScene<SessionStatusPanel>();
            Assert.IsNotNull(sessionPanel, "Không tìm thấy SessionStatusPanel trong scene");

            // Tìm ARSessionManager để đọc phase
            var sessionManager = FindInScene<ARSessionManager>();
            Assert.IsNotNull(sessionManager, "Không tìm thấy ARSessionManager trong scene");

            // Trước khi chấp nhận: phase phải là NotStarted
            Assert.AreEqual(ArSessionPhase.NotStarted, sessionManager.Phase,
                "Phase phải là NotStarted trước khi chấp nhận cảnh báo an toàn");

            // Tìm nút chấp nhận – nút Button duy nhất bên trong SafetyWarningPanel
            var acceptBtn = safetyPanel.GetComponentInChildren<Button>(true);
            Assert.IsNotNull(acceptBtn, "Không tìm thấy nút chấp nhận trong SafetyWarningPanel");

            // Nhấn nút
            acceptBtn.onClick.Invoke();
            yield return null;

            // Chờ phase Running
            yield return WaitUntilOrTimeout(
                () => sessionManager.Phase == ArSessionPhase.Running,
                TimeoutSeconds,
                "ARSession phải đạt Running");

            Assert.AreEqual(SleepTimeout.NeverSleep, Screen.sleepTimeout,
                "Màn hình phải được giữ sáng khi AR đang chạy");

            // Tìm ARTrackingMonitor để kiểm tra tracking
            var trackingMonitor = FindInScene<ARTrackingMonitor>();
            Assert.IsNotNull(trackingMonitor, "Không tìm thấy ARTrackingMonitor trong scene");

            // Chờ Good tracking
            yield return WaitUntilOrTimeout(
                () => trackingMonitor.Status.Quality == TrackingQuality.Good,
                TimeoutSeconds,
                "Tracking phải đạt Good");

            // Kiểm tra văn bản trạng thái không rỗng
            var statusTexts = sessionPanel.GetComponentsInChildren<TMP_Text>(true);
            bool foundNonEmpty = false;
            foreach (var t in statusTexts)
            {
                if (!string.IsNullOrWhiteSpace(t.text))
                {
                    foundNonEmpty = true;
                    break;
                }
            }
            Assert.IsTrue(foundNonEmpty, "SessionStatusPanel phải hiển thị văn bản trạng thái");

            // Tắt component khi AR đang chạy thì phải trả lại chế độ tự tắt màn hình
            sessionManager.enabled = false;
            Assert.AreEqual(SleepTimeout.SystemSetting, Screen.sleepTimeout,
                "Màn hình phải trở về chế độ tự tắt khi ARSessionManager bị tắt");

            // Không cần kiểm tra log riêng: ignoreFailingMessages = false ở đầu bài nên
            // Test Framework tự đánh FAIL nếu có bất kỳ log Error/Exception nào.
        }

        // ---------------------------------------------------------------------------
        // Bài 2: Quyền camera bị từ chối rồi cấp – nút "Thử lại" hoạt động
        // ---------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Permission_DeniedThenGranted_RetryLeadsToRunning()
        {
            var sessionManager = FindInScene<ARSessionManager>();
            Assert.IsNotNull(sessionManager, "Không tìm thấy ARSessionManager trong scene");

            var safetyPanel = FindInScene<SafetyWarningPanel>();
            Assert.IsNotNull(safetyPanel, "Không tìm thấy SafetyWarningPanel trong scene");

            // Thiết lập quyền giả: Denied lần đầu
            var fakePerm = new StubCameraPermission(CameraPermissionResult.Denied);
            sessionManager.SetPermission(fakePerm);

            // Chấp nhận cảnh báo
            var acceptBtn = safetyPanel.GetComponentInChildren<Button>(true);
            Assert.IsNotNull(acceptBtn);
            acceptBtn.onClick.Invoke();
            yield return null;

            // Chờ Failed với lý do CameraPermissionDenied
            yield return WaitUntilOrTimeout(
                () => sessionManager.Phase == ArSessionPhase.Failed,
                TimeoutSeconds,
                "Phase phải đạt Failed(CameraPermissionDenied)");

            Assert.AreEqual(ArFailureReason.CameraPermissionDenied, sessionManager.FailureReason,
                "FailureReason phải là CameraPermissionDenied");

            // Tìm nút "Thử lại" trong SessionStatusPanel
            var sessionPanel = FindInScene<SessionStatusPanel>();
            Assert.IsNotNull(sessionPanel);

            var retryBtn = FindButtonByLabel(sessionPanel, "Thử lại");
            Assert.IsNotNull(retryBtn, "Nút 'Thử lại' phải hiển thị khi phase là Failed(CameraPermissionDenied)");
            Assert.IsTrue(retryBtn.gameObject.activeInHierarchy, "Nút 'Thử lại' phải hiển thị");

            // Cập nhật quyền giả → Granted cho lần thử tiếp theo
            fakePerm.Result = CameraPermissionResult.Granted;

            // Nhấn "Thử lại"
            retryBtn.onClick.Invoke();
            yield return null;

            // Chờ Running
            yield return WaitUntilOrTimeout(
                () => sessionManager.Phase == ArSessionPhase.Running,
                TimeoutSeconds,
                "ARSession phải đạt Running sau khi thử lại với quyền Granted");
        }

        // ---------------------------------------------------------------------------
        // Bài 3: Quyền bị chặn – hiện "Mở Cài đặt", ẩn "Thử lại"
        // ---------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Permission_Blocked_ShowsSettingsButtonHidesRetry()
        {
            var sessionManager = FindInScene<ARSessionManager>();
            Assert.IsNotNull(sessionManager, "Không tìm thấy ARSessionManager trong scene");

            var safetyPanel = FindInScene<SafetyWarningPanel>();
            Assert.IsNotNull(safetyPanel, "Không tìm thấy SafetyWarningPanel trong scene");

            // Thiết lập quyền giả: Blocked
            var fakePerm = new StubCameraPermission(CameraPermissionResult.Blocked);
            sessionManager.SetPermission(fakePerm);

            // Luồng này không đi qua Starting nên phải đặt sẵn NeverSleep,
            // nếu không phép kiểm tra SystemSetting bên dưới sẽ luôn đúng.
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // Chấp nhận cảnh báo
            var acceptBtn = safetyPanel.GetComponentInChildren<Button>(true);
            Assert.IsNotNull(acceptBtn);
            acceptBtn.onClick.Invoke();
            yield return null;

            // Chờ Failed với lý do CameraPermissionBlocked
            yield return WaitUntilOrTimeout(
                () => sessionManager.Phase == ArSessionPhase.Failed,
                TimeoutSeconds,
                "Phase phải đạt Failed(CameraPermissionBlocked)");

            Assert.AreEqual(ArFailureReason.CameraPermissionBlocked, sessionManager.FailureReason,
                "FailureReason phải là CameraPermissionBlocked");

            Assert.AreEqual(SleepTimeout.SystemSetting, Screen.sleepTimeout,
                "Màn hình phải trở về chế độ tự tắt khi AR không chạy");

            // Chờ một frame để UI cập nhật
            yield return null;

            var sessionPanel = FindInScene<SessionStatusPanel>();
            Assert.IsNotNull(sessionPanel);

            // "Mở Cài đặt" phải hiển thị
            var settingsBtn = FindButtonByLabel(sessionPanel, "Mở Cài đặt");
            Assert.IsNotNull(settingsBtn, "Nút 'Mở Cài đặt' phải xuất hiện khi quyền bị chặn");
            Assert.IsTrue(settingsBtn.gameObject.activeInHierarchy,
                "Nút 'Mở Cài đặt' phải hiển thị (activeInHierarchy)");

            // "Thử lại" phải ẩn hoặc không tồn tại
            var retryBtn = FindButtonByLabel(sessionPanel, "Thử lại");
            bool retryHidden = retryBtn == null || !retryBtn.gameObject.activeInHierarchy;
            Assert.IsTrue(retryHidden,
                "Nút 'Thử lại' phải ẩn khi quyền camera bị chặn");
        }

        // ---------------------------------------------------------------------------
        // Stub quyền camera để kiểm thử
        // ---------------------------------------------------------------------------

        private sealed class StubCameraPermission : ICameraPermission
        {
            public CameraPermissionResult Result;

            public StubCameraPermission(CameraPermissionResult result)
            {
                Result = result;
            }

            public bool IsGranted => Result == CameraPermissionResult.Granted;

            public void Request(Action<CameraPermissionResult> onCompleted)
            {
                onCompleted?.Invoke(Result);
            }
        }
    }
}
