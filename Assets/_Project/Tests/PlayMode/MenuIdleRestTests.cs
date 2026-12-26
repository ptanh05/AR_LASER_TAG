using System;
using System.Collections;
using System.Reflection;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.ARFoundation;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Kiểm tra nghỉ/thức phiên AR sau khi người chơi ở menu quá lâu.
    /// Dùng timeout ngắn (1 giây) để không phải chờ 60 giây thật.
    /// </summary>
    [TestFixture]
    public class MenuIdleRestTests : ArenaPlayTestBase
    {
        private static readonly Vector3 k_Standing = new Vector3(0.5f, 1.4f, 0.5f);

        private ArTrackingSettings _trackingCfg;
        private string _savedTrackingCfg;

        // ── Trợ giúp ──────────────────────────────────────────────────────────

        private static ArTrackingSettings GetTrackingSettings(ARSessionManager session)
        {
            FieldInfo field = typeof(ARSessionManager).GetField(
                "_settings", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "[ARLT] Không tìm thấy trường _settings trên ARSessionManager");
            return (ArTrackingSettings)field.GetValue(session);
        }

        private static ARSession GetArSessionComponent(ARSessionManager session)
        {
            FieldInfo field = typeof(ARSessionManager).GetField(
                "_session", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "[ARLT] Không tìm thấy trường _session trên ARSessionManager");
            return (ARSession)field.GetValue(session);
        }

        // Chỉ lưu bản gốc một lần; mỗi lần gọi chỉ ghi đè các trường có mặt trong json.
        private void TuneTracking(string json)
        {
            _savedTrackingCfg ??= JsonUtility.ToJson(_trackingCfg);
            JsonUtility.FromJsonOverwrite(json, _trackingCfg);
        }

        private static void PressBack() =>
            FindInScene<AppBootstrap>().SendMessage("HandleBack");

        // ── Dọn dẹp ───────────────────────────────────────────────────────────

        [UnityTearDown]
        public IEnumerator RestoreSettings()
        {
            if (_savedTrackingCfg != null)
            {
                JsonUtility.FromJsonOverwrite(_savedTrackingCfg, _trackingCfg);
                _savedTrackingCfg = null;
            }
            yield break;
        }

        // ── Phần khởi tạo chung ───────────────────────────────────────────────

        /// <summary>
        /// Chấp nhận cảnh báo an toàn, chờ AR Running, rồi về menu.
        /// Trả về ARSession của scene để các bài kiểm tra quan sát.
        /// </summary>
        private IEnumerator StartArAndReturnToMenu(ARSessionManager session)
        {
            // Tracking ở Lost nên game không tự đặt sân hay mở ván.
            _tracking.SetStatus(TrackingStatus.Lost(TrackingIssue.Initializing));
            yield return AcceptWarningAndWaitForRunning(session, "free", autoPlace: false);

            // Bấm Back: ở màn Calibration → không có ván → GoHome → Menu.
            PressBack();
            yield return null;

            Assert.AreEqual("Home", MenuDriver.Screen, "[ARLT] Phải về trang chủ sau Back.");
        }

        // ── Bài 1: nghỉ sau khi hết thời gian ────────────────────────────────

        [UnityTest]
        [Timeout(30000)]
        public IEnumerator MenuIdle_AfterDelay_DisablesArSession()
        {
            FindArena();
            var session = FindInScene<ARSessionManager>();
            _trackingCfg = GetTrackingSettings(session);
            var arSession = GetArSessionComponent(session);

            // Dùng timeout 1 giây để bài chạy nhanh.
            TuneTracking("{\"_menuIdleRestSeconds\":1}");

            yield return StartArAndReturnToMenu(session);

            // Trước khi hết giờ AR phải vẫn bật.
            Assert.IsTrue(arSession.enabled, "[ARLT] ARSession phải bật trước khi hết timeout.");

            // Chờ AR nghỉ — bộ đếm dùng thời gian thực nên không bị ảnh hưởng bởi timeScale.
            yield return WaitUntilOrFail(
                () => !arSession.enabled, 5f, "ARSession phải tắt sau timeout nghỉ ở menu");

            Assert.AreEqual(SleepTimeout.SystemSetting, Screen.sleepTimeout,
                "[ARLT] sleepTimeout phải về SystemSetting khi AR nghỉ.");
        }

        // ── Bài 2: không nghỉ trước khi hết thời gian ────────────────────────

        [UnityTest]
        [Timeout(30000)]
        public IEnumerator MenuIdle_BeforeDelay_ArSessionStaysEnabled()
        {
            FindArena();
            var session = FindInScene<ARSessionManager>();
            _trackingCfg = GetTrackingSettings(session);
            var arSession = GetArSessionComponent(session);

            // Dùng timeout 10 giây, chỉ chờ 0,5 giây — AR không được nghỉ.
            TuneTracking("{\"_menuIdleRestSeconds\":10}");

            yield return StartArAndReturnToMenu(session);

            yield return new WaitForSecondsRealtime(0.5f);

            Assert.IsTrue(arSession.enabled, "[ARLT] AR không được nghỉ trước khi hết timeout.");
            Assert.AreEqual(ArSessionPhase.Running, session.Phase,
                "[ARLT] Pha phải vẫn là Running.");
        }

        // ── Bài 3: thức khi điều hướng ra khỏi menu ──────────────────────────

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator MenuIdle_AfterRest_WakesOnNavigate_AndSoloStarts()
        {
            FindArena();
            var session = FindInScene<ARSessionManager>();
            _trackingCfg = GetTrackingSettings(session);
            var arSession = GetArSessionComponent(session);

            // Timeout 1 giây để nghỉ nhanh.
            TuneTracking("{\"_menuIdleRestSeconds\":1}");

            // Tracking Lost để placer không tự đặt sân trong lúc thiết lập.
            _tracking.SetStatus(TrackingStatus.Lost(TrackingIssue.Initializing));
            yield return AcceptWarningAndWaitForRunning(session, "survival_solo", autoPlace: true);
            yield return SetCameraWorldPose(k_Standing, Quaternion.Euler(0f, 90f, 0f));

            // Về menu.
            PressBack();
            yield return null;
            Assert.AreEqual("Home", MenuDriver.Screen, "[ARLT] Phải về trang chủ.");

            // Chờ AR nghỉ.
            yield return WaitUntilOrFail(
                () => !arSession.enabled, 5f, "AR phải nghỉ sau 1 giây ở menu");

            // Điều hướng sang chế độ Sinh Tồn → game gọi Show(Placing) → thức AR.
            yield return MenuDriver.TapTo("PracticeButton", "ModeSelect");
            yield return null;
            MenuDriver.Tap("Mode_survival_solo");
            yield return null;

            Assert.IsTrue(arSession.enabled, "[ARLT] ARSession phải bật lại khi rời menu.");
            Assert.AreEqual(ArSessionPhase.Running, session.Phase,
                "[ARLT] Pha phải vẫn là Running sau khi thức — không cần quyền mới.");
            Assert.AreEqual(SleepTimeout.NeverSleep, Screen.sleepTimeout,
                "[ARLT] sleepTimeout phải về NeverSleep khi AR thức.");

            // Cho tracking thành Good → game tự đặt sân → Sinh Tồn bắt đầu.
            _tracking.SetStatus(TrackingStatus.Good);
            var versus = FindInScene<VersusMatch>();
            yield return WaitUntilOrFail(
                () => versus.Hud.IsShown, k_TimeoutPhase,
                "VersusHud phải hiện khi vào ván sau khi AR thức");
        }

        // ── Bài 4: ở menu lúc quyền camera bị chặn thì sau khi cấp quyền vẫn nghỉ được ──

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator MenuIdle_WhilePermissionBlocked_StillRestsAfterGrant()
        {
            FindArena();
            var session = FindInScene<ARSessionManager>();
            _trackingCfg = GetTrackingSettings(session);
            var arSession = GetArSessionComponent(session);
            var permission = new FakePermission { Result = CameraPermissionResult.Blocked };
            session.SetPermission(permission);
            _tracking.SetStatus(TrackingStatus.Lost(TrackingIssue.Initializing));
            TuneTracking("{\"_menuIdleRestSeconds\":1}");

            yield return MenuDriver.GoToSafetyWarning("free");
            yield return null;
            MenuDriver.Tap("AcceptButton");
            yield return WaitUntilOrFail(
                () => session.Phase == ArSessionPhase.Failed, k_TimeoutPhase, "Quyền bị chặn thì phiên AR phải lỗi");
            PressBack();
            yield return null;
            Assert.AreEqual("Home", MenuDriver.Screen);
            yield return new WaitForSecondsRealtime(1.5f);

            permission.Result = CameraPermissionResult.Granted;
            session.Retry();
            yield return WaitUntilOrFail(
                () => session.Phase == ArSessionPhase.Running, k_TimeoutPhase, "Cấp quyền rồi thì phiên AR phải chạy");
            Assert.IsTrue(arSession.enabled);

            yield return WaitUntilOrFail(() => !arSession.enabled, 5f, "AR phải nghỉ sau khi đã chạy lại ở menu");
        }

        private sealed class FakePermission : ICameraPermission
        {
            public CameraPermissionResult Result;
            public bool IsGranted => Result == CameraPermissionResult.Granted;
            public void Request(Action<CameraPermissionResult> onCompleted) => onCompleted(Result);
        }
    }
}
