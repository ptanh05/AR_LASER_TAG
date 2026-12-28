// Lớp trợ giúp dùng chung để khởi tạo và dọn dẹp XR Simulation cho các bài kiểm thử PlayMode.
// Trích xuất từ ARSmokeTests để tránh lặp code ở nhiều lớp kiểm thử.

using System;
using System.IO;
using System.Reflection;
using ARLaserTag.Bootstrap;
using ARLaserTag.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.Simulation;

#if UNITY_EDITOR
using UnityEditor;
#endif

using Object = UnityEngine.Object;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Trợ giúp dùng chung để khởi tạo và dọn dẹp XR Simulation.
    /// Gọi <see cref="SetUp"/> khi chuẩn bị và <see cref="TearDown"/> khi dọn, cho cả lớp hoặc cho từng bài.
    /// TearDown luôn khôi phục trạng thái ban đầu kể cả khi bài kiểm thử thất bại.
    /// </summary>
    public sealed class XrSimulationFixture
    {
        // ── Trạng thái XR ──────────────────────────────────────────────────

        private XRManagerSettings _xrManager;
        private XRLoader _loader;
        private bool _xrInitialized;
        private bool _usesProjectLoader;

        // ── Trạng thái prefab môi trường (thay đổi trong bộ nhớ, không ghi đĩa) ──

        private FieldInfo _envPrefabField;
        private Object _prefsInstance;
        private Object _originalEnvPrefab;
        private bool _envPrefabChanged;

#if UNITY_EDITOR
        private XRGeneralSettings _savedXRGeneralSettings;
        private bool _savedInitManagerOnStart;
#endif

        // ── API công khai ───────────────────────────────────────────────────

        /// <summary>Thư mục lưu riêng của bài đang chạy, để không đụng tới hồ sơ thật trên máy này.</summary>
        public string SaveFolder { get; private set; }

        /// <summary>Thay cho máy chủ bảng xếp hạng thật.</summary>
        internal FakeLeaderboardServer Server { get; private set; }

        /// <summary>XR đã khởi tạo và sẵn sàng để tải scene.</summary>
        public bool XrIsReady => _usesProjectLoader || _xrInitialized;

        /// <summary>
        /// Khởi tạo XR Simulation. Nếu truyền <paramref name="environmentPrefab"/>, prefab đó sẽ
        /// được đặt làm môi trường giả lập bằng cách ghi trực tiếp vào bộ nhớ của
        /// <c>XRSimulationPreferences</c> (không dùng SetDirty, không ghi lên đĩa).
        /// Giá trị gốc sẽ được khôi phục trong <see cref="TearDown"/> dù có lỗi hay không.
        /// </summary>
        public void SetUp(GameObject environmentPrefab = null) =>
            SetUp(typeof(SimulationLoader), environmentPrefab);

        /// <summary>Khởi tạo XR bằng một loader khác, ví dụ <see cref="SlowSessionLoader"/>.</summary>
        public void SetUpWithLoader<T>() where T : XRLoader => SetUp(typeof(T), null);

        private void SetUp(Type loaderType, GameObject environmentPrefab)
        {
            try
            {
                SaveFolder = Path.Combine(Application.temporaryCachePath, "arlt_test_save_" + Guid.NewGuid().ToString("N"));
                AppBootstrap.SaveFolderForTests = SaveFolder;
                Server = new FakeLeaderboardServer();
                AppBootstrap.TransportForTests = Server;
                SetupXR(loaderType);

                if (environmentPrefab != null)
                    ApplyEnvironmentPrefabInMemory(environmentPrefab);
            }
            catch
            {
                // Khi bước chuẩn bị lỗi, bước dọn có thể không được gọi. Tự dọn để
                // trạng thái XR không rò sang bài kiểm thử khác.
                TearDown();
                throw;
            }
        }

        /// <summary>
        /// Lưu hồ sơ của người đã qua màn hình chào, để bài kiểm thử vào thẳng trang chủ. Gọi trước khi mở scene.
        /// </summary>
        public void WriteSave(bool tutorialDone)
        {
            var data = new PlayerData { welcomeDone = true, tutorialDone = tutorialDone };
            data.options.onlineAsked = true;
            Assert.IsTrue(new SaveStore(SaveFolder).Save(data), "[ARLT] Không ghi được hồ sơ mẫu.");
        }

        /// <summary>
        /// Dọn dẹp XR và khôi phục trạng thái prefab môi trường ban đầu.
        /// Luôn được gọi dù bài kiểm thử có thất bại hay không.
        /// </summary>
        public void TearDown()
        {
            RestoreEnvironmentPrefab();
            TeardownXR();
            AppBootstrap.SaveFolderForTests = null;
            AppBootstrap.TransportForTests = null;
            if (Directory.Exists(SaveFolder)) Directory.Delete(SaveFolder, true);
        }

        // ── Khởi tạo / dọn dẹp XR ──────────────────────────────────────────

        private void SetupXR(Type loaderType)
        {
#if UNITY_EDITOR
            _savedXRGeneralSettings = XRGeneralSettings.Instance;
            if (_savedXRGeneralSettings != null)
                _savedInitManagerOnStart = _savedXRGeneralSettings.InitManagerOnStart;

            // Tắt tự khởi tạo để kiểm soát thủ công
            if (_savedXRGeneralSettings != null)
                _savedXRGeneralSettings.InitManagerOnStart = false;
#endif

            var current = XRGeneralSettings.Instance;
            if (loaderType == typeof(SimulationLoader) &&
                current != null && current.Manager != null && current.Manager.activeLoader is SimulationLoader)
            {
                RestartProjectLoader(current.Manager);
                return;
            }

            _xrManager = ScriptableObject.CreateInstance<XRManagerSettings>();
            _loader = (XRLoader)ScriptableObject.CreateInstance(loaderType);

#pragma warning disable CS0618
            _xrManager.loaders.Add(_loader);
#pragma warning restore CS0618

            _xrManager.InitializeLoaderSync();
            if (_xrManager.activeLoader == null)
                return; // LoadScene sẽ gọi Assert.Fail rõ ràng

            _xrManager.StartSubsystems();
            _xrInitialized = true;

#if UNITY_EDITOR
            var generalSettings = ScriptableObject.CreateInstance<XRGeneralSettings>();
            generalSettings.Manager = _xrManager;
            generalSettings.InitManagerOnStart = false;
            XRGeneralSettings.Instance = generalSettings;
#endif
        }

        /// <summary>
        /// Loader của project đã tự chạy khi vào Play Mode. Khởi động lại để phiên AR kế tiếp tạo
        /// môi trường giả lập mới: môi trường cũ đã bị gỡ khi bài kiểm thử sau tải lại scene.
        /// </summary>
        private void RestartProjectLoader(XRManagerSettings manager)
        {
            manager.StopSubsystems();
            manager.DeinitializeLoader();
            manager.InitializeLoaderSync();
            if (manager.activeLoader == null)
                return; // LoadScene sẽ gọi Assert.Fail rõ ràng

            manager.StartSubsystems();
            _usesProjectLoader = true;
        }

        private void TeardownXR()
        {
            _usesProjectLoader = false;

            if (_xrInitialized)
            {
                _xrManager.StopSubsystems();
                _xrManager.DeinitializeLoader();
                _xrInitialized = false;
            }

            if (_xrManager != null)
            {
                Object.DestroyImmediate(_xrManager);
                _xrManager = null;
            }

            if (_loader != null)
            {
                Object.DestroyImmediate(_loader);
                _loader = null;
            }

#if UNITY_EDITOR
            if (XRGeneralSettings.Instance != null &&
                XRGeneralSettings.Instance != _savedXRGeneralSettings)
            {
                Object.DestroyImmediate(XRGeneralSettings.Instance);
            }

            XRGeneralSettings.Instance = _savedXRGeneralSettings;
            if (_savedXRGeneralSettings != null)
                _savedXRGeneralSettings.InitManagerOnStart = _savedInitManagerOnStart;
#endif
        }

        // ── Thay đổi prefab môi trường trong bộ nhớ ──────────────────────────

        private void ApplyEnvironmentPrefabInMemory(GameObject prefab)
        {
            // Truy cập kiểu internal XRSimulationPreferences qua reflection
            var simAssembly = typeof(SimulationLoader).Assembly;
            var prefsType = simAssembly.GetType("UnityEngine.XR.Simulation.XRSimulationPreferences");

            if (prefsType == null)
            {
                Assert.Fail("[ARLT] Không tìm thấy kiểu XRSimulationPreferences qua reflection.");
                return;
            }

            // Lấy instance hiện tại (kích hoạt OnLoaded nhưng không gọi SetDirty/SaveAssets).
            // Instance là thuộc tính tĩnh của lớp cha ScriptableSettings<T> nên cần FlattenHierarchy.
            var instanceProp = prefsType.GetProperty(
                "Instance",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);

            if (instanceProp == null)
            {
                Assert.Fail("[ARLT] Không tìm thấy thuộc tính Instance của XRSimulationPreferences.");
                return;
            }

            _prefsInstance = (Object)instanceProp.GetValue(null);
            if (_prefsInstance == null)
            {
                Assert.Fail("[ARLT] XRSimulationPreferences.Instance trả về null.");
                return;
            }

            _envPrefabField = prefsType.GetField(
                "m_EnvironmentPrefab",
                BindingFlags.Instance | BindingFlags.NonPublic);

            if (_envPrefabField == null)
            {
                Assert.Fail("[ARLT] Không tìm thấy trường m_EnvironmentPrefab trong XRSimulationPreferences.");
                return;
            }

            // Lưu giá trị gốc để khôi phục
            _originalEnvPrefab = (Object)_envPrefabField.GetValue(_prefsInstance);

            // Ghi giá trị mới trong bộ nhớ, không gọi EditorUtility.SetDirty / AssetDatabase.SaveAssets
            _envPrefabField.SetValue(_prefsInstance, prefab);
            _envPrefabChanged = true;
        }

        private void RestoreEnvironmentPrefab()
        {
            if (!_envPrefabChanged || _envPrefabField == null || _prefsInstance == null)
                return;

            _envPrefabField.SetValue(_prefsInstance, _originalEnvPrefab);
            _envPrefabChanged = false;
        }
    }
}
