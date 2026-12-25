using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.ARCore;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Cấu hình toàn bộ Player Settings, XR và URP cho dự án AR Laser Tag.
    /// Chạy menu "AR Laser Tag/Cấu hình project" hoặc -executeMethod trong batch mode.
    /// Idempotent: có thể gọi nhiều lần mà không tạo bản sao.
    /// </summary>
    public static class ProjectConfigurator
    {
        // -------------------------------------------------------------------------
        // Hằng số dự án
        // -------------------------------------------------------------------------

        const string k_CompanyName    = "ARLaserTag";
        const string k_ProductName    = "AR Laser Tag";
        const string k_ApplicationId  = "com.arlasertag.prototype";
        const string k_Version        = "0.1.0";
        const int    k_BundleCode     = 1;
        const string k_AppCategory    = "game"; // Unity luôn đọc ra chữ thường

        // Loader type names (chuỗi để tránh phụ thuộc assembly tại compile-time)
        const string k_ARCoreLoaderType      = "UnityEngine.XR.ARCore.ARCoreLoader";
        const string k_SimulationLoaderType  = "UnityEngine.XR.Simulation.SimulationLoader";

        // -------------------------------------------------------------------------
        // Điểm vào công khai
        // -------------------------------------------------------------------------

        /// <summary>
        /// Cấu hình đầy đủ project. Ném ngoại lệ nếu bất kỳ bước nào thất bại
        /// (batch mode sẽ nhận exit code khác 0).
        /// </summary>
        [MenuItem("AR Laser Tag/Cấu hình project")]
        public static void ConfigureAll()
        {
            ConfigurePlayerSettings();
            ConfigureIconAndSplash();
            ConfigureXR();
            ConfigureURP();
            ConfigureAudio();
            AssetDatabase.SaveAssets();
            Debug.Log("[ARLT] Cấu hình project hoàn tất.");
        }

        // -------------------------------------------------------------------------
        // Âm thanh
        // -------------------------------------------------------------------------

        // Bộ đệm mặc định 1024 mẫu làm tiếng súng trễ thấy rõ sau khi bấm bắn.
        static void ConfigureAudio()
        {
            var manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
            manager.FindProperty("m_DSPBufferSize").intValue = 256;
            manager.FindProperty("m_RequestedDSPBufferSize").intValue = 256;
            manager.ApplyModifiedPropertiesWithoutUndo();
        }

        // -------------------------------------------------------------------------
        // Player Settings
        // -------------------------------------------------------------------------

        static void ConfigurePlayerSettings()
        {
            // Tên công ty
            PlayerSettings.companyName = k_CompanyName;
            Verify(PlayerSettings.companyName == k_CompanyName,
                $"companyName phải là '{k_CompanyName}'");

            // Tên sản phẩm
            PlayerSettings.productName = k_ProductName;
            Verify(PlayerSettings.productName == k_ProductName,
                $"productName phải là '{k_ProductName}'");

            // Application ID
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, k_ApplicationId);
            Verify(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) == k_ApplicationId,
                $"applicationIdentifier Android phải là '{k_ApplicationId}'");

            // Phiên bản
            PlayerSettings.bundleVersion = k_Version;
            Verify(PlayerSettings.bundleVersion == k_Version,
                $"bundleVersion phải là '{k_Version}'");

            // Bundle version code
            PlayerSettings.Android.bundleVersionCode = k_BundleCode;
            Verify(PlayerSettings.Android.bundleVersionCode == k_BundleCode,
                $"bundleVersionCode phải là {k_BundleCode}");

            // Scripting backend: IL2CPP
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            Verify(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP,
                "Scripting backend phải là IL2CPP");

            // Kiến trúc: chỉ ARM64 (SetArchitecture là API của iOS/macOS, không dùng cho Android)
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            Verify(PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64,
                "Target architecture phải là ARM64");

            // Min SDK 29 (bắt buộc cho ARCore 6.3.5 với Vulkan – xem ARCoreBuildProcessor.cs)
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            Verify(PlayerSettings.Android.minSdkVersion == AndroidSdkVersions.AndroidApiLevel29,
                "minSdkVersion phải là AndroidApiLevel29 (29)");

            // Target SDK 36
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            Verify((int)PlayerSettings.Android.targetSdkVersion == 36,
                "targetSdkVersion phải là 36");

            // Graphics APIs: tắt auto, dùng Vulkan rồi OpenGLES3
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3
            });
            var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            Verify(!PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android),
                "Auto graphics API phải tắt");
            Verify(apis.Length == 2 && apis[0] == GraphicsDeviceType.Vulkan && apis[1] == GraphicsDeviceType.OpenGLES3,
                "Graphics APIs phải là Vulkan, OpenGLES3 theo đúng thứ tự");

            // Hướng màn hình: landscape left
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft       = true;
            PlayerSettings.allowedAutorotateToLandscapeRight      = false;
            PlayerSettings.allowedAutorotateToPortrait           = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            Verify(PlayerSettings.defaultInterfaceOrientation == UIOrientation.LandscapeLeft,
                "defaultInterfaceOrientation phải là LandscapeLeft");

            // Application entry: GameActivity
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
            Verify(PlayerSettings.Android.applicationEntry.HasFlag(AndroidApplicationEntry.GameActivity),
                "applicationEntry phải có cờ GameActivity");

            // Optimized frame pacing
            PlayerSettings.Android.optimizedFramePacing = true;
            Verify(PlayerSettings.Android.optimizedFramePacing,
                "optimizedFramePacing phải bật");

            // Input System only (1 = NewInputSystem)
            SetActiveInputHandler(1);

            // Loại ứng dụng: trò chơi
            PlayerSettings.Android.appCategory = k_AppCategory;
            Verify(PlayerSettings.Android.appCategory == k_AppCategory,
                $"appCategory phải là '{k_AppCategory}'");
        }

        // -------------------------------------------------------------------------
        // Biểu tượng và màn hình chờ
        // -------------------------------------------------------------------------

        static void ConfigureIconAndSplash()
        {
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(5, 7, 20, 255);
            Verify(!PlayerSettings.SplashScreen.show, "Màn hình chờ của Unity phải tắt");

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { IconTexture("Icon_Default") }, IconKind.Any);
#if UNITY_ANDROID
            // Từ Android 8 mọi máy đều dùng biểu tượng adaptive. Một ảnh to cho mọi mật độ; Unity tự thu nhỏ khi build.
            PlatformIconKind kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
            Texture2D[] layers = { IconTexture("Icon_Background"), IconTexture("Icon_Foreground") };
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (PlatformIcon icon in icons) icon.SetTextures(layers);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            Verify(PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind).All(i => i.GetTexture() != null),
                "Biểu tượng adaptive phải có đủ ảnh");
#endif
        }

        static Texture2D IconTexture(string name)
        {
            string path = $"Assets/_Project/Art/AppIcon/{name}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException($"Thiếu {path}. Hãy chạy Tools/make_app_icon.py.");
            if (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// Đặt activeInputHandler qua SerializedObject (không có public API trực tiếp).
        /// 0 = Old, 1 = New (Input System only), 2 = Both.
        /// </summary>
        static void SetActiveInputHandler(int value)
        {
            var ps = Resources.FindObjectsOfTypeAll<PlayerSettings>().FirstOrDefault();
            if (ps == null)
                throw new InvalidOperationException("Không tìm thấy đối tượng PlayerSettings trong memory.");

            var so = new SerializedObject(ps);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null)
                throw new InvalidOperationException(
                    "Không tìm thấy property 'activeInputHandler' trong PlayerSettings. " +
                    "Hãy kiểm tra phiên bản Unity.");
            prop.intValue = value;
            so.ApplyModifiedProperties();

            // Đọc lại xác nhận
            so.Update();
            Verify(so.FindProperty("activeInputHandler").intValue == value,
                $"activeInputHandler phải là {value} (Input System only)");
        }

        // -------------------------------------------------------------------------
        // XR Management
        // -------------------------------------------------------------------------

        static void ConfigureXR()
        {
            var perBuildTarget = GetOrCreateXRGeneralSettings();

            // Android: ARCoreLoader
            EnsureXRLoader(perBuildTarget, BuildTargetGroup.Android, k_ARCoreLoaderType);

            // Standalone (Editor): SimulationLoader
            EnsureXRLoader(perBuildTarget, BuildTargetGroup.Standalone, k_SimulationLoaderType);

            EditorUtility.SetDirty(perBuildTarget);

            // ARCore settings: Required, depth Optional
            var arcoreSettings = EnsureARCoreSettings();
            arcoreSettings.requirement = ARCoreSettings.Requirement.Required;
            arcoreSettings.depth       = ARCoreSettings.Requirement.Optional;
            EditorUtility.SetDirty(arcoreSettings);

            Verify(arcoreSettings.requirement == ARCoreSettings.Requirement.Required,
                "ARCore requirement phải là Required");
            Verify(arcoreSettings.depth == ARCoreSettings.Requirement.Optional,
                "ARCore depth phải là Optional");
        }

        /// <summary>
        /// Tìm hoặc tạo container XRGeneralSettingsPerBuildTarget và đăng ký với EditorBuildSettings.
        /// Nhân bản logic nội bộ của XRGeneralSettingsPerBuildTarget.GetOrCreate() (internal).
        /// </summary>
        static XRGeneralSettingsPerBuildTarget GetOrCreateXRGeneralSettings()
        {
            if (EditorBuildSettings.TryGetConfigObject(
                    XRGeneralSettings.k_SettingsKey,
                    out XRGeneralSettingsPerBuildTarget existing))
                return existing;

            // Tìm trong AssetDatabase trước khi tạo mới
            var guids = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
            if (guids.Length > 0)
            {
                var path  = AssetDatabase.GUIDToAssetPath(guids[0]);
                var found = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path);
                if (found != null)
                {
                    EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, found, true);
                    return found;
                }
            }

            // Tạo mới (theo cách XRGeneralSettingsPerBuildTarget.CreateAssetSynchronized làm)
            if (!AssetDatabase.IsValidFolder("Assets/XR"))
                AssetDatabase.CreateFolder("Assets", "XR");

            var settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(settings, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            AssetDatabase.SaveAssets();
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
            return settings;
        }

        static void EnsureXRLoader(
            XRGeneralSettingsPerBuildTarget container,
            BuildTargetGroup group,
            string loaderTypeName)
        {
            if (!container.HasSettingsForBuildTarget(group))
                container.CreateDefaultSettingsForBuildTarget(group);

            if (!container.HasManagerSettingsForBuildTarget(group))
                container.CreateDefaultManagerSettingsForBuildTarget(group);

            if (!XRPackageMetadataStore.IsLoaderAssigned(loaderTypeName, group))
            {
                bool ok = XRPackageMetadataStore.AssignLoader(
                    container.ManagerSettingsForBuildTarget(group),
                    loaderTypeName,
                    group);
                if (!ok)
                    throw new InvalidOperationException(
                        $"Không thể gán XR loader '{loaderTypeName}' cho {group}. " +
                        "Hãy kiểm tra package đã được cài đặt chưa.");
            }
        }

        static ARCoreSettings EnsureARCoreSettings()
        {
            var existing = ARCoreSettings.currentSettings;
            if (existing != null) return existing;

            // Tạo asset mới trong thư mục XR/Settings
            EnsureXRSettingsFolder();
            const string path = "Assets/XR/Settings/ARCoreSettings.asset";
            var loaded = AssetDatabase.LoadAssetAtPath<ARCoreSettings>(path);
            if (loaded != null)
            {
                ARCoreSettings.currentSettings = loaded;
                return loaded;
            }

            var settings = ScriptableObject.CreateInstance<ARCoreSettings>();
            AssetDatabase.CreateAsset(settings, path);
            AssetDatabase.SaveAssets();
            ARCoreSettings.currentSettings = settings;
            return settings;
        }

        static void EnsureXRSettingsFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/XR"))
                AssetDatabase.CreateFolder("Assets", "XR");
            if (!AssetDatabase.IsValidFolder("Assets/XR/Settings"))
                AssetDatabase.CreateFolder("Assets/XR", "Settings");
        }

        // -------------------------------------------------------------------------
        // URP Renderer Features
        // -------------------------------------------------------------------------

        static void ConfigureURP()
        {
            var mobileRenderer = FindRendererDataByName("Mobile_Renderer");
            if (mobileRenderer == null)
                throw new InvalidOperationException(
                    "Không tìm thấy Mobile_Renderer. " +
                    "Hãy dùng template URP Blank hoặc chạy 'AR Laser Tag/Tạo scene thử AR' trước.");

            var pcRenderer = FindRendererDataByName("PC_Renderer");
            if (pcRenderer == null)
                throw new InvalidOperationException("Không tìm thấy PC_Renderer.");

            // ARBackgroundRendererFeature → cả hai renderer
            EnsureRendererFeature<ARBackgroundRendererFeature>(mobileRenderer);
            EnsureRendererFeature<ARBackgroundRendererFeature>(pcRenderer);

            // ARCommandBufferSupportRendererFeature → chỉ Mobile_Renderer
            EnsureRendererFeature<ARCommandBufferSupportRendererFeature>(mobileRenderer);

            // Depth Priming Mode phải Disabled
            EnsureDepthPrimingDisabled(mobileRenderer);
            EnsureDepthPrimingDisabled(pcRenderer);

            // Mobile_RPAsset: HDR off, SRP Batcher on
            var mobileRpAsset = FindRPAssetByName("Mobile_RPAsset");
            if (mobileRpAsset != null)
            {
                mobileRpAsset.supportsHDR  = false;
                mobileRpAsset.useSRPBatcher = true;
                EditorUtility.SetDirty(mobileRpAsset);
                Verify(!mobileRpAsset.supportsHDR, "Mobile_RPAsset.supportsHDR phải tắt");
                Verify(mobileRpAsset.useSRPBatcher,  "Mobile_RPAsset.useSRPBatcher phải bật");
            }
            else
            {
                Debug.LogWarning("[ARLT] Không tìm thấy Mobile_RPAsset — bỏ qua cài đặt HDR/SRP Batcher.");
            }
        }

        static ScriptableRendererData FindRendererDataByName(string assetName)
        {
            var guids = AssetDatabase.FindAssets($"{assetName} t:ScriptableRendererData");
            if (guids.Length == 0) return null;
            return AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(
                AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        static UniversalRenderPipelineAsset FindRPAssetByName(string assetName)
        {
            var guids = AssetDatabase.FindAssets($"{assetName} t:UniversalRenderPipelineAsset");
            if (guids.Length == 0) return null;
            return AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        /// <summary>
        /// Thêm renderer feature kiểu T vào data nếu chưa có.
        /// Dùng hai bước: thêm sub-asset + SaveAssets, sau đó cập nhật map với localId thực.
        /// </summary>
        static void EnsureRendererFeature<T>(ScriptableRendererData data)
            where T : ScriptableRendererFeature
        {
            // Idempotent: kiểm tra kiểu T đã có chưa
            if (data.rendererFeatures.Any(f => f != null && f.GetType() == typeof(T)))
                return;

            var feature = ScriptableObject.CreateInstance<T>();
            feature.name = typeof(T).Name;

            // Sub-asset phải được thêm trước khi serialise
            AssetDatabase.AddObjectToAsset(feature, data);

            // Bước 1: thêm vào list và đặt map[i] = 0 (placeholder)
            var so          = new SerializedObject(data);
            var featuresProp = so.FindProperty("m_RendererFeatures");
            var mapProp      = so.FindProperty("m_RendererFeatureMap");

            if (featuresProp == null || mapProp == null)
                throw new InvalidOperationException(
                    $"Không tìm thấy m_RendererFeatures hoặc m_RendererFeatureMap trên {data.name}.");

            int idx = featuresProp.arraySize;
            featuresProp.arraySize = idx + 1;
            mapProp.arraySize      = idx + 1;
            featuresProp.GetArrayElementAtIndex(idx).objectReferenceValue = feature;
            mapProp.GetArrayElementAtIndex(idx).longValue = 0;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            // Bước 2: lấy localId thực và cập nhật map
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId) && localId != 0)
            {
                so      = new SerializedObject(data);
                mapProp = so.FindProperty("m_RendererFeatureMap");
                mapProp.GetArrayElementAtIndex(idx).longValue = localId;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
            }
            else
            {
                Debug.LogWarning(
                    $"[ARLT] Không lấy được localId cho {typeof(T).Name} trên {data.name}. " +
                    "Map sẽ được cập nhật tự động lần sau qua ValidateRendererFeatures.");
            }

            Debug.Log($"[ARLT] Đã thêm {typeof(T).Name} vào {data.name}.");
        }

        static void EnsureDepthPrimingDisabled(ScriptableRendererData data)
        {
            if (data is UniversalRendererData universalData &&
                universalData.depthPrimingMode != DepthPrimingMode.Disabled)
            {
                universalData.depthPrimingMode = DepthPrimingMode.Disabled;
                EditorUtility.SetDirty(data);
                Debug.Log($"[ARLT] Đặt depthPrimingMode = Disabled trên {data.name}.");
            }
        }

        // -------------------------------------------------------------------------
        // Tiện ích
        // -------------------------------------------------------------------------

        static void Verify(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException($"[ARLT] Xác nhận thất bại: {message}");
        }
    }
}
