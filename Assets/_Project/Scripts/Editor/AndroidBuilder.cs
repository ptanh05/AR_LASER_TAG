using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Tiện ích build APK phát triển cho Android.
    /// Menu "AR Laser Tag/Build APK thử" hoặc -executeMethod trong batch mode.
    ///
    /// Tham số dòng lệnh tuỳ chọn:
    ///   -buildOutput  &lt;đường_dẫn_apk&gt;    — đầu ra mặc định: Builds/Android/ARLaserTag-dev.apk
    ///   -androidSdkRoot &lt;đường_dẫn&gt;      — ghi đè SDK root cho lần build này
    ///   -androidNdkRoot &lt;đường_dẫn&gt;      — ghi đè NDK root cho lần build này
    ///   -androidJdkRoot &lt;đường_dẫn&gt;      — ghi đè JDK root cho lần build này
    ///
    /// SDK/NDK/JDK root chỉ được áp dụng khi chạy trên Android platform (UNITY_ANDROID).
    /// Giá trị cũ được khôi phục ngay cả khi build thất bại.
    /// </summary>
    public static class AndroidBuilder
    {
        const string k_DefaultOutput = "Builds/Android/ARLaserTag-dev.apk";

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
        public static void BuildDevelopmentApk()
        {
            string outputPath = CommandLineArg("-buildOutput", k_DefaultOutput);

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
                options          = BuildOptions.Development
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
            Debug.Log($"[ARLT] Bắt đầu build APK → {outputPath}");

            BuildReport report = BuildPipeline.BuildPlayer(options);
            timer.Stop();

            var summary = report.summary;

            // In cảnh báo
            int warnings = summary.totalWarnings;
            int errors   = summary.totalErrors;
            if (warnings > 0)
                Debug.LogWarning($"[ARLT] Build có {warnings} cảnh báo.");

            // summary.totalSize gồm cả file trung gian nên lấy kích thước thật của APK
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

            Debug.Log($"[ARLT] Build thành công! APK đã lưu tại: {Path.GetFullPath(outputPath)}");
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
