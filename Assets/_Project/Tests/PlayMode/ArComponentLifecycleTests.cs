using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ARLaserTag.AR;
using ARLaserTag.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Tắt/bật <see cref="ARTrackingMonitor"/> và <see cref="ARSessionManager"/> khi chưa có phiên AR.
    /// Nằm ở PlayMode vì EditMode không chạy Awake và OnDisable. Dùng <see cref="SlowSessionLoader"/>
    /// để việc kiểm tra thiết bị và cài dịch vụ kéo dài nhiều khung hình như trên điện thoại.
    /// </summary>
    [TestFixture]
    public class ArComponentLifecycleTests
    {
        private const float k_TimeoutSeconds = 5f;

        private readonly XrSimulationFixture _fixture = new XrSimulationFixture();
        private GameObject _go;
        private ArTrackingSettings _settings;

        [OneTimeSetUp]
        public void OneTimeSetUp() => _fixture.SetUpWithLoader<SlowSessionLoader>();

        [OneTimeTearDown]
        public void OneTimeTearDown() => _fixture.TearDown();

        [SetUp]
        public void SetUp()
        {
            Assert.IsTrue(_fixture.XrIsReady, "Không khởi tạo được phiên AR giả");
            SlowSessionLoader.ResetAnswers();
            SetArSessionState(ARSessionState.None);

            // Tạo ở trạng thái tắt để gán _settings trước khi Awake chạy.
            _go = new GameObject("LifecycleTest");
            _go.SetActive(false);
            _settings = ScriptableObject.CreateInstance<ArTrackingSettings>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.DestroyImmediate(_go);
            Object.DestroyImmediate(_settings);

            // Chờ tác vụ của bài này chạy hết để không ghi đè trạng thái ARSession của bài sau.
            yield return WaitUntilOrTimeout(() =>
                ARSession.state != ARSessionState.CheckingAvailability &&
                ARSession.state != ARSessionState.Installing);
            SetArSessionState(ARSessionState.None);
        }

        [Test]
        public void TrackingMonitor_Disable_WhenAlreadyNotAvailable_NoEvent()
        {
            var monitor = AddActive<ARTrackingMonitor>();
            int eventCount = 0;
            monitor.StatusChanged += _ => eventCount++;

            monitor.enabled = false;

            Assert.AreEqual(0, eventCount);
        }

        [Test]
        public void TrackingMonitor_Disable_WhenGood_FiresNotAvailableOnce()
        {
            var monitor = AddActive<ARTrackingMonitor>();
            // Chưa có phiên AR nên phải đặt trạng thái qua setter private.
            typeof(ARTrackingMonitor).GetProperty(nameof(ARTrackingMonitor.Status))
                .SetValue(monitor, TrackingStatus.Good);
            var received = new List<TrackingStatus>();
            monitor.StatusChanged += received.Add;

            monitor.enabled = false;

            CollectionAssert.AreEqual(new[] { TrackingStatus.NotAvailable }, received);
            Assert.AreEqual(TrackingStatus.NotAvailable, monitor.Status);

            monitor.enabled = true;
            Assert.AreEqual(TrackingStatus.NotAvailable, monitor.Status,
                "Bật lại không được khôi phục trạng thái cũ");
        }

        [Test]
        public void SessionManager_Disable_WhenNotStarted_NoEvent()
        {
            var manager = AddActive<ARSessionManager>();
            int eventCount = 0;
            manager.PhaseChanged += _ => eventCount++;

            manager.enabled = false;

            Assert.AreEqual(0, eventCount);
            Assert.AreEqual(ArSessionPhase.NotStarted, manager.Phase);
        }

        /// <summary>
        /// Tắt component giữa lúc AR Foundation đang kiểm tra thiết bị. Nếu lần kiểm tra bị bỏ dở,
        /// trạng thái tĩnh của ARSession kẹt ở CheckingAvailability và lần Begin sau chờ mãi.
        /// </summary>
        [UnityTest]
        public IEnumerator SessionManager_DisableWhileChecking_SecondBeginGetsPastChecking()
        {
            var manager = AddActive<ARSessionManager>();
            manager.Begin();
            Assert.AreEqual(ArSessionPhase.CheckingSupport, manager.Phase);
            Assert.AreEqual(ARSessionState.CheckingAvailability, ARSession.state,
                "Bài này chỉ có ý nghĩa khi việc kiểm tra thiết bị đang dở dang");
            var received = new List<ArSessionPhase>();
            manager.PhaseChanged += received.Add;

            manager.enabled = false;

            CollectionAssert.AreEqual(new[] { ArSessionPhase.NotStarted }, received);
            Assert.AreEqual(ArFailureReason.None, manager.FailureReason);

            manager.enabled = true;
            manager.Begin();
            Assert.AreEqual(ArSessionPhase.CheckingSupport, manager.Phase);

            yield return WaitWhileInPhase(manager, ArSessionPhase.CheckingSupport);

            Assert.AreEqual(ArSessionPhase.Starting, manager.Phase,
                "Lần Begin thứ hai phải qua được bước kiểm tra thiết bị và bước xin quyền");
            // Lần chạy cũ không được chen thêm sự kiện nào.
            CollectionAssert.AreEqual(new[]
            {
                ArSessionPhase.NotStarted,
                ArSessionPhase.CheckingSupport,
                ArSessionPhase.RequestingCameraPermission,
                ArSessionPhase.Starting
            }, received);
        }

        [UnityTest]
        public IEnumerator SessionManager_DestroyedWhileChecking_NewManagerGetsPastChecking()
        {
            var first = AddActive<ARSessionManager>();
            first.Begin();
            Assert.AreEqual(ARSessionState.CheckingAvailability, ARSession.state);

            Object.DestroyImmediate(_go);
            _go = new GameObject("LifecycleTest2");
            _go.SetActive(false);
            var second = AddActive<ARSessionManager>();
            second.Begin();

            yield return WaitWhileInPhase(second, ArSessionPhase.CheckingSupport);

            Assert.AreEqual(ArSessionPhase.Starting, second.Phase);
        }

        [UnityTest]
        public IEnumerator SessionManager_BeginCalledTwice_KeepsFirstRunGoing()
        {
            var manager = AddActive<ARSessionManager>();
            manager.Begin();
            manager.Begin();

            yield return WaitWhileInPhase(manager, ArSessionPhase.CheckingSupport);

            Assert.AreEqual(ArSessionPhase.Starting, manager.Phase);
        }

        [UnityTest]
        public IEnumerator SessionManager_DisableWhileInstalling_SecondBeginWaitsForSameInstall()
        {
            SlowSessionLoader.Availability = SessionAvailability.Supported;
            var manager = AddActive<ARSessionManager>();
            manager.Begin();
            yield return WaitWhileInPhase(manager, ArSessionPhase.CheckingSupport);
            Assert.AreEqual(ArSessionPhase.InstallingServices, manager.Phase);
            Assert.AreEqual(ARSessionState.Installing, ARSession.state);

            manager.enabled = false;
            manager.enabled = true;
            manager.Begin();
            yield return WaitWhileInPhase(manager, ArSessionPhase.CheckingSupport);
            yield return WaitWhileInPhase(manager, ArSessionPhase.InstallingServices);

            Assert.AreEqual(ArSessionPhase.Starting, manager.Phase);
            Assert.AreEqual(1, SlowSessionLoader.InstallCount, "Không được mở hộp thoại cài đặt lần thứ hai");
        }

        [UnityTest]
        public IEnumerator SessionManager_InstallDeclined_FailsThenRetrySucceeds()
        {
            SlowSessionLoader.Availability = SessionAvailability.Supported;
            SlowSessionLoader.InstallStatus = SessionInstallationStatus.ErrorUserDeclined;
            var manager = AddActive<ARSessionManager>();
            manager.Begin();
            yield return WaitWhileInPhase(manager, ArSessionPhase.CheckingSupport);
            yield return WaitWhileInPhase(manager, ArSessionPhase.InstallingServices);
            Assert.AreEqual(ArSessionPhase.Failed, manager.Phase);
            Assert.AreEqual(ArFailureReason.ServicesInstallFailed, manager.FailureReason);

            SlowSessionLoader.InstallStatus = SessionInstallationStatus.Success;
            manager.Retry();
            yield return WaitWhileInPhase(manager, ArSessionPhase.CheckingSupport);
            yield return WaitWhileInPhase(manager, ArSessionPhase.InstallingServices);

            Assert.AreEqual(ArSessionPhase.Starting, manager.Phase);
            Assert.AreEqual(2, SlowSessionLoader.InstallCount);
        }

        [UnityTest]
        public IEnumerator SessionManager_WithoutGyroscope_ReportsUnsupportedWithoutInstalling()
        {
            SlowSessionLoader.Availability = SessionAvailability.Supported;
            var manager = AddActive<ARSessionManager>();
            manager.HasGyroscope = false;
            manager.Begin();
            yield return WaitWhileInPhase(manager, ArSessionPhase.CheckingSupport);

            Assert.AreEqual(ArSessionPhase.Failed, manager.Phase);
            Assert.AreEqual(ArFailureReason.DeviceNotSupported, manager.FailureReason);
            Assert.AreEqual(0, SlowSessionLoader.InstallCount);
        }

        private static IEnumerator WaitWhileInPhase(ARSessionManager manager, ArSessionPhase phase) =>
            WaitUntilOrTimeout(() => manager.Phase != phase);

        // Hết giờ thì dừng chờ; câu Assert ngay sau đó sẽ báo pha đang kẹt.
        private static IEnumerator WaitUntilOrTimeout(System.Func<bool> condition)
        {
            float elapsed = 0f;
            while (!condition() && elapsed < k_TimeoutSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        /// <summary>
        /// Đặt trạng thái tĩnh của ARSession để mỗi bài đều đi qua bước kiểm tra thiết bị.
        /// AR Foundation không có API công khai cho việc này nên phải dùng reflection.
        /// </summary>
        private static void SetArSessionState(ARSessionState state)
        {
            FieldInfo field = typeof(ARSession).GetField("s_State", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Không tìm thấy trường s_State của ARSession");
            field.SetValue(null, state);
        }

        private T AddActive<T>() where T : MonoBehaviour
        {
            var component = _go.AddComponent<T>();
            FieldInfo field = typeof(T).GetField("_settings", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Không tìm thấy trường _settings trên " + typeof(T).Name);
            field.SetValue(component, _settings);
            _go.SetActive(true);
            return component;
        }
    }
}
