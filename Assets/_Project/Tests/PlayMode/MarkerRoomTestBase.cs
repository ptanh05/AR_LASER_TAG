// Phần dùng chung của các bài PlayMode chạy trong phòng marker giả lập.
// Điều khiển camera: tắt SimulationCameraPoseProvider (input dừng lại) rồi đặt pose trực tiếp,
// giống cách package AR Foundation tự kiểm thử (SimulationImageTrackingTests.cs).

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    /// <summary>Tải ARSmokeTest trong phòng MarkerRoom và điều khiển camera giả lập.</summary>
    public abstract class MarkerRoomTestBase
    {
        protected const string k_ScenePath = "Assets/_Project/Scenes/ARSmokeTest.unity";
        protected const string k_MarkerRoomPrefabPath =
            "Assets/_Project/Tests/PlayMode/Environments/MarkerRoom.prefab";

        // Vị trí và góc xoay của marker A phải khớp với MarkerRoomBuilder
        protected static readonly Vector3 k_MarkerAPos = new Vector3(0.7f, 0.002f, 0.4f);
        protected const float k_MarkerAYaw = 30f;
        protected const float k_MarkerBDistanceMeters = 5f;

        // Thời gian chờ tối đa cho mỗi bước (giây)
        protected const float k_TimeoutScene = 5f;
        protected const float k_TimeoutRunning = 20f;
        protected const float k_TimeoutTracking = 15f;
        protected const float k_TimeoutPlane = 15f;
        protected const float k_TimeoutCalibration = 30f;
        protected const float k_TimeoutCheck = 30f;
        protected const float k_TimeoutPhase = 10f;

        // Độ chính xác kiểm tra (phải khớp với spec)
        protected const float k_MaxPositionErrorMeters = 0.01f; // 1 cm
        protected const float k_MaxYawErrorDegrees = 0.5f;
        protected const float k_MaxCheckErrorMeters = 0.02f; // 2 cm
        protected const float k_DisplacedLateralMeters = 0.15f; // Phải lớn hơn MaxCheckErrorMeters (10 cm)
        protected const float k_DisplacedTolerance = 0.02f; // ±2 cm

        // Camera đặt cách marker bao nhiêu mét theo hướng normal (up = +Y)
        protected const float k_CameraHeightAboveMarker = 1.0f;

        private readonly XrSimulationFixture _fixture = new XrSimulationFixture();

        protected string SaveFolder => _fixture.SaveFolder;
        private protected FakeLeaderboardServer Server => _fixture.Server;

        // ---------------------------------------------------------------------------
        // Chuẩn bị / dọn từng bài. Môi trường giả lập được tạo khi phiên AR chạy lần đầu và bị gỡ
        // khi bài sau tải lại scene, nên phải khởi tạo lại XR cho mỗi bài chứ không dùng chung.
        // ---------------------------------------------------------------------------

        /// <summary>
        /// True thì ghi tutorialDone=true trước khi mở scene để hướng dẫn không hiện trong test.
        /// Ghi đè trong TutorialPlayTests để kiểm thử màn hướng dẫn.
        /// </summary>
        protected virtual bool SkipTutorial => true;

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

            if (SkipTutorial)
                WriteTutorialDone(_fixture.SaveFolder);

            yield return OpenScene();
        }

        /// <summary>Ghi file player.json với tutorialDone=true để bỏ qua màn hướng dẫn trong test.</summary>
        private static void WriteTutorialDone(string saveFolder)
        {
            if (string.IsNullOrEmpty(saveFolder)) return;
            Directory.CreateDirectory(saveFolder);
            string path = Path.Combine(saveFolder, "player.json");
            // Chỉ cần trường tutorialDone; Repair() bổ sung các trường còn thiếu.
            File.WriteAllText(path,
                "{\"version\":1,\"name\":\"Người chơi\",\"avatar\":0,\"primaryWeapon\":\"laser_rifle\"," +
                "\"secondaryWeapon\":\"laser_pistol\",\"lastMode\":\"\",\"options\":{}," +
                "\"stats\":{},\"records\":[],\"tutorialDone\":true}");
        }

        /// <summary>Mở scene của game, giống như vừa bật ứng dụng.</summary>
        protected static IEnumerator OpenScene()
        {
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

        protected static T FindInScene<T>() where T : Component =>
            UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

        protected static Button FindButtonByLabel(Component root, string label)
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
        protected static SimulatedTrackedImage FindSimulatedMarker(string objectName)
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

        protected static IEnumerator WaitUntilOrFail(Func<bool> condition, float timeoutSec, string message)
        {
            float elapsed = 0f;
            while (!condition() && elapsed < timeoutSec)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsTrue(condition(), $"[ARLT] Hết thời gian ({timeoutSec}s): {message}");
        }

        protected static void AssertPanelShows(CalibrationPanel panel, string expected)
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
        protected static IEnumerator SetCameraWorldPose(Vector3 worldPos, Quaternion worldRot)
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
        protected static IEnumerator MoveAboveMarker(Vector3 markerWorldPos)
        {
            var camPos = markerWorldPos + new Vector3(0f, k_CameraHeightAboveMarker, 0f);
            // Nhìn xuống: forward = -up. Dùng (0,0,1) làm up để tránh gimbal lock.
            var camRot = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            yield return SetCameraWorldPose(camPos, camRot);
        }

        // ── Chấp nhận cảnh báo an toàn và chờ Running ──────────────────────────

        protected static IEnumerator AcceptWarningAndWaitForRunning(
            ARSessionManager sessionManager, string mode = "free", bool autoPlace = false)
        {
            yield return MenuDriver.GoToSafetyWarning(mode);
            yield return null;
            MenuDriver.Tap("AcceptButton");
            // Chơi một mình thì game tự đặt sân. Các bài marker mở thẳng bảng căn chỉnh,
            // như khi bấm Chỉnh sân trong lúc tạm dừng.
            if (!autoPlace) FindInScene<AppBootstrap>().SendMessage("OpenCalibration");
            Assert.IsNull(MenuDriver.Screen);

            yield return WaitUntilOrFail(
                () => sessionManager.Phase == ArSessionPhase.Running,
                k_TimeoutRunning,
                "ARSession phải đạt phase Running sau khi chấp nhận cảnh báo");
        }

        // ---------------------------------------------------------------------------
        // Trợ giúp reflection
        // ---------------------------------------------------------------------------

        protected static void SetPrivateField<TTarget>(TTarget target, string fieldName, object value)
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

        protected sealed class StubTrackingMonitor : ITrackingMonitor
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
