using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Build APK thử, APK phát hành và AAB cho Google Play.
    /// Menu "AR Laser Tag" hoặc -executeMethod trong batch mode.
    /// Bản cho máy cũ (Android 9, chip 32-bit) chỉ có qua -executeMethod, vì phải đổi API đồ họa.
    ///
    /// Bản phát hành ký bằng khóa trong các biến môi trường ARLT_KEYSTORE, ARLT_KEYSTORE_PASS,
    /// ARLT_KEY_ALIAS và ARLT_KEY_PASS. Không đặt biến nào thì ký bằng khóa debug, chỉ để cài thử.
    ///
    /// Tham số dòng lệnh tuỳ chọn:
    ///   -buildOutput  &lt;đường_dẫn_apk&gt;    — mặc định nằm trong Builds/Android
    ///   -androidSdkRoot &lt;đường_dẫn&gt;      — ghi đè SDK root cho lần build này
    ///   -androidNdkRoot &lt;đường_dẫn&gt;      — ghi đè NDK root cho lần build này
    ///   -androidJdkRoot &lt;đường_dẫn&gt;      — ghi đè JDK root cho lần build này
    ///
    /// SDK/NDK/JDK root chỉ được áp dụng khi chạy trên Android platform (UNITY_ANDROID).
    /// Giá trị cũ được khôi phục ngay cả khi build thất bại.
    /// </summary>
    public static class AndroidBuilder
    {
        const string k_DevelopmentApk = "Builds/Android/ARLaserTag-dev.apk";
        const string k_ReleaseApk     = "Builds/Android/ARLaserTag-release.apk";
        const string k_OldPhoneApk    = "Builds/Android/ARLaserTag-may-cu.apk";
        const string k_ReleaseBundle  = "Builds/Android/ARLaserTag-release.aab";

        // Khoá EditorPrefs của Unity 6000.3 cho SDK/NDK/JDK. Preferences dùng chung cho mọi bản Unity 6
        // trên máy, và setter của AndroidExternalToolsSettings từ chối đường dẫn không tồn tại
        // (ví dụ SDK đi kèm chưa cài), nên phải khôi phục trực tiếp từng khoá.
        // Số 17 và R27C là phiên bản JDK/NDK mà Unity 6000.3 yêu cầu; đổi Unity thì phải kiểm tra lại.
        static readonly (string Key, bool IsFlag)[] k_ToolPreferenceKeys =
        {
            ("SdkUseEmbedded", true),
            ("AndroidSdkRoot", false),
            ("NdkUseEmbedded", true),
            ("AndroidNdkRootR27C", false),
            ("JdkUseEmbedded", true),
            ("Jdk17Path", false)
        };

        // -------------------------------------------------------------------------
        // Điểm vào công khai
        // -------------------------------------------------------------------------

        [MenuItem("AR Laser Tag/Build APK thử")]
        public static void BuildDevelopmentApk() => Build(k_DevelopmentApk, BuildOptions.Development);

        [MenuItem("AR Laser Tag/Build APK phát hành")]
        public static void BuildReleaseApk() => BuildRelease(k_ReleaseApk, false);

        [MenuItem("AR Laser Tag/Build AAB cho Google Play")]
        public static void BuildReleaseBundle() => BuildRelease(k_ReleaseBundle, true);

        /// <summary>
        /// APK chỉ để thử trên máy Android 9 hoặc chip 32-bit. ARCore đòi Android 10 khi dùng Vulkan,
        /// nên bản này chỉ dùng OpenGL ES 3. Cấu hình chính được trả lại sau khi build.
        /// </summary>
        public static void BuildOldPhoneApk()
        {
            AndroidSdkVersions minSdk = PlayerSettings.Android.minSdkVersion;
            AndroidArchitecture architectures = PlayerSettings.Android.targetArchitectures;
            bool autoGraphics = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            GraphicsDeviceType[] graphics = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            try
            {
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel28;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
                BuildRelease(k_OldPhoneApk, false);
            }
            finally
            {
                PlayerSettings.Android.minSdkVersion = minSdk;
                PlayerSettings.Android.targetArchitectures = architectures;
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, graphics);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, autoGraphics);
            }
        }

        static void BuildRelease(string defaultOutput, bool bundle)
        {
            bool bundleBefore = EditorUserBuildSettings.buildAppBundle;
            using (new ReleaseSigning())
            {
                try
                {
                    EditorUserBuildSettings.buildAppBundle = bundle;
                    // Dựng sạch, vì bộ đệm cũ có thể để sót mảnh dữ liệu thừa (xem RequireWholeSplits)
                    Build(defaultOutput, BuildOptions.CleanBuildCache);
                }
                finally
                {
                    EditorUserBuildSettings.buildAppBundle = bundleBefore;
                }
            }
        }

        /// <summary>Đưa khóa ký vào Player Settings trong lúc build rồi trả lại như cũ, để không lọt vào Git.</summary>
        sealed class ReleaseSigning : IDisposable
        {
            readonly bool _custom = PlayerSettings.Android.useCustomKeystore;
            readonly string _store = StoreNameProperty().stringValue;
            readonly string _alias = PlayerSettings.Android.keyaliasName;
            bool _changed;

            public ReleaseSigning()
            {
                string[] names = { "ARLT_KEYSTORE", "ARLT_KEYSTORE_PASS", "ARLT_KEY_ALIAS", "ARLT_KEY_PASS" };
                string[] values = names.Select(Environment.GetEnvironmentVariable).ToArray();
                string[] missing = names.Where((_, i) => string.IsNullOrEmpty(values[i])).ToArray();
                if (missing.Length == names.Length)
                {
                    PlayerSettings.Android.useCustomKeystore = false;
                    Debug.LogWarning("[ARLT] Chưa có khóa ký nên dùng khóa debug. Google Play sẽ từ chối file này.");
                    return;
                }
                if (missing.Length > 0)
                    throw new BuildFailedException($"[ARLT] Thiếu biến môi trường: {string.Join(", ", missing)}");
                if (!File.Exists(values[0]))
                    throw new BuildFailedException("[ARLT] Không tìm thấy file khóa ghi trong ARLT_KEYSTORE.");

                _changed = true;
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(values[0]);
                PlayerSettings.Android.keystorePass = values[1];
                PlayerSettings.Android.keyaliasName = values[2];
                PlayerSettings.Android.keyaliasPass = values[3];
            }

            public void Dispose()
            {
                PlayerSettings.Android.useCustomKeystore = _custom;
                if (!_changed)
                    return;
                PlayerSettings.Android.keyaliasName = _alias;
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";

                // Setter của Unity biến tên rỗng thành "{inproject}: ", nên trả thẳng giá trị gốc
                SerializedProperty store = StoreNameProperty();
                store.stringValue = _store;
                store.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }

            static SerializedProperty StoreNameProperty() =>
                new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0])
                    .FindProperty("AndroidKeystoreName");
        }

        static void Build(string defaultOutput, BuildOptions buildOptions)
        {
            string outputPath = CommandLineArg("-buildOutput", defaultOutput);

            // Đảm bảo thư mục đầu ra tồn tại
            string outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
                Directory.CreateDirectory(outputDir);

            // Lấy tham số đường dẫn SDK/NDK/JDK từ dòng lệnh
            string sdkRoot = CommandLineArg("-androidSdkRoot", null);
            string ndkRoot = CommandLineArg("-androidNdkRoot", null);
            string jdkRoot = CommandLineArg("-androidJdkRoot", null);

            // Lấy scenes đang được bật trong Build Settings
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
                throw new InvalidOperationException(
                    "[ARLT] Không có scene nào được bật trong Build Settings. " +
                    "Hãy chạy 'AR Laser Tag/Tạo scene thử AR' trước.");

            var options = new BuildPlayerOptions
            {
                scenes           = scenes,
                locationPathName = outputPath,
                target           = BuildTarget.Android,
                targetGroup      = BuildTargetGroup.Android,
                options          = buildOptions
            };

            // Thực hiện build với khôi phục SDK paths khi hoàn thành hoặc gặp lỗi
            ExecuteBuildWithSdkOverride(options, sdkRoot, ndkRoot, jdkRoot, outputPath);
        }

        // -------------------------------------------------------------------------
        // Thực hiện build
        // -------------------------------------------------------------------------

        static void ExecuteBuildWithSdkOverride(
            BuildPlayerOptions options,
            string sdkRoot, string ndkRoot, string jdkRoot,
            string outputPath)
        {
#if UNITY_ANDROID
            // Chỉ đụng tới Preferences khi có tham số ghi đè
            if (sdkRoot == null && ndkRoot == null && jdkRoot == null)
            {
                RunBuild(options, outputPath);
                return;
            }

            ToolPreference[] snapshot = k_ToolPreferenceKeys.Select(ToolPreference.Capture).ToArray();
            try
            {
                if (sdkRoot != null)
                    UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = sdkRoot;
                if (ndkRoot != null)
                    UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = ndkRoot;
                if (jdkRoot != null)
                    UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = jdkRoot;

                RunBuild(options, outputPath);
            }
            finally
            {
                foreach (ToolPreference preference in snapshot)
                    preference.Restore();
            }
#else
            // Khi không build trên Android platform, bỏ qua ghi đè SDK paths
            if (sdkRoot != null || ndkRoot != null || jdkRoot != null)
                Debug.LogWarning(
                    "[ARLT] Các tham số -androidSdkRoot/-androidNdkRoot/-androidJdkRoot " +
                    "chỉ có tác dụng khi active platform là Android.");

            RunBuild(options, outputPath);
#endif
        }

        /// <summary>Giá trị một khoá EditorPrefs trước khi build, kể cả trường hợp khoá chưa tồn tại.</summary>
        readonly struct ToolPreference
        {
            readonly string _key;
            readonly bool _isFlag;
            readonly bool _existed;
            readonly bool _flag;
            readonly string _text;

            ToolPreference(string key, bool isFlag)
            {
                _key = key;
                _isFlag = isFlag;
                _existed = EditorPrefs.HasKey(key);
                _flag = _existed && isFlag && EditorPrefs.GetBool(key);
                _text = _existed && !isFlag ? EditorPrefs.GetString(key) : null;
            }

            public static ToolPreference Capture((string Key, bool IsFlag) preference) =>
                new ToolPreference(preference.Key, preference.IsFlag);

            public void Restore()
            {
                if (!_existed)
                    EditorPrefs.DeleteKey(_key);
                else if (_isFlag)
                    EditorPrefs.SetBool(_key, _flag);
                else
                    EditorPrefs.SetString(_key, _text);
            }
        }

        static void RunBuild(BuildPlayerOptions options, string outputPath)
        {
            var timer = Stopwatch.StartNew();
            Debug.Log($"[ARLT] Bắt đầu build → {outputPath}");

            BuildReport report = BuildPipeline.BuildPlayer(options);
            timer.Stop();

            var summary = report.summary;

            // In cảnh báo
            int warnings = summary.totalWarnings;
            int errors   = summary.totalErrors;
            if (warnings > 0)
                Debug.LogWarning($"[ARLT] Build có {warnings} cảnh báo.");

            // summary.totalSize gồm cả file trung gian nên lấy kích thước thật của file đầu ra
            string sizeStr = File.Exists(outputPath)
                ? $"{new FileInfo(outputPath).Length / (1024.0 * 1024.0):F1} MB"
                : "không có file";

            Debug.Log(
                $"[ARLT] Kết quả build: {summary.result} | " +
                $"Kích thước: {sizeStr} | " +
                $"Thời gian: {timer.Elapsed.TotalSeconds:F1}s | " +
                $"Lỗi: {errors} | Cảnh báo: {warnings}");

            if (summary.result != BuildResult.Succeeded)
            {
                // Ghi chi tiết lỗi trước khi ném ngoại lệ
                foreach (var step in report.steps)
                {
                    foreach (var msg in step.messages)
                    {
                        if (msg.type == LogType.Error || msg.type == LogType.Exception)
                            Debug.LogError($"[ARLT Build] {step.name}: {msg.content}");
                    }
                }

                throw new BuildFailedException(
                    $"[ARLT] Build thất bại: {summary.result} — {errors} lỗi, {warnings} cảnh báo.");
            }

            RequireWholeSplits(outputPath);
            Debug.Log($"[ARLT] Build thành công! File đã lưu tại: {Path.GetFullPath(outputPath)}");
        }

        /// <summary>
        /// Unity cắt file lớn thành các mảnh .split0, .split1… dài bằng nhau, chỉ mảnh cuối được ngắn hơn.
        /// Sót một mảnh của lần build trước thì game treo ở màn hình tối khi mở mà không báo lỗi nào.
        /// </summary>
        static void RequireWholeSplits(string outputPath)
        {
            const long splitBytes = 1024 * 1024;
            using ZipArchive archive = ZipFile.OpenRead(outputPath);
            var files = archive.Entries
                .Select(e => (match: Regex.Match(e.FullName, @"^(.+)\.split(\d+)$"), e.Length))
                .Where(e => e.match.Success)
                .GroupBy(e => e.match.Groups[1].Value, e => (index: int.Parse(e.match.Groups[2].Value), e.Length));
            foreach (var file in files)
            {
                var splits = file.OrderBy(s => s.index).ToList();
                for (int i = 0; i < splits.Count; i++)
                {
                    if (splits[i].index != i || (i < splits.Count - 1 && splits[i].Length != splitBytes))
                        throw new BuildFailedException(
                            $"[ARLT] {file.Key} có mảnh thừa hoặc thiếu ở mảnh {i}, game sẽ không mở được. " +
                            "Hãy đóng Unity, xóa thư mục Library/Bee rồi build lại.");
                }
            }
        }

        // -------------------------------------------------------------------------
        // Tiện ích dòng lệnh
        // -------------------------------------------------------------------------

        /// <summary>
        /// Tìm giá trị của tham số dòng lệnh theo tên (ví dụ: -buildOutput path/to/out.apk).
        /// Trả về <paramref name="defaultValue"/> nếu không tìm thấy.
        /// </summary>
        static string CommandLineArg(string argName, string defaultValue)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], argName, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return defaultValue;
        }
    }
}
