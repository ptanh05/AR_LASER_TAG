// Bài kiểm thử PlayMode cho luồng căn chỉnh sân đấu (Milestone M2).
// Chạy trong Editor với XR Simulation, dùng môi trường MarkerRoom.prefab.
//
// Điều khiển camera: tắt SimulationCameraPoseProvider (input dừng lại) rồi đặt pose trực tiếp,
// giống cách package AR Foundation tự kiểm thử (SimulationImageTrackingTests.cs).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using NUnit.Framework;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Simulation;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Kiểm thử tích hợp PlayMode cho căn chỉnh sân bằng marker A và đo marker B.
    /// Dùng môi trường MarkerRoom.prefab với XR Simulation.
    /// </summary>
    [TestFixture]
    public class ArenaCalibrationTests
    {
        private const string k_ScenePath = "Assets/_Project/Scenes/ARSmokeTest.unity";
        private const string k_MarkerRoomPrefabPath =
            "Assets/_Project/Tests/PlayMode/Environments/MarkerRoom.prefab";

        // Vị trí và góc xoay của marker A phải khớp với MarkerRoomBuilder
        private static readonly Vector3 k_MarkerAPos = new Vector3(0.7f, 0.002f, 0.4f);
        private const float k_MarkerAYaw = 30f;
        private const float k_MarkerBDistanceMeters = 5f;

        // Thời gian chờ tối đa cho mỗi bước (giây)
        private const float k_TimeoutScene = 5f;
        private const float k_TimeoutRunning = 20f;
        private const float k_TimeoutTracking = 15f;
        private const float k_TimeoutPlane = 15f;
        private const float k_TimeoutCalibration = 30f;
        private const float k_TimeoutCheck = 30f;
        private const float k_TimeoutPhase = 10f;

        // Độ chính xác kiểm tra (phải khớp với spec)
        private const float k_MaxPositionErrorMeters = 0.01f; // 1 cm
        private const float k_MaxYawErrorDegrees = 0.5f;
        private const float k_MaxCheckErrorMeters = 0.02f; // 2 cm
        private const float k_DisplacedLateralMeters = 0.15f; // Phải lớn hơn MaxCheckErrorMeters (10 cm)
        private const float k_DisplacedTolerance = 0.02f; // ±2 cm

        // Camera đặt cách marker bao nhiêu mét theo hướng normal (up = +Y)
        private const float k_CameraHeightAboveMarker = 1.0f;

        private readonly XrSimulationFixture _fixture = new XrSimulationFixture();

        // ---------------------------------------------------------------------------
        // Chuẩn bị / dọn từng bài. Môi trường giả lập được tạo khi phiên AR chạy lần đầu và bị gỡ
        // khi bài sau tải lại scene, nên phải khởi tạo lại XR cho mỗi bài chứ không dùng chung.
        // ---------------------------------------------------------------------------

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_MarkerRoomPrefabPath);
            Assert.IsNotNull(prefab,
                $"[ARLT] Không tìm thấy prefab MarkerRoom tại '{k_MarkerRoomPrefabPath}'. " +
                "Hãy chạy 'AR Laser Tag → Tạo phòng thử marker' trong Editor trước.");

            _fixture.SetUp(prefab);
#else
            _fixture.SetUp();
#endif
            Assert.IsTrue(_fixture.XrIsReady,
                "[ARLT] XR Simulation không khởi tạo được – không thể tải scene.");

#if UNITY_EDITOR
            var loadParams = new LoadSceneParameters(LoadSceneMode.Single);
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(k_ScenePath, loadParams);
            while (!op.isDone)
                yield return null;
#else
            yield return SceneManager.LoadSceneAsync(k_ScenePath, LoadSceneMode.Single);
#endif
            yield return null; // Chờ Awake/Start
        }

        [UnityTearDown]
        public IEnumerator UnloadScene()
        {
            var empty = SceneManager.CreateScene("_CalibTestCleanup");
            SceneManager.SetActiveScene(empty);
            var testScene = SceneManager.GetSceneByName("ARSmokeTest");
            if (testScene.IsValid())
                yield return SceneManager.UnloadSceneAsync(testScene);
            yield return null;

            _fixture.TearDown();
            yield return null; // Chờ scene môi trường giả lập được gỡ
        }

        // ---------------------------------------------------------------------------
        // Trợ giúp dùng chung
        // ---------------------------------------------------------------------------

        private static T FindInScene<T>() where T : Component =>
            UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

        private static Button FindButtonByLabel(Component root, string label)
        {
            foreach (var btn in root.GetComponentsInChildren<Button>(true))
            {
                var tmp = btn.GetComponentInChildren<TMP_Text>(true);
                if (tmp != null && tmp.text?.Trim() == label)
                    return btn;
            }
            return null;
        }

        // Duyệt từng scene như chính bộ giả lập, vì phòng thử nằm trong một scene riêng tạo lúc chạy.
        private static SimulatedTrackedImage FindSimulatedMarker(string objectName)
        {
            var seen = new List<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                seen.Add($"scene '{scene.name}' (đã tải: {scene.isLoaded})");
                if (!scene.isLoaded) continue;

                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var image in root.GetComponentsInChildren<SimulatedTrackedImage>(true))
                    {
                        if (image.name == objectName) return image;
                        seen.Add($"ảnh '{image.name}'");
                    }
                }
            }

            Assert.Fail($"[ARLT] Không tìm thấy '{objectName}' trong phòng giả lập. Đã thấy: {string.Join(", ", seen)}");
            return null;
        }

        private static IEnumerator WaitUntilOrFail(Func<bool> condition, float timeoutSec, string message)
        {
            float elapsed = 0f;
            while (!condition() && elapsed < timeoutSec)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsTrue(condition(), $"[ARLT] Hết thời gian ({timeoutSec}s): {message}");
        }

        private static void AssertPanelShows(CalibrationPanel panel, string expected)
        {
            var shown = new List<string>();
            foreach (var text in panel.GetComponentsInChildren<TMP_Text>(false))
                shown.Add(text.text);
            StringAssert.Contains(expected, string.Join("\n", shown));
        }

        // ── Điều khiển camera qua P/Invoke (giống package's SimulationImageTrackingTests) ──

        [DllImport("XRSimulationSubsystem",
            EntryPoint = "XRSimulationSubsystem_SetCameraPose")]
        private static extern void SetSimulationCameraPose(
            float px, float py, float pz,
            float rx, float ry, float rz, float rw);

        /// <summary>
        /// Tắt SimulationCameraPoseProvider (dừng xử lý input) rồi đặt pose camera mới.
        /// XROrigin.CameraYOffset được đặt về 0 để vị trí camera thế giới = pose được truyền vào.
        /// </summary>
        private static IEnumerator SetCameraWorldPose(Vector3 worldPos, Quaternion worldRot)
        {
            var xrOrigin = FindInScene<XROrigin>();
            Assert.IsNotNull(xrOrigin, "[ARLT] Không tìm thấy XROrigin.");
            xrOrigin.CameraYOffset = 0f;

            // Chỉ tắt component, không tắt GameObject vì subsystem vẫn cần nó.
            var poseProvider = FindInScene<SimulationCameraPoseProvider>();
            Assert.IsNotNull(poseProvider, "[ARLT] Không tìm thấy SimulationCameraPoseProvider.");
            poseProvider.enabled = false;

            // Bộ quét mặt phẳng dùng transform này; camera AR nhận pose qua hàm native bên dưới.
            poseProvider.transform.SetPositionAndRotation(worldPos, worldRot);
            SetSimulationCameraPose(
                worldPos.x, worldPos.y, worldPos.z,
                worldRot.x, worldRot.y, worldRot.z, worldRot.w);

            // Chờ 2 frame để XR subsystem cập nhật pose camera
            yield return null;
            yield return null;

            Assert.Less(Vector3.Distance(worldPos, xrOrigin.Camera.transform.position), 0.001f,
                "[ARLT] Camera AR phải tới đúng vị trí đã đặt.");
        }

        /// <summary>Camera nhìn thẳng xuống từ trên marker.</summary>
        private static IEnumerator MoveAboveMarker(Vector3 markerWorldPos)
        {
            var camPos = markerWorldPos + new Vector3(0f, k_CameraHeightAboveMarker, 0f);
            // Nhìn xuống: forward = -up. Dùng (0,0,1) làm up để tránh gimbal lock.
            var camRot = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            yield return SetCameraWorldPose(camPos, camRot);
        }

        // ── Chấp nhận cảnh báo an toàn và chờ Running ──────────────────────────

        private static IEnumerator AcceptWarningAndWaitForRunning(ARSessionManager sessionManager)
        {
            var safetyPanel = FindInScene<SafetyWarningPanel>();
            Assert.IsNotNull(safetyPanel,
                "[ARLT] Không tìm thấy SafetyWarningPanel trong scene.");

            var acceptBtn = safetyPanel.GetComponentInChildren<Button>(true);
            Assert.IsNotNull(acceptBtn,
                "[ARLT] Không tìm thấy nút chấp nhận trong SafetyWarningPanel.");

            acceptBtn.onClick.Invoke();
            yield return null;

            yield return WaitUntilOrFail(
                () => sessionManager.Phase == ArSessionPhase.Running,
                k_TimeoutRunning,
                "ARSession phải đạt phase Running sau khi chấp nhận cảnh báo");
        }

        // ---------------------------------------------------------------------------
        // Bài 1: Căn chỉnh marker A, ArenaFrame khớp trong 1 cm và 0,5°
        // ---------------------------------------------------------------------------

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator Calibration_MarkerA_ReachesCalibrated_ArenaFrameMatchesMarker()
        {
            LogAssert.ignoreFailingMessages = false;

            var sessionManager = FindInScene<ARSessionManager>();
            Assert.IsNotNull(sessionManager, "[ARLT] Không tìm thấy ARSessionManager trong scene.");

            var trackingMonitor = FindInScene<ARTrackingMonitor>();
            Assert.IsNotNull(trackingMonitor, "[ARLT] Không tìm thấy ARTrackingMonitor trong scene.");

            var calibBehaviour = FindInScene<ArenaCalibrationBehaviour>();
            Assert.IsNotNull(calibBehaviour, "[ARLT] Không tìm thấy ArenaCalibrationBehaviour trong scene.");

            var planeDetector = FindInScene<ArPlaneDetector>();
            Assert.IsNotNull(planeDetector, "[ARLT] Không tìm thấy ArPlaneDetector trong scene.");

            var calibPanel = FindInScene<CalibrationPanel>();
            Assert.IsNotNull(calibPanel, "[ARLT] Không tìm thấy CalibrationPanel trong scene.");

            yield return AcceptWarningAndWaitForRunning(sessionManager);

            // Chờ tracking tốt
            yield return WaitUntilOrFail(
                () => trackingMonitor.Status.Quality == TrackingQuality.Good,
                k_TimeoutTracking,
                "Tracking phải đạt Good trước khi căn chỉnh");

            // Di chuyển camera nhìn xuống sàn để phát hiện mặt phẳng
            yield return MoveAboveMarker(k_MarkerAPos);

            yield return WaitUntilOrFail(
                () => planeDetector.HorizontalPlaneCount > 0,
                k_TimeoutPlane,
                "Phải phát hiện ít nhất một mặt phẳng ngang trên sàn");

            // Bấm nút "Bắt đầu căn chỉnh"
            var startBtn = FindButtonByLabel(calibPanel, "Bắt đầu căn chỉnh");
            Assert.IsNotNull(startBtn,
                "[ARLT] Không tìm thấy nút 'Bắt đầu căn chỉnh' (phase NotStarted yêu cầu nút này).");
            Assert.IsTrue(startBtn.gameObject.activeInHierarchy,
                "[ARLT] Nút 'Bắt đầu căn chỉnh' phải hiển thị ở phase NotStarted.");

            startBtn.onClick.Invoke();
            yield return null;

            // Camera đã ở trên marker A – chờ Calibrated
            yield return WaitUntilOrFail(
                () => calibBehaviour.Calibration.Phase == CalibrationPhase.Calibrated,
                k_TimeoutCalibration,
                "Phase phải đạt Calibrated sau khi quét marker A");

            // Kiểm tra ArenaFrame: origin phải cách marker A ≤ 1 cm, yaw ≤ 0,5°
            var frame = calibBehaviour.Arena.Frame;
            float posErr = Vector3.Distance(frame.Origin, k_MarkerAPos);
            Assert.IsTrue(posErr <= k_MaxPositionErrorMeters,
                $"[ARLT] Vị trí gốc sân lệch {posErr * 100f:F1} cm so với marker A " +
                $"(giới hạn {k_MaxPositionErrorMeters * 100f:F0} cm).");

            float yawErr = Mathf.Abs(Mathf.DeltaAngle(frame.YawDegrees, k_MarkerAYaw));
            Assert.IsTrue(yawErr <= k_MaxYawErrorDegrees,
                $"[ARLT] Góc xoay sân lệch {yawErr:F2}° so với marker A " +
                $"(giới hạn {k_MaxYawErrorDegrees}°).");
        }

        // ---------------------------------------------------------------------------
        // Bài 2: Đo marker B – sai số vị trí < 2 cm
        // ---------------------------------------------------------------------------

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator CalibrationCheck_MarkerB_ErrorWithin2cm()
        {
            LogAssert.ignoreFailingMessages = false;

            var sessionManager = FindInScene<ARSessionManager>();
            Assert.IsNotNull(sessionManager, "[ARLT] Không tìm thấy ARSessionManager.");

            var trackingMonitor = FindInScene<ARTrackingMonitor>();
            var calibBehaviour = FindInScene<ArenaCalibrationBehaviour>();
            var calibPanel = FindInScene<CalibrationPanel>();

            Assert.IsNotNull(trackingMonitor, "[ARLT] Không tìm thấy ARTrackingMonitor.");
            Assert.IsNotNull(calibBehaviour, "[ARLT] Không tìm thấy ArenaCalibrationBehaviour.");
            Assert.IsNotNull(calibPanel, "[ARLT] Không tìm thấy CalibrationPanel.");

            yield return AcceptWarningAndWaitForRunning(sessionManager);

            yield return WaitUntilOrFail(
                () => trackingMonitor.Status.Quality == TrackingQuality.Good,
                k_TimeoutTracking,
                "Tracking phải tốt trước khi căn chỉnh");

            // ── Bước 1: Căn chỉnh bằng marker A ──
            yield return MoveAboveMarker(k_MarkerAPos);

            var startBtn = FindButtonByLabel(calibPanel, "Bắt đầu căn chỉnh");
            Assert.IsNotNull(startBtn, "[ARLT] Không tìm thấy nút 'Bắt đầu căn chỉnh'.");
            startBtn.onClick.Invoke();
            yield return null;

            yield return WaitUntilOrFail(
                () => calibBehaviour.Calibration.Phase == CalibrationPhase.Calibrated,
                k_TimeoutCalibration,
                "Phase phải đạt Calibrated");

            // ── Bước 2: Di chuyển lên trên marker B ──
            var markerAYawRot = Quaternion.Euler(0f, k_MarkerAYaw, 0f);
            var markerBForward = markerAYawRot * Vector3.forward;
            var markerBWorldPos = k_MarkerAPos + markerBForward * k_MarkerBDistanceMeters;
            markerBWorldPos.y = k_MarkerAPos.y;

            yield return MoveAboveMarker(markerBWorldPos);

            // ── Bước 3: Bấm nút kiểm tra ──
            var checkBtn = FindButtonByLabel(calibPanel, "Kiểm tra bằng marker B");
            Assert.IsNotNull(checkBtn, "[ARLT] Không tìm thấy nút 'Kiểm tra bằng marker B'.");
            Assert.IsTrue(checkBtn.gameObject.activeInHierarchy,
                "[ARLT] Nút kiểm tra phải hiển thị khi phase là Calibrated.");

            checkBtn.onClick.Invoke();
            Assert.AreNotEqual(MarkerCheckPhase.Idle, calibBehaviour.Calibration.CheckPhase);
            Assert.IsFalse(startBtn.gameObject.activeInHierarchy,
                "[ARLT] Nút căn chỉnh phải ẩn khi đang đo, vì chạm nhầm sẽ mất gốc sân.");
            yield return null;

            yield return WaitUntilOrFail(
                () => calibBehaviour.Calibration.CheckPhase == MarkerCheckPhase.Idle
                   && calibBehaviour.Calibration.LastCheck.HasValue,
                k_TimeoutCheck,
                "Lần đo marker B phải hoàn tất");
            Assert.IsTrue(startBtn.gameObject.activeInHierarchy,
                "[ARLT] Nút căn chỉnh phải hiện lại sau khi đo xong.");

            var check = calibBehaviour.Calibration.LastCheck.Value;
            Assert.IsTrue(check.PositionErrorMeters <= k_MaxCheckErrorMeters,
                $"[ARLT] Sai số vị trí tại marker B là {check.PositionErrorMeters * 100f:F1} cm " +
                $"(giới hạn {k_MaxCheckErrorMeters * 100f:F0} cm). " +
                $"Hướng dọc: {check.DistanceErrorMeters * 100f:F1} cm, " +
                $"Hướng ngang: {check.LateralErrorMeters * 100f:F1} cm.");
            AssertPanelShows(calibPanel, "trong giới hạn");
        }

        // ---------------------------------------------------------------------------
        // Bài 3: Marker B lệch sang phải 15 cm – đo đúng độ lệch và báo vượt giới hạn
        // ---------------------------------------------------------------------------

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator CalibrationCheck_MarkerBDisplacedRight_ReportsErrorOverLimit()
        {
            LogAssert.ignoreFailingMessages = false;

            var sessionManager = FindInScene<ARSessionManager>();
            var trackingMonitor = FindInScene<ARTrackingMonitor>();
            var calibBehaviour = FindInScene<ArenaCalibrationBehaviour>();
            var calibPanel = FindInScene<CalibrationPanel>();

            Assert.IsNotNull(sessionManager, "[ARLT] Không tìm thấy ARSessionManager.");
            Assert.IsNotNull(trackingMonitor, "[ARLT] Không tìm thấy ARTrackingMonitor.");
            Assert.IsNotNull(calibBehaviour, "[ARLT] Không tìm thấy ArenaCalibrationBehaviour.");
            Assert.IsNotNull(calibPanel, "[ARLT] Không tìm thấy CalibrationPanel.");

            yield return AcceptWarningAndWaitForRunning(sessionManager);

            yield return WaitUntilOrFail(
                () => trackingMonitor.Status.Quality == TrackingQuality.Good,
                k_TimeoutTracking,
                "Tracking phải tốt trước khi căn chỉnh");

            // ── Tìm SimulatedTrackedImage của marker B và dời sang phải ──
            // Hướng "ngang" trong tọa độ sân = perpendicular to A's forward in XZ plane
            var markerAYawRot = Quaternion.Euler(0f, k_MarkerAYaw, 0f);
            var arenaRight = markerAYawRot * Vector3.right; // Vuông góc forward, nằm ngang
            arenaRight.y = 0f;
            arenaRight.Normalize();

            var markerBForward = markerAYawRot * Vector3.forward;
            var markerBOriginalWorldPos = k_MarkerAPos + markerBForward * k_MarkerBDistanceMeters;
            markerBOriginalWorldPos.y = k_MarkerAPos.y;

            var markerBDisplacedWorldPos = markerBOriginalWorldPos + arenaRight * k_DisplacedLateralMeters;

            var markerBImage = FindSimulatedMarker("Marker B");
            markerBImage.transform.position = markerBDisplacedWorldPos;

            // ── Căn chỉnh bằng marker A ──
            yield return MoveAboveMarker(k_MarkerAPos);

            var startBtn = FindButtonByLabel(calibPanel, "Bắt đầu căn chỉnh");
            Assert.IsNotNull(startBtn, "[ARLT] Không tìm thấy nút 'Bắt đầu căn chỉnh'.");
            startBtn.onClick.Invoke();
            yield return null;

            yield return WaitUntilOrFail(
                () => calibBehaviour.Calibration.Phase == CalibrationPhase.Calibrated,
                k_TimeoutCalibration,
                "Phase phải đạt Calibrated");

            // ── Di chuyển lên trên marker B (vị trí đã dịch) rồi kiểm tra ──
            yield return MoveAboveMarker(markerBDisplacedWorldPos);

            var checkBtn = FindButtonByLabel(calibPanel, "Kiểm tra bằng marker B");
            Assert.IsNotNull(checkBtn, "[ARLT] Không tìm thấy nút 'Kiểm tra bằng marker B'.");
            checkBtn.onClick.Invoke();
            yield return null;

            yield return WaitUntilOrFail(
                () => calibBehaviour.Calibration.CheckPhase == MarkerCheckPhase.Idle
                   && calibBehaviour.Calibration.LastCheck.HasValue,
                k_TimeoutCheck,
                "Lần đo marker B lệch phải hoàn tất");

            var check = calibBehaviour.Calibration.LastCheck.Value;

            // Không lấy trị tuyệt đối: lệch phải phải ra số dương, nếu ngược dấu thì hướng dẫn trên màn hình sai.
            Assert.AreEqual(k_DisplacedLateralMeters, check.LateralErrorMeters, k_DisplacedTolerance,
                "[ARLT] Sai số ngang phải bằng khoảng đã dời.");
            Assert.AreEqual(0f, check.DistanceErrorMeters, k_DisplacedTolerance,
                "[ARLT] Dời ngang không được làm sai số dọc.");
            AssertPanelShows(calibPanel, "vượt giới hạn");
            AssertPanelShows(calibPanel, "lệch phải");
        }

        // ---------------------------------------------------------------------------
        // Bài 4: Fake ITrackingMonitor – mất → Suspended, phục hồi → Calibrated,
        //         mất quá hạn → NeedsRescan. Nút hiển thị "Căn chỉnh lại".
        // ---------------------------------------------------------------------------

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator TrackingMonitor_LostAndRecovered_SuspendedCalibratedNeedsRescan()
        {
            LogAssert.ignoreFailingMessages = false;

            var sessionManager = FindInScene<ARSessionManager>();
            var calibBehaviour = FindInScene<ArenaCalibrationBehaviour>();
            var calibPanel = FindInScene<CalibrationPanel>();

            Assert.IsNotNull(sessionManager, "[ARLT] Không tìm thấy ARSessionManager.");
            Assert.IsNotNull(calibBehaviour, "[ARLT] Không tìm thấy ArenaCalibrationBehaviour.");
            Assert.IsNotNull(calibPanel, "[ARLT] Không tìm thấy CalibrationPanel.");

            // Rút ngắn thời gian chờ phục hồi, giữ nguyên mọi thông số khác. Phải gán trước
            // SetTrackingMonitor vì hàm đó dựng lại ArenaCalibration từ _settings.
            const float k_ShortRecovery = 0.5f;
            var shortSettings = UnityEngine.Object.Instantiate(calibBehaviour.Settings);
            SetPrivateField(shortSettings, "_recoveryTimeoutSeconds", k_ShortRecovery);
            SetPrivateField(calibBehaviour, "_settings", shortSettings);

            // ── Tạo fake ITrackingMonitor và tiêm vào behaviour TRƯỚC khi chấp nhận cảnh báo ──
            var fakeMonitor = new StubTrackingMonitor(TrackingStatus.Good);
            calibBehaviour.SetTrackingMonitor(fakeMonitor);

            yield return AcceptWarningAndWaitForRunning(sessionManager);

            // ── Căn chỉnh bằng marker A ──
            yield return MoveAboveMarker(k_MarkerAPos);

            var startBtn = FindButtonByLabel(calibPanel, "Bắt đầu căn chỉnh");
            Assert.IsNotNull(startBtn, "[ARLT] Không tìm thấy nút 'Bắt đầu căn chỉnh'.");
            startBtn.onClick.Invoke();
            yield return null;

            yield return WaitUntilOrFail(
                () => calibBehaviour.Calibration.Phase == CalibrationPhase.Calibrated,
                k_TimeoutCalibration,
                "Phase phải đạt Calibrated");

            Assert.IsTrue(calibBehaviour.Arena.IsReliable,
                "[ARLT] Arena phải đáng tin sau khi Calibrated.");

            // ── Giả lập mất theo dõi ──
            fakeMonitor.SetStatus(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            yield return null;

            yield return WaitUntilOrFail(
                () => calibBehaviour.Calibration.Phase == CalibrationPhase.Suspended,
                k_TimeoutPhase,
                "Phase phải chuyển sang Suspended khi mất theo dõi");

            Assert.IsFalse(calibBehaviour.Arena.IsReliable,
                "[ARLT] Arena phải không đáng tin khi Suspended.");

            // ── Giả lập phục hồi ──
            fakeMonitor.SetStatus(TrackingStatus.Good);
            yield return null;

            yield return WaitUntilOrFail(
                () => calibBehaviour.Calibration.Phase == CalibrationPhase.Calibrated,
                k_TimeoutPhase,
                "Phase phải chuyển về Calibrated khi theo dõi phục hồi");

            Assert.IsTrue(calibBehaviour.Calibration.VerificationSuggested,
                "[ARLT] VerificationSuggested phải là true sau khi phục hồi.");

            // ── Giả lập mất theo dõi quá RecoveryTimeoutSeconds → NeedsRescan ──
            fakeMonitor.SetStatus(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            yield return null;

            // Chờ đủ thời gian RecoveryTimeout (dùng settings ngắn)
            float waitTime = k_ShortRecovery * 2f; // chờ gấp đôi timeout
            yield return WaitUntilOrFail(
                () => calibBehaviour.Calibration.Phase == CalibrationPhase.NeedsRescan,
                waitTime + k_TimeoutPhase,
                $"Phase phải chuyển sang NeedsRescan sau {k_ShortRecovery}s mất theo dõi");

            // Nút phải hiển thị "Căn chỉnh lại"
            var rescanBtn = FindButtonByLabel(calibPanel, "Căn chỉnh lại");
            Assert.IsNotNull(rescanBtn,
                "[ARLT] Nút 'Căn chỉnh lại' phải xuất hiện khi phase là NeedsRescan.");
            Assert.IsTrue(rescanBtn.gameObject.activeInHierarchy,
                "[ARLT] Nút 'Căn chỉnh lại' phải hiển thị (activeInHierarchy).");
        }

        // ---------------------------------------------------------------------------
        // Bài 5: Các nút ẩn khi không dùng được
        // ---------------------------------------------------------------------------

        [UnityTest]
        [Timeout(30000)]
        public IEnumerator Buttons_HiddenWhenUnusable()
        {
            LogAssert.ignoreFailingMessages = false;

            var sessionManager = FindInScene<ARSessionManager>();
            var calibBehaviour = FindInScene<ArenaCalibrationBehaviour>();
            var calibPanel = FindInScene<CalibrationPanel>();

            Assert.IsNotNull(sessionManager, "[ARLT] Không tìm thấy ARSessionManager.");
            Assert.IsNotNull(calibBehaviour, "[ARLT] Không tìm thấy ArenaCalibrationBehaviour.");
            Assert.IsNotNull(calibPanel, "[ARLT] Không tìm thấy CalibrationPanel.");

            yield return AcceptWarningAndWaitForRunning(sessionManager);

            // Phase NotStarted: nút "Bắt đầu" phải có, nút "Kiểm tra" phải ẩn
            yield return null;
            Assert.AreEqual(CalibrationPhase.NotStarted, calibBehaviour.Calibration.Phase,
                "[ARLT] Phase phải là NotStarted ban đầu.");

            var startBtn = FindButtonByLabel(calibPanel, "Bắt đầu căn chỉnh");
            Assert.IsNotNull(startBtn, "[ARLT] Nút 'Bắt đầu căn chỉnh' phải tồn tại ở NotStarted.");
            Assert.IsTrue(startBtn.gameObject.activeInHierarchy,
                "[ARLT] Nút 'Bắt đầu căn chỉnh' phải hiển thị ở NotStarted.");

            var checkBtn = FindButtonByLabel(calibPanel, "Kiểm tra bằng marker B");
            bool checkHidden = checkBtn == null || !checkBtn.gameObject.activeInHierarchy;
            Assert.IsTrue(checkHidden,
                "[ARLT] Nút 'Kiểm tra bằng marker B' phải ẩn khi chưa Calibrated.");

            // Phase SearchingMarker: nút Start phải ẩn (đang tìm marker)
            startBtn.onClick.Invoke();
            yield return null;

            yield return WaitUntilOrFail(
                () => calibBehaviour.Calibration.Phase == CalibrationPhase.SearchingMarker,
                k_TimeoutPhase,
                "Phase phải chuyển sang SearchingMarker sau khi bấm nút");

            var startBtnDuringSearch = FindButtonByLabel(calibPanel, "Bắt đầu căn chỉnh");
            bool startHiddenDuringSearch = startBtnDuringSearch == null
                || !startBtnDuringSearch.gameObject.activeInHierarchy;
            Assert.IsTrue(startHiddenDuringSearch,
                "[ARLT] Nút Start phải ẩn khi đang SearchingMarker.");

            // Hàng nút trống phải thu lại, nếu không nó che hình camera đúng lúc cần nhìn marker.
            yield return null;
            var buttonRow = (RectTransform)startBtn.transform.parent;
            Assert.AreEqual(0f, buttonRow.rect.height, 0.5f,
                "[ARLT] Hàng nút không được chiếm chỗ khi cả hai nút đã ẩn.");
        }

        // ---------------------------------------------------------------------------
        // Bài 6: Tắt/bật ARTrackingMonitor và ARSessionManager – sự kiện đúng và
        //         phiên AR chạy lại được sau khi gọi Begin()
        // ---------------------------------------------------------------------------

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator ARComponents_DisableAndReenable_EventsAndRunning()
        {
            LogAssert.ignoreFailingMessages = false;

            var sessionManager = FindInScene<ARSessionManager>();
            var trackingMonitor = FindInScene<ARTrackingMonitor>();

            Assert.IsNotNull(sessionManager, "[ARLT] Không tìm thấy ARSessionManager.");
            Assert.IsNotNull(trackingMonitor, "[ARLT] Không tìm thấy ARTrackingMonitor.");

            yield return AcceptWarningAndWaitForRunning(sessionManager);

            yield return WaitUntilOrFail(
                () => trackingMonitor.Status.Quality == TrackingQuality.Good,
                k_TimeoutTracking,
                "Tracking phải tốt trước khi kiểm tra disable/enable");

            // ── Tắt ARTrackingMonitor – phải phát sự kiện StatusChanged một lần ──
            int trackingChangedCount = 0;
            TrackingStatus lastTrackingStatus = TrackingStatus.Good;
            trackingMonitor.StatusChanged += s =>
            {
                trackingChangedCount++;
                lastTrackingStatus = s;
            };

            trackingMonitor.enabled = false;
            yield return null;

            Assert.AreEqual(1, trackingChangedCount,
                "[ARLT] ARTrackingMonitor phải phát StatusChanged đúng một lần khi bị tắt.");
            Assert.AreEqual(TrackingQuality.NotAvailable, lastTrackingStatus.Quality,
                "[ARLT] Trạng thái tracking phải là NotAvailable sau khi tắt ARTrackingMonitor.");

            // Bật lại ARTrackingMonitor – phải trở lại Good sau một lúc
            trackingChangedCount = 0;
            trackingMonitor.enabled = true;
            yield return null;

            yield return WaitUntilOrFail(
                () => trackingMonitor.Status.Quality == TrackingQuality.Good,
                k_TimeoutTracking,
                "Tracking phải trở lại Good sau khi bật lại ARTrackingMonitor");

            Assert.GreaterOrEqual(trackingChangedCount, 1,
                "[ARLT] ARTrackingMonitor phải phát ít nhất một sự kiện StatusChanged khi bật lại.");

            // ── Tắt ARSessionManager – phải phát PhaseChanged và phase → NotStarted ──
            int phaseChangedCount = 0;
            ArSessionPhase lastPhase = sessionManager.Phase;
            sessionManager.PhaseChanged += p =>
            {
                phaseChangedCount++;
                lastPhase = p;
            };

            sessionManager.enabled = false;
            yield return null;

            Assert.AreEqual(1, phaseChangedCount,
                "[ARLT] ARSessionManager phải phát PhaseChanged đúng một lần khi bị tắt.");
            Assert.AreEqual(ArSessionPhase.NotStarted, lastPhase,
                "[ARLT] Phase phải là NotStarted sau khi tắt ARSessionManager.");

            // Bật lại rồi gọi Begin() như lần đầu: phải tới được Running
            phaseChangedCount = 0;
            sessionManager.enabled = true;
            sessionManager.Begin();
            yield return null;

            yield return WaitUntilOrFail(
                () => sessionManager.Phase == ArSessionPhase.Running,
                k_TimeoutRunning,
                "ARSession phải đạt Running lại sau khi bật lại ARSessionManager");

            Assert.GreaterOrEqual(phaseChangedCount, 1,
                "[ARLT] ARSessionManager phải phát ít nhất một PhaseChanged khi bật lại.");
        }

        // ---------------------------------------------------------------------------
        // Trợ giúp reflection
        // ---------------------------------------------------------------------------

        private static void SetPrivateField<TTarget>(TTarget target, string fieldName, object value)
            where TTarget : class
        {
            var field = typeof(TTarget).GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);

            if (field == null)
                Assert.Fail($"[ARLT] Không tìm thấy trường '{fieldName}' trên {typeof(TTarget).Name}.");

            field.SetValue(target, value);
        }

        // ---------------------------------------------------------------------------
        // Fake ITrackingMonitor để kiểm thử
        // ---------------------------------------------------------------------------

        private sealed class StubTrackingMonitor : ITrackingMonitor
        {
            private TrackingStatus _status;

            public TrackingStatus Status => _status;
            public event Action<TrackingStatus> StatusChanged;

            public StubTrackingMonitor(TrackingStatus initialStatus)
            {
                _status = initialStatus;
            }

            public void SetStatus(TrackingStatus status)
            {
                if (_status.Equals(status))
                    return;
                _status = status;
                StatusChanged?.Invoke(_status);
            }
        }
    }
}
