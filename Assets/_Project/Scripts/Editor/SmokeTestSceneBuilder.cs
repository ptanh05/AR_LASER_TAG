#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Weapons;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Object = UnityEngine.Object;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Tạo scene ARSmokeTest.unity bằng code, bao gồm mọi đối tượng và tham chiếu.
    /// Dùng menu "AR Laser Tag → Tạo scene thử AR" hoặc -executeMethod trong batch mode.
    /// </summary>
    public static class SmokeTestSceneBuilder
    {
        const string k_ScenePath         = "Assets/_Project/Scenes/ARSmokeTest.unity";
        const string k_SettingsPath      = "Assets/_Project/ScriptableObjects/ArTrackingSettings.asset";
        const string k_CalibSettingsPath = "Assets/_Project/ScriptableObjects/CalibrationSettings.asset";
        const string k_FontDir           = "Assets/_Project/Art/Fonts";
        const string k_FontPath          = "Assets/_Project/Art/Fonts/ARLaserTag_Vi.asset";
        const string k_SourceFont        = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

        // Màu sắc giao diện
        static readonly Color k_DarkPanelColor  = new Color(0.05f, 0.05f, 0.05f, 0.88f);
        static readonly Color k_StatusBarColor  = new Color(0.05f, 0.05f, 0.05f, 0.72f);
        static readonly Color k_AccentColor     = new Color(0f, 0.898f, 1f);       // #00E5FF
        static readonly Color k_SecondaryColor  = new Color(0.2f, 0.6f, 1f);
        static readonly Color k_ButtonTextColor = Color.black;
        static readonly Color k_FireColor       = new Color(1f, 0.54f, 0f);        // #FF8A00

        // Kích thước tối thiểu touch target (đơn vị UI với CanvasScaler 1920×1080)
        const float k_MinTouchTargetH = 136f; // ≈ 48 dp trên điện thoại 1080p–1440p

        const float k_StatusBarWidth = 1200f;
        const float k_BannerTop      = 200f; // ngay dưới thanh trạng thái hai dòng

        const string k_ForceRebuildArg = "-forceRebuildScene";

        static bool s_PendingBuild;

        // -------------------------------------------------------------------------
        // Điểm vào từ menu Unity
        // -------------------------------------------------------------------------

        [MenuItem("AR Laser Tag/Tạo scene thử AR")]
        public static void Build()
        {
            if (!EnsureTMPEssentials())
            {
                // TMP đang được import bất đồng bộ; BuildInternal() sẽ được gọi
                // qua callback importPackageCompleted khi import xong.
                Debug.Log("[ARLT] Đang import TMP Essential Resources, scene sẽ được tạo tự động sau đó…");
                return;
            }
            BuildInternal();
        }

        // -------------------------------------------------------------------------
        // Điểm vào thứ hai (batch mode — pass 2)
        // -------------------------------------------------------------------------

        /// <summary>
        /// Gọi phương thức này bằng -executeMethod trong lần chạy Unity thứ hai nếu
        /// TMP Essential Resources chưa được import ở lần chạy trước (pass-1 thiếu TMP).
        /// Ví dụ: -executeMethod ARLaserTag.Editor.SmokeTestSceneBuilder.BuildAfterTMPImport
        /// </summary>
        public static void BuildAfterTMPImport()
        {
            if (!File.Exists(k_SourceFont))
                throw new InvalidOperationException(
                    $"LiberationSans.ttf không tồn tại tại '{k_SourceFont}'. " +
                    "Hãy import TMP Essential Resources trước (Window > TextMeshPro > Import TMP Essential Resources).");
            BuildInternal();
        }

        // -------------------------------------------------------------------------
        // Đảm bảo TMP Essentials đã được import
        // -------------------------------------------------------------------------

        /// <returns>true nếu TMP đã sẵn sàng; false nếu đang import bất đồng bộ.</returns>
        static bool EnsureTMPEssentials()
        {
            if (File.Exists(k_SourceFont))
                return true;

            // Thử tìm package theo đường dẫn UPM chuẩn
            string pkgDir = Path.GetFullPath("Packages/com.unity.ugui");
            string pkgFile = Path.Combine(pkgDir, "Package Resources", "TMP Essential Resources.unitypackage");

            if (!File.Exists(pkgFile))
                throw new InvalidOperationException(
                    $"Không tìm thấy TMP Essential Resources.unitypackage tại:\n{pkgFile}");

            s_PendingBuild = true;
            AssetDatabase.importPackageCompleted += OnTMPImportCompleted;
            AssetDatabase.importPackageFailed    += OnTMPImportFailed;
            AssetDatabase.ImportPackage(pkgFile, false);

            // Luôn trả về false: nếu callback đã kích hoạt đồng bộ bên trong
            // ImportPackage, BuildInternal() đã được gọi từ callback rồi.
            // Nếu async, callback sẽ gọi BuildInternal() sau.
            // Cả hai trường hợp Build() đều không gọi lại BuildInternal().
            return false;
        }

        static void OnTMPImportCompleted(string packageName)
        {
            if (packageName != "TMP Essential Resources") return;
            AssetDatabase.importPackageCompleted -= OnTMPImportCompleted;
            AssetDatabase.importPackageFailed    -= OnTMPImportFailed;
            if (s_PendingBuild)
            {
                s_PendingBuild = false;
                BuildInternal();
            }
        }

        static void OnTMPImportFailed(string packageName, string error)
        {
            if (packageName != "TMP Essential Resources") return;
            AssetDatabase.importPackageCompleted -= OnTMPImportCompleted;
            AssetDatabase.importPackageFailed    -= OnTMPImportFailed;
            s_PendingBuild = false;

            // Ngoại lệ ném từ callback của Unity không làm batch mode trả mã lỗi, nên phải tự thoát.
            Debug.LogError($"[ARLT] Import TMP Essential Resources lỗi: {error}");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }

        // -------------------------------------------------------------------------
        // Xây dựng scene
        // -------------------------------------------------------------------------

        static void BuildInternal()
        {
            // Không bao giờ ghi đè scene đang có mà không được xác nhận
            if (File.Exists(k_ScenePath))
            {
                if (Application.isBatchMode)
                {
                    if (Array.IndexOf(Environment.GetCommandLineArgs(), k_ForceRebuildArg) < 0)
                        throw new InvalidOperationException(
                            $"[ARLT] Scene '{k_ScenePath}' đã tồn tại. Thêm {k_ForceRebuildArg} nếu muốn ghi đè.");
                }
                else if (!EditorUtility.DisplayDialog(
                    "Ghi đè scene?",
                    $"Scene '{k_ScenePath}' đã tồn tại. Ghi đè?",
                    "Ghi đè",
                    "Hủy"))
                    return;
            }

            EnsureFolder("Assets/_Project/Scenes");
            EnsureFolder("Assets/_Project/ScriptableObjects");
            EnsureFolder("Assets/_Project/Art");
            EnsureFolder(k_FontDir);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- 1. AR Session (component disabled) + AR Input Manager ----
            var arSessionGo  = new GameObject("AR Session");
            var arSession    = arSessionGo.AddComponent<ARSession>();
            arSessionGo.AddComponent<ARInputManager>();
            // ARSession phải disabled; ARSessionManager sẽ bật nó khi vào giai đoạn Starting.
            arSession.enabled = false;

            // ---- 2. XR Origin → Camera Offset → Main Camera ----
            var xrOriginGo = new GameObject("XR Origin");
            var xrOrigin   = xrOriginGo.AddComponent<XROrigin>();

            var camOffsetGo = new GameObject("Camera Offset");
            camOffsetGo.transform.SetParent(xrOriginGo.transform, false);

            var arCameraGo = new GameObject("Main Camera");
            arCameraGo.transform.SetParent(camOffsetGo.transform, false);

            var cam = arCameraGo.AddComponent<Camera>();
            cam.tag              = "MainCamera";
            cam.clearFlags       = CameraClearFlags.Color;
            cam.backgroundColor  = Color.black;
            cam.nearClipPlane    = 0.1f;   // phù hợp cho AR cầm tay
            cam.farClipPlane     = 20f;

            arCameraGo.AddComponent<AudioListener>();
            arCameraGo.AddComponent<ARCameraManager>();
            arCameraGo.AddComponent<ARCameraBackground>();

            var tpd = arCameraGo.AddComponent<TrackedPoseDriver>();
            var posAction = new InputAction(
                "Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
            posAction.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rotAction = new InputAction(
                "Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
            rotAction.AddBinding("<HandheldARInputDevice>/deviceRotation");
            tpd.positionInput = new InputActionProperty(posAction);
            tpd.rotationInput = new InputActionProperty(rotAction);

            xrOrigin.CameraFloorOffsetObject = camOffsetGo;
            xrOrigin.Camera = cam;

            // ---- 2b. AR Manager trên XR Origin ----

            // ARPlaneManager: chỉ phát hiện mặt phẳng ngang, không có prefab
            var arPlaneManager = xrOriginGo.AddComponent<ARPlaneManager>();
            {
                var so = new SerializedObject(arPlaneManager);
                var modeProp = so.FindProperty("m_DetectionMode");
                if (modeProp == null)
                    throw new ArgumentException(
                        "Không tìm thấy property 'm_DetectionMode' trên ARPlaneManager. " +
                        "Hãy kiểm tra phiên bản AR Foundation.");
                modeProp.intValue = (int)PlaneDetectionMode.Horizontal;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ARTrackedImageManager: thư viện marker, bị tắt trong scene (ARMarkerTracker bật khi cần)
            var markerLibrary = ArenaMarkerLibraryBuilder.GetOrCreate();
            var arTrackedImageManager = xrOriginGo.AddComponent<ARTrackedImageManager>();
            {
                var so = new SerializedObject(arTrackedImageManager);
                SetObjectProp(so, "m_SerializedLibrary", markerLibrary);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            arTrackedImageManager.enabled = false;

            // ARAnchorManager: không có prefab, để default
            xrOriginGo.AddComponent<ARAnchorManager>();

            // ---- 3. Ánh sáng định hướng ----
            var lightGo = new GameObject("Directional Light");
            var light   = lightGo.AddComponent<Light>();
            light.type      = LightType.Directional;
            light.intensity = 1f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // ---- 4. EventSystem với InputSystemUIInputModule ----
            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<InputSystemUIInputModule>();

            // ---- 5. Canvas ----
            var canvasGo = new GameObject("Canvas");
            var canvas   = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight  = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // Tâm ngắm nằm ngoài vùng an toàn để đúng giữa màn hình, và nằm dưới mọi bảng.
            var (crosshair, hitMarks) = BuildCrosshair(canvasGo.transform);

            // Safe-area container: căn chỉnh theo vùng an toàn của notch / gesture bar
            var safeAreaGo = new GameObject("SafeArea");
            safeAreaGo.transform.SetParent(canvasGo.transform, false);
            var safeAreaRt = safeAreaGo.AddComponent<RectTransform>();
            SetFullStretch(safeAreaRt);
            safeAreaGo.AddComponent<SafeAreaFitter>();

            // ---- 6. Font asset ----
            var fontAsset = GetOrCreateFontAsset();

            // Thứ tự con trong SafeArea: SessionStatus → CalibrationPanel → ShootingHud → ArenaSetupPanel → SafetyWarning (vẽ trên cùng)

            // ---- 7. Session Status Panel ----
            var statusPanelGo = BuildSessionStatusPanel(safeAreaGo.transform, fontAsset);
            var statusPanel   = statusPanelGo.AddComponent<SessionStatusPanel>();
            WireSessionStatusPanel(statusPanel, statusPanelGo);

            // ---- 8. Calibration Panel và Arena Setup Panel ----
            var (calibPanelGo, calibContent,
                 calibInstructionText, calibResultText,
                 calibStartBtn, calibStartBtnLabel, calibCheckBtn,
                 calibTapeRow, calibTapeMinusBtn, calibTapeText, calibTapePlusBtn,
                 calibDriftBtn, calibContinueBtn)
                 = BuildCalibrationPanel(safeAreaGo.transform, fontAsset);
            var calibPanel = calibPanelGo.AddComponent<CalibrationPanel>();
            {
                var so = new SerializedObject(calibPanel);
                SetObjectProp(so, "_content",         calibContent);
                SetObjectProp(so, "_instructionText", calibInstructionText);
                SetObjectProp(so, "_resultText",      calibResultText);
                SetObjectProp(so, "_startButton",     calibStartBtn);
                SetObjectProp(so, "_startButtonLabel", calibStartBtnLabel);
                SetObjectProp(so, "_checkButton",     calibCheckBtn);
                SetObjectProp(so, "_tapeRow",         calibTapeRow);
                SetObjectProp(so, "_tapeMinusButton", calibTapeMinusBtn);
                SetObjectProp(so, "_tapeText",        calibTapeText);
                SetObjectProp(so, "_tapePlusButton",  calibTapePlusBtn);
                SetObjectProp(so, "_driftButton",     calibDriftBtn);
                SetObjectProp(so, "_continueButton",  calibContinueBtn);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            // Bảng đặt sân nằm trên giao diện bắn vì nó chứa cảnh báo biên, phải luôn thấy được.
            var shootingHud = BuildShootingHud(safeAreaGo.transform, fontAsset, crosshair, hitMarks);
            var arenaSetupPanel = BuildArenaSetupPanel(safeAreaGo.transform, fontAsset);

            // ---- 9. Safety Warning Panel (sibling cuối = vẽ trên calibration panel) ----
            var safetyPanelGo = BuildSafetyWarningPanel(safeAreaGo.transform, fontAsset);
            var safetyPanel   = safetyPanelGo.AddComponent<SafetyWarningPanel>();
            WireSafetyWarningPanel(safetyPanel, safetyPanelGo);

            // ---- 10. ScriptableObject cài đặt tracking ----
            var trackingSettings = GetOrCreateTrackingSettings();

            // ---- 11. AR Session Manager ----
            var arManagerGo    = new GameObject("AR Session Manager");
            var arSessionMgr   = arManagerGo.AddComponent<ARSessionManager>();
            {
                var so = new SerializedObject(arSessionMgr);
                SetObjectProp(so, "_session",  arSession);
                SetObjectProp(so, "_settings", trackingSettings);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---- 12. AR Tracking Monitor ----
            var trackingMonitorGo = new GameObject("AR Tracking Monitor");
            var trackingMonitor   = trackingMonitorGo.AddComponent<ARTrackingMonitor>();
            {
                var so = new SerializedObject(trackingMonitor);
                SetObjectProp(so, "_settings", trackingSettings);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---- 13. CalibrationSettings asset ----
            var calibSettings = GetOrCreateCalibrationSettings();

            // ---- 14. Arena Calibration (ARMarkerTracker, ARAnchorProvider, ArenaCalibrationBehaviour) ----
            var arenaCalibGo = new GameObject("Arena Calibration");
            var arMarkerTracker   = arenaCalibGo.AddComponent<ARMarkerTracker>();
            var arAnchorProvider  = arenaCalibGo.AddComponent<ARAnchorProvider>();
            var arenaCalibBehav   = arenaCalibGo.AddComponent<ArenaCalibrationBehaviour>();
            {
                var so = new SerializedObject(arMarkerTracker);
                SetObjectProp(so, "_imageManager", arTrackedImageManager);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            {
                var arAnchorManager = xrOriginGo.GetComponent<ARAnchorManager>();
                var so = new SerializedObject(arAnchorProvider);
                SetObjectProp(so, "_anchorManager", arAnchorManager);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            {
                var so = new SerializedObject(arenaCalibBehav);
                SetObjectProp(so, "_settings",         calibSettings);
                SetObjectProp(so, "_markerTracker",    arMarkerTracker);
                SetObjectProp(so, "_anchorProvider",   arAnchorProvider);
                SetObjectProp(so, "_trackingMonitor",  trackingMonitor);
                SetObjectProp(so, "_arCamera",         arCameraGo.transform);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---- 15. AR Plane Detector (ArPlaneDetector) ----
            var arPlaneDetectorGo = new GameObject("AR Plane Detector");
            var arPlaneDetector   = arPlaneDetectorGo.AddComponent<ArPlaneDetector>();
            {
                var so = new SerializedObject(arPlaneDetector);
                SetObjectProp(so, "_planeManager", arPlaneManager);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---- 15b. Sân chơi: đường viền, cột góc, mục tiêu và cảnh báo biên ----
            var arenaView       = BuildArenaView();
            var boundaryMonitor = arenaView.gameObject.AddComponent<ArenaBoundaryMonitor>();

            // ---- 15c. Súng và hiệu ứng bắn ----
            var weapons = BuildPlayerWeapons();

            // ---- 16. App Bootstrap ----
            var bootstrapGo = new GameObject("App Bootstrap");
            var bootstrap   = bootstrapGo.AddComponent<AppBootstrap>();
            {
                var so = new SerializedObject(bootstrap);
                SetObjectProp(so, "_sessionManager",      arSessionMgr);
                SetObjectProp(so, "_trackingMonitor",     trackingMonitor);
                SetObjectProp(so, "_arCamera",            cam);
                SetObjectProp(so, "_safetyWarningPanel",  safetyPanel);
                SetObjectProp(so, "_sessionStatusPanel",  statusPanel);
                SetObjectProp(so, "_calibration",         arenaCalibBehav);
                SetObjectProp(so, "_planeDetector",       arPlaneDetector);
                SetObjectProp(so, "_calibrationPanel",    calibPanel);
                SetObjectProp(so, "_arenaView",           arenaView);
                SetObjectProp(so, "_boundaryMonitor",     boundaryMonitor);
                SetObjectProp(so, "_arenaSetupPanel",     arenaSetupPanel);
                SetObjectProp(so, "_weapons",             weapons);
                SetObjectProp(so, "_shootingHud",         shootingHud);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---- Lưu scene ----
            EditorSceneManager.SaveScene(scene, k_ScenePath);

            // Đặt scene này là scene duy nhất trong Build Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(k_ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[ARLT] Scene ARSmokeTest đã được tạo tại: {k_ScenePath}");
        }

        // -------------------------------------------------------------------------
        // Xây dựng Safety Warning Panel
        // -------------------------------------------------------------------------

        static GameObject BuildSafetyWarningPanel(Transform parent, TMP_FontAsset font)
        {
            // Panel nền tối
            var panelGo = new GameObject("SafetyWarningPanel");
            panelGo.transform.SetParent(parent, false);
            var panelRt = panelGo.AddComponent<RectTransform>();
            SetFullStretch(panelRt);

            var panelImg = panelGo.AddComponent<Image>();
            panelImg.color = k_DarkPanelColor;

            // Layout thẳng đứng để xếp text và button
            var vl = panelGo.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment        = TextAnchor.MiddleCenter;
            vl.padding               = new RectOffset(60, 60, 80, 80);
            vl.spacing               = 40f;
            vl.childControlWidth     = true;
            vl.childControlHeight    = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            // Text cảnh báo
            var textGo = new GameObject("WarningText");
            textGo.transform.SetParent(panelGo.transform, false);
            textGo.AddComponent<RectTransform>();

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.font       = font;
            tmp.fontSize   = 36f;
            tmp.color      = Color.white;
            tmp.alignment  = TextAlignmentOptions.Left;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.richText   = true;

            // Nút "Đã hiểu"
            var btnGo = BuildButton(panelGo.transform, font,
                label: "Đã hiểu — bắt đầu",
                bgColor: k_AccentColor,
                textColor: k_ButtonTextColor);

            return panelGo;
        }

        static void WireSafetyWarningPanel(SafetyWarningPanel panel, GameObject panelGo)
        {
            var so = new SerializedObject(panel);
            SetObjectProp(so, "_warningText",  panelGo.GetComponentInChildren<TextMeshProUGUI>());
            SetObjectProp(so, "_acceptButton", panelGo.GetComponentInChildren<Button>());
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // -------------------------------------------------------------------------
        // Xây dựng Session Status Panel
        // -------------------------------------------------------------------------

        static GameObject BuildSessionStatusPanel(Transform parent, TMP_FontAsset font)
        {
            var panelGo = new GameObject("SessionStatusPanel");
            panelGo.transform.SetParent(parent, false);
            var panelRt = panelGo.AddComponent<RectTransform>();
            SetFullStretch(panelRt);

            // Gốc panel trong suốt để không che hình camera AR; chỉ có một thanh gọn ở mép trên.
            var barGo = new GameObject("StatusBar");
            barGo.transform.SetParent(panelGo.transform, false);
            var barRt = barGo.AddComponent<RectTransform>();
            barRt.anchorMin        = new Vector2(0.5f, 1f);
            barRt.anchorMax        = new Vector2(0.5f, 1f);
            barRt.pivot            = new Vector2(0.5f, 1f);
            barRt.anchoredPosition = new Vector2(0f, -24f);
            barRt.sizeDelta        = new Vector2(k_StatusBarWidth, 0f);

            var barImg = barGo.AddComponent<Image>();
            barImg.color = k_StatusBarColor;
            barImg.raycastTarget = false;

            var vl = barGo.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment         = TextAnchor.UpperCenter;
            vl.padding                = new RectOffset(32, 32, 20, 20);
            vl.spacing                = 12f;
            vl.childControlWidth      = true;
            vl.childControlHeight     = true;
            vl.childForceExpandWidth  = true;
            vl.childForceExpandHeight = false;

            var fitter = barGo.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;

            // Text trạng thái chính
            var statusGo = new GameObject("StatusText");
            statusGo.transform.SetParent(barGo.transform, false);
            statusGo.AddComponent<RectTransform>();
            var statusTmp = statusGo.AddComponent<TextMeshProUGUI>();
            statusTmp.font             = font;
            statusTmp.fontSize         = 40f;
            statusTmp.color            = Color.white;
            statusTmp.alignment        = TextAlignmentOptions.Center;
            statusTmp.textWrappingMode = TextWrappingModes.Normal;
            statusTmp.raycastTarget    = false;

            // Text chẩn đoán kỹ thuật
            var diagGo = new GameObject("DiagnosticsText");
            diagGo.transform.SetParent(barGo.transform, false);
            diagGo.AddComponent<RectTransform>();
            var diagTmp = diagGo.AddComponent<TextMeshProUGUI>();
            diagTmp.font          = font;
            diagTmp.fontSize      = 28f;
            diagTmp.color         = new Color(0.8f, 0.8f, 0.8f);
            diagTmp.alignment     = TextAlignmentOptions.Center;
            diagTmp.raycastTarget = false;

            // Nút "Thử lại"
            BuildButton(barGo.transform, font,
                label: "Thử lại",
                bgColor: k_AccentColor,
                textColor: k_ButtonTextColor,
                name: "RetryButton");

            // Nút "Mở Cài đặt"
            BuildButton(barGo.transform, font,
                label: "Mở Cài đặt",
                bgColor: new Color(1f, 0.4f, 0.1f),
                textColor: k_ButtonTextColor,
                name: "SettingsButton");

            // Panel bắt đầu ẩn; AppBootstrap sẽ gọi Setup() để hiện.
            panelGo.SetActive(false);
            return panelGo;
        }

        static void WireSessionStatusPanel(SessionStatusPanel panel, GameObject panelGo)
        {
            var tmps    = panelGo.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
            var buttons = panelGo.GetComponentsInChildren<Button>(includeInactive: true);

            if (tmps.Length < 2)
                throw new InvalidOperationException("SessionStatusPanel phải có ít nhất 2 TMP_Text.");
            if (buttons.Length < 2)
                throw new InvalidOperationException("SessionStatusPanel phải có ít nhất 2 Button.");

            var so = new SerializedObject(panel);
            SetObjectProp(so, "_statusText",        tmps[0]);
            SetObjectProp(so, "_diagnosticsText",   tmps[1]);
            SetObjectProp(so, "_retryButton",       buttons[0]);
            SetObjectProp(so, "_openSettingsButton", buttons[1]);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // -------------------------------------------------------------------------
        // Xây dựng Calibration Panel
        // -------------------------------------------------------------------------

        /// <summary>
        /// Tạo CalibrationPanel với bố cục thanh dưới màn hình. Trả về tham chiếu tường minh đến
        /// mọi phần tử cần wire — không dùng GetComponentsInChildren theo chỉ số.
        /// _content bắt đầu ở trạng thái ẩn; root panel luôn hiển thị.
        /// </summary>
        static (
            GameObject panelRoot,
            GameObject content,
            TextMeshProUGUI instructionText,
            TextMeshProUGUI resultText,
            Button startButton,
            TextMeshProUGUI startButtonLabel,
            Button checkButton,
            GameObject tapeRow,
            Button tapeMinusButton,
            TextMeshProUGUI tapeText,
            Button tapePlusButton,
            Button driftButton,
            Button continueButton
        ) BuildCalibrationPanel(Transform parent, TMP_FontAsset font)
        {
            // Panel root: trong suốt, luôn active, full-stretch trong SafeArea
            var panelRoot = new GameObject("CalibrationPanel");
            panelRoot.transform.SetParent(parent, false);
            var panelRootRt = panelRoot.AddComponent<RectTransform>();
            SetFullStretch(panelRootRt);

            // _content: thanh tối ở đáy, kích thước dọc tự động, bắt đầu ẩn
            var content = BuildBottomBar(panelRoot.transform);

            var instructionTmp = BuildText("InstructionText", content.transform, font, 36f, Color.white);
            var resultTmp = BuildText("ResultText", content.transform, font, 28f, new Color(0.8f, 0.8f, 0.8f));

            // Hàng đo: – | thước đo | + | Kiểm tra marker B | Đo độ trôi
            var tapeRow = BuildRow("TapeRow", content.transform);
            var tapeMinusBtn = BuildStepButton(tapeRow, font, "–", "TapeMinusButton");
            var tapeTmp = BuildRowText("TapeText", tapeRow, font, "Thước đo từ A đến B: 5,00 m");
            var tapePlusBtn = BuildStepButton(tapeRow, font, "+", "TapePlusButton");
            var checkBtn = BuildRowButton(tapeRow, font, "Kiểm tra bằng marker B", k_SecondaryColor, "CheckButton");
            var driftBtn = BuildRowButton(tapeRow, font, "Đo độ trôi", k_SecondaryColor, "DriftButton");

            // Hàng lệnh: Bắt đầu / Căn chỉnh lại | Đặt sân
            var buttonRow = BuildRow("ButtonRow", content.transform);
            var startBtn = BuildRowButton(buttonRow, font, "Bắt đầu căn chỉnh", k_AccentColor, "StartButton");
            var startBtnLabel = startBtn.GetComponentInChildren<TextMeshProUGUI>();
            var continueBtn = BuildRowButton(buttonRow, font, "Đặt sân", k_AccentColor, "ContinueButton");

            // _content ẩn ban đầu; AppBootstrap sẽ gọi Setup() để hiện khi phiên AR chạy
            content.SetActive(false);

            return (panelRoot, content,
                    instructionTmp, resultTmp,
                    startBtn, startBtnLabel, checkBtn,
                    tapeRow.gameObject, tapeMinusBtn, tapeTmp, tapePlusBtn,
                    driftBtn, continueBtn);
        }

        // -------------------------------------------------------------------------
        // Xây dựng Arena Setup Panel
        // -------------------------------------------------------------------------

        static ArenaSetupPanel BuildArenaSetupPanel(Transform parent, TMP_FontAsset font)
        {
            var panelRoot = new GameObject("ArenaSetupPanel");
            panelRoot.transform.SetParent(parent, false);
            SetFullStretch(panelRoot.AddComponent<RectTransform>());

            var content = BuildBottomBar(panelRoot.transform);
            var instructionTmp = BuildText("InstructionText", content.transform, font, 36f, Color.white);

            // Hàng kích thước: – | rộng | + | – | dài | +
            var sizeRow = BuildRow("SizeRow", content.transform);
            var widthMinusBtn  = BuildStepButton(sizeRow, font, "–", "WidthMinusButton");
            var widthTmp       = BuildRowText("WidthText", sizeRow, font, "Rộng: 4,0 m");
            var widthPlusBtn   = BuildStepButton(sizeRow, font, "+", "WidthPlusButton");
            var lengthMinusBtn = BuildStepButton(sizeRow, font, "–", "LengthMinusButton");
            var lengthTmp      = BuildRowText("LengthText", sizeRow, font, "Dài: 5,0 m");
            var lengthPlusBtn  = BuildStepButton(sizeRow, font, "+", "LengthPlusButton");

            var buttonRow = BuildRow("ButtonRow", content.transform);
            var markerBtn  = BuildRowButton(buttonRow, font, "Kiểm tra marker", k_SecondaryColor, "MarkerButton");
            var editBtn    = BuildRowButton(buttonRow, font, "Chỉnh lại sân", k_SecondaryColor, "EditButton");
            var confirmBtn = BuildRowButton(buttonRow, font, "Xác nhận sân", k_AccentColor, "ConfirmButton");
            var playBtn    = BuildRowButton(buttonRow, font, "Bắt đầu tập bắn", k_AccentColor, "PlayButton");
            content.SetActive(false);

            // Dải cảnh báo biên nằm ngay dưới thanh trạng thái, hiện độc lập với phần nội dung.
            var bannerGo = new GameObject("BoundaryBanner");
            bannerGo.transform.SetParent(panelRoot.transform, false);
            var bannerRt = bannerGo.AddComponent<RectTransform>();
            bannerRt.anchorMin = bannerRt.anchorMax = bannerRt.pivot = new Vector2(0.5f, 1f);
            bannerRt.anchoredPosition = new Vector2(0f, -k_BannerTop);
            bannerRt.sizeDelta        = new Vector2(k_StatusBarWidth, 110f);
            var bannerImg = bannerGo.AddComponent<Image>();
            bannerImg.raycastTarget = false;
            var bannerTmp = BuildText("BoundaryText", bannerGo.transform, font, 44f, Color.white);
            bannerTmp.fontStyle = FontStyles.Bold;
            SetFullStretch(bannerTmp.rectTransform);
            bannerGo.SetActive(false);

            var panel = panelRoot.AddComponent<ArenaSetupPanel>();
            var so = new SerializedObject(panel);
            SetObjectProp(so, "_content",           content);
            SetObjectProp(so, "_instructionText",   instructionTmp);
            SetObjectProp(so, "_sizeRow",           sizeRow.gameObject);
            SetObjectProp(so, "_widthMinusButton",  widthMinusBtn);
            SetObjectProp(so, "_widthPlusButton",   widthPlusBtn);
            SetObjectProp(so, "_widthText",         widthTmp);
            SetObjectProp(so, "_lengthMinusButton", lengthMinusBtn);
            SetObjectProp(so, "_lengthPlusButton",  lengthPlusBtn);
            SetObjectProp(so, "_lengthText",        lengthTmp);
            SetObjectProp(so, "_confirmButton",     confirmBtn);
            SetObjectProp(so, "_editButton",        editBtn);
            SetObjectProp(so, "_markerButton",      markerBtn);
            SetObjectProp(so, "_playButton",        playBtn);
            SetObjectProp(so, "_boundaryBanner",    bannerImg);
            SetObjectProp(so, "_boundaryText",      bannerTmp);
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        // -------------------------------------------------------------------------
        // Xây dựng giao diện bắn
        // -------------------------------------------------------------------------

        static (GameObject root, Graphic[] hitMarks) BuildCrosshair(Transform canvas)
        {
            var root = new GameObject("Crosshair");
            root.transform.SetParent(canvas, false);
            var center = new Vector2(0.5f, 0.5f);
            Place(root.AddComponent<RectTransform>(), center, Vector2.zero, new Vector2(120f, 120f));

            BuildCrosshairLine("Dot", root.transform, Vector2.zero, new Vector2(6f, 6f), 0f);
            BuildCrosshairLine("Left", root.transform, new Vector2(-28f, 0f), new Vector2(20f, 4f), 0f);
            BuildCrosshairLine("Right", root.transform, new Vector2(28f, 0f), new Vector2(20f, 4f), 0f);
            BuildCrosshairLine("Up", root.transform, new Vector2(0f, 28f), new Vector2(4f, 20f), 0f);
            BuildCrosshairLine("Down", root.transform, new Vector2(0f, -28f), new Vector2(4f, 20f), 0f);

            var marks = new Graphic[4];
            for (int i = 0; i < marks.Length; i++)
            {
                float angle = 45f + 90f * i;
                var direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                marks[i] = BuildMark($"HitMark{i}", root.transform, direction * 40f, new Vector2(24f, 6f), angle, Color.white);
                marks[i].enabled = false;
            }
            root.SetActive(false);
            return (root, marks);
        }

        /// <summary>Nét trắng viền đen, để nhìn rõ trên cả bia màu cyan lẫn tường sáng.</summary>
        static void BuildCrosshairLine(string name, Transform parent, Vector2 position, Vector2 size, float angle)
        {
            Image line = BuildMark(name, parent, position, size, angle, Color.white);
            var outline = line.gameObject.AddComponent<Outline>();
            outline.effectColor    = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(2f, 2f);
        }

        static Image BuildMark(string name, Transform parent, Vector2 position, Vector2 size, float angle, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            Place(rt, new Vector2(0.5f, 0.5f), position, size);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            var image = go.AddComponent<Image>();
            image.color         = color;
            image.raycastTarget = false;
            return image;
        }

        static ShootingHud BuildShootingHud(
            Transform parent, TMP_FontAsset font, GameObject crosshair, Graphic[] hitMarks)
        {
            var panelRoot = new GameObject("ShootingHud");
            panelRoot.transform.SetParent(parent, false);
            SetFullStretch(panelRoot.AddComponent<RectTransform>());

            var content = new GameObject("Content");
            content.transform.SetParent(panelRoot.transform, false);
            SetFullStretch(content.AddComponent<RectTransform>());

            // Bên phải cho ngón cái phải: bắn, và nạp đạn ngay phía trên.
            var bottomRight = new Vector2(1f, 0f);
            var fireGo = BuildButton<HoldButton>(content.transform, font, "BẮN", k_FireColor, k_ButtonTextColor, "FireButton");
            Place((RectTransform)fireGo.transform, bottomRight, new Vector2(-40f, 40f), new Vector2(300f, 300f));
            fireGo.GetComponentInChildren<TextMeshProUGUI>().fontSize = 56f;
            var reloadGo = BuildButton(content.transform, font, "Nạp đạn", k_AccentColor, k_ButtonTextColor, "ReloadButton");
            Place((RectTransform)reloadGo.transform, bottomRight, new Vector2(-40f, 370f), new Vector2(300f, k_MinTouchTargetH));

            var stopGo = BuildButton(content.transform, font, "Dừng", k_SecondaryColor, k_ButtonTextColor, "StopButton");
            Place((RectTransform)stopGo.transform, new Vector2(0f, 1f), new Vector2(16f, -24f), new Vector2(200f, k_MinTouchTargetH));

            // Giữa đáy: súng trước | tên súng và số đạn | súng sau.
            var bar = new GameObject("WeaponBar");
            bar.transform.SetParent(content.transform, false);
            Place(bar.AddComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(800f, 160f));
            bar.AddComponent<Image>().color = k_StatusBarColor;
            var center = new Vector2(0.5f, 0.5f);
            var buttonSize = new Vector2(k_MinTouchTargetH, k_MinTouchTargetH);
            var previousGo = BuildButton(bar.transform, font, "<", k_AccentColor, k_ButtonTextColor, "PreviousWeaponButton");
            Place((RectTransform)previousGo.transform, new Vector2(0f, 0.5f), new Vector2(12f, 0f), buttonSize);
            var nextGo = BuildButton(bar.transform, font, ">", k_AccentColor, k_ButtonTextColor, "NextWeaponButton");
            Place((RectTransform)nextGo.transform, new Vector2(1f, 0.5f), new Vector2(-12f, 0f), buttonSize);
            var weaponTmp = BuildText("WeaponText", bar.transform, font, 36f, Color.white);
            Place(weaponTmp.rectTransform, center, new Vector2(0f, 42f), new Vector2(480f, 50f));
            var ammoTmp = BuildText("AmmoText", bar.transform, font, 52f, k_AccentColor);
            ammoTmp.fontStyle = FontStyles.Bold;
            Place(ammoTmp.rectTransform, center, new Vector2(0f, -14f), new Vector2(480f, 64f));

            var reloadTrack = BuildMark("ReloadTrack", bar.transform, new Vector2(0f, -62f), new Vector2(480f, 10f), 0f,
                new Color(1f, 1f, 1f, 0.15f));
            var reloadFill = BuildMark("ReloadFill", reloadTrack.transform, Vector2.zero, Vector2.zero, 0f, k_FireColor).rectTransform;
            SetFullStretch(reloadFill);
            reloadFill.anchorMax = new Vector2(0f, 1f);

            // Thông báo khi mất theo dõi, ngay dưới giữa màn hình.
            var message = new GameObject("Message");
            message.transform.SetParent(content.transform, false);
            Place(message.AddComponent<RectTransform>(), center, new Vector2(0f, -150f), new Vector2(900f, 160f));
            var messageImg = message.AddComponent<Image>();
            messageImg.color         = k_DarkPanelColor;
            messageImg.raycastTarget = false;
            var messageTmp = BuildText("MessageText", message.transform, font, 36f, Color.white);
            SetFullStretch(messageTmp.rectTransform);
            message.SetActive(false);
            content.SetActive(false);

            var hud = panelRoot.AddComponent<ShootingHud>();
            var so = new SerializedObject(hud);
            SetObjectProp(so, "_content",        content);
            SetObjectProp(so, "_crosshair",      crosshair);
            SetObjectProp(so, "_fireButton",     fireGo.GetComponent<HoldButton>());
            SetObjectProp(so, "_reloadButton",   reloadGo.GetComponent<Button>());
            SetObjectProp(so, "_previousButton", previousGo.GetComponent<Button>());
            SetObjectProp(so, "_nextButton",     nextGo.GetComponent<Button>());
            SetObjectProp(so, "_weaponText",     weaponTmp);
            SetObjectProp(so, "_ammoText",       ammoTmp);
            SetObjectProp(so, "_reloadFill",     reloadFill);
            SetObjectProp(so, "_stopButton",     stopGo.GetComponent<Button>());
            SetObjectProp(so, "_message",        message);
            SetObjectProp(so, "_messageText",    messageTmp);
            var marks = so.FindProperty("_hitMarks");
            marks.arraySize = hitMarks.Length;
            for (int i = 0; i < hitMarks.Length; i++)
                marks.GetArrayElementAtIndex(i).objectReferenceValue = hitMarks[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return hud;
        }

        static PlayerWeapons BuildPlayerWeapons()
        {
            WeaponSettings settings = WeaponAssetBuilder.GetOrCreateSettings();
            var go = new GameObject("Player Weapons");

            var effects = (ShotEffects)PrefabUtility.InstantiatePrefab(WeaponArtBuilder.EffectsPrefab, go.transform);

            var rig = go.AddComponent<WeaponRig>();
            {
                var so = new SerializedObject(rig);
                SetObjectProp(so, "_settings", settings);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            WeaponAudio audio = WeaponArtBuilder.AddAudio(go);
            var weapons = go.AddComponent<PlayerWeapons>();
            {
                var so = new SerializedObject(weapons);
                SetObjectProp(so, "_settings", settings);
                SetObjectProp(so, "_effects",  effects);
                SetObjectProp(so, "_rig",      rig);
                SetObjectProp(so, "_audio",    audio);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return weapons;
        }

        // -------------------------------------------------------------------------
        // Xây dựng sân chơi
        // -------------------------------------------------------------------------

        static ArenaView BuildArenaView()
        {
            var view = new GameObject("Arena View").AddComponent<ArenaView>();

            var root = new GameObject("Arena Root").transform;
            root.SetParent(view.transform, false);
            var targets = new GameObject("Targets").transform;
            targets.SetParent(root, false);

            // Chiều dài cạnh do ArenaView đặt theo kích thước sân; ở đây chỉ định bề dày và bề cao.
            var edgeScale = new Vector3(0.03f, 0.02f, 0.03f);
            Material edge = ArenaArtBuilder.EdgeMaterial;
            Material post = ArenaArtBuilder.PostMaterial;

            var so = new SerializedObject(view);
            SetObjectProp(so, "_settings",     ArenaArtBuilder.GetOrCreateSettings());
            SetObjectProp(so, "_targetLayout", ArenaArtBuilder.GetOrCreateTargetLayout());
            SetObjectProp(so, "_targetPrefab", ArenaArtBuilder.GetOrCreateTargetPrefab());
            SetObjectProp(so, "_arenaRoot",    root);
            SetObjectProp(so, "_targetsRoot",  targets);
            SetObjectProp(so, "_nearEdge",     ArenaArtBuilder.CreateBlock("Near Edge", root, edgeScale, edge));
            SetObjectProp(so, "_farEdge",      ArenaArtBuilder.CreateBlock("Far Edge", root, edgeScale, edge));
            SetObjectProp(so, "_leftEdge",     ArenaArtBuilder.CreateBlock("Left Edge", root, edgeScale, edge));
            SetObjectProp(so, "_rightEdge",    ArenaArtBuilder.CreateBlock("Right Edge", root, edgeScale, edge));

            var posts = so.FindProperty("_cornerPosts");
            string[] corners = { "Near Left Post", "Near Right Post", "Far Left Post", "Far Right Post" };
            posts.arraySize = corners.Length;
            for (int i = 0; i < corners.Length; i++)
                posts.GetArrayElementAtIndex(i).objectReferenceValue =
                    ArenaArtBuilder.CreateBlock(corners[i], root, new Vector3(0.05f, 0.25f, 0.05f), post);

            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return view;
        }

        // -------------------------------------------------------------------------
        // Tiện ích xây dựng UI
        // -------------------------------------------------------------------------

        /// <summary>Thanh tối sát đáy màn hình, chiều cao tự theo nội dung.</summary>
        static GameObject BuildBottomBar(Transform parent)
        {
            var go = new GameObject("Content");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin        = new Vector2(0f, 0f);
            rt.anchorMax        = new Vector2(1f, 0f);
            rt.pivot            = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta        = Vector2.zero;

            go.AddComponent<Image>().color = k_DarkPanelColor;

            var vl = go.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment         = TextAnchor.UpperCenter;
            vl.padding                = new RectOffset(32, 32, 20, 20);
            vl.spacing                = 10f;
            vl.childControlWidth      = true;
            vl.childControlHeight     = true;
            vl.childForceExpandWidth  = true;
            vl.childForceExpandHeight = false;

            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;
            return go;
        }

        static TextMeshProUGUI BuildText(string name, Transform parent, TMP_FontAsset font, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font             = font;
            tmp.fontSize         = size;
            tmp.color            = color;
            tmp.alignment        = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget    = false;
            return tmp;
        }

        // Chiều cao lấy từ các nút, nên hàng tự thu lại khi mọi nút ẩn và không che hình camera.
        static Transform BuildRow(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var hl = go.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment         = TextAnchor.MiddleCenter;
            hl.spacing                = 20f;
            hl.childControlWidth      = true;
            hl.childControlHeight     = true;
            hl.childForceExpandWidth  = false;
            hl.childForceExpandHeight = true;
            return go.transform;
        }

        static TextMeshProUGUI BuildRowText(string name, Transform row, TMP_FontAsset font, string text)
        {
            var tmp = BuildText(name, row, font, 36f, Color.white);
            tmp.text      = text;
            tmp.fontStyle = FontStyles.Bold;
            var le = tmp.gameObject.AddComponent<LayoutElement>();
            le.minWidth       = 100f;
            le.preferredWidth = 240f;
            le.flexibleWidth  = 1f;
            return tmp;
        }

        static Button BuildRowButton(Transform row, TMP_FontAsset font, string label, Color color, string name)
        {
            var go = BuildButton(row, font, label, color, k_ButtonTextColor, name);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = 420f;
            le.flexibleWidth  = 1f;
            return go.GetComponent<Button>();
        }

        /// <summary>Nút vuông để tăng hoặc giảm một nấc.</summary>
        static Button BuildStepButton(Transform row, TMP_FontAsset font, string label, string name)
        {
            var go = BuildButton(row, font, label, k_AccentColor, k_ButtonTextColor, name);
            var le = go.GetComponent<LayoutElement>();
            le.minWidth       = k_MinTouchTargetH;
            le.preferredWidth = k_MinTouchTargetH;
            le.flexibleWidth  = 0f;
            return go.GetComponent<Button>();
        }

        static GameObject BuildButton(
            Transform parent,
            TMP_FontAsset font,
            string label,
            Color bgColor,
            Color textColor,
            string name = "Button") =>
            BuildButton<Button>(parent, font, label, bgColor, textColor, name);

        static GameObject BuildButton<T>(
            Transform parent,
            TMP_FontAsset font,
            string label,
            Color bgColor,
            Color textColor,
            string name) where T : Selectable
        {
            var btnGo = new GameObject(name);
            btnGo.transform.SetParent(parent, false);
            var btnRt = btnGo.AddComponent<RectTransform>();
            btnRt.sizeDelta = new Vector2(0f, k_MinTouchTargetH);

            var layout = btnGo.AddComponent<LayoutElement>();
            layout.minHeight       = k_MinTouchTargetH;
            layout.preferredHeight = k_MinTouchTargetH;

            var btnImg = btnGo.AddComponent<Image>();
            btnImg.color = bgColor;

            btnGo.AddComponent<T>().targetGraphic = btnImg;

            var lblGo = new GameObject("Label");
            lblGo.transform.SetParent(btnGo.transform, false);
            var lblRt = lblGo.AddComponent<RectTransform>();
            SetFullStretch(lblRt);

            var tmp = lblGo.AddComponent<TextMeshProUGUI>();
            tmp.font      = font;
            tmp.text      = label;
            tmp.fontSize  = 36f;
            tmp.color     = textColor;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;

            return btnGo;
        }

        /// <summary>Neo và tâm xoay trùng nhau, nên vị trí là khoảng cách từ mép hoặc góc đã neo.</summary>
        static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta        = size;
        }

        static void SetFullStretch(RectTransform rt)
        {
            rt.anchorMin     = Vector2.zero;
            rt.anchorMax     = Vector2.one;
            rt.offsetMin     = Vector2.zero;
            rt.offsetMax     = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta     = Vector2.zero;
        }

        // -------------------------------------------------------------------------
        // Font asset
        // -------------------------------------------------------------------------

        static TMP_FontAsset GetOrCreateFontAsset()
        {
            // Nếu asset đã tồn tại thì tái dùng
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(k_FontPath);
            if (existing != null)
                return existing;

            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(k_SourceFont);
            if (sourceFont == null)
                throw new InvalidOperationException(
                    $"Không tìm thấy LiberationSans.ttf tại '{k_SourceFont}'. " +
                    "Hãy import TMP Essential Resources trước.");

            // Nạp sẵn đúng bộ ký tự cần dùng rồi chuyển sang Static: không phải mang file TTF
            // vào APK và không vẽ glyph lúc chạy.
            var fa = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize: 90,
                atlasPadding: 9,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: 2048,
                atlasHeight: 2048,
                atlasPopulationMode: AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: true);
            fa.name = "ARLaserTag_Vi";

            if (!fa.TryAddCharacters(BuildCharacterSet(), out string missing) || !string.IsNullOrEmpty(missing))
                throw new InvalidOperationException($"Font thiếu ký tự: '{missing}'");
            fa.atlasPopulationMode = AtlasPopulationMode.Static;

            AssetDatabase.CreateAsset(fa, k_FontPath);

            // Material và atlas phải là sub-asset, nếu không tham chiếu sẽ mất khi mở lại project.
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            for (int i = 0; i < fa.atlasTextures.Length; i++)
            {
                var atlas = fa.atlasTextures[i];
                if (atlas == null) continue;
                atlas.name = $"{fa.name} Atlas {i}";
                AssetDatabase.AddObjectToAsset(atlas, fa);
            }

            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(k_FontPath);

            Debug.Log($"[ARLT] Font asset đã được tạo: {k_FontPath}");
            return fa;
        }

        /// <summary>ASCII, toàn bộ chữ cái tiếng Việt có dấu và các dấu câu dùng trong giao diện.</summary>
        static string BuildCharacterSet()
        {
            var sb = new StringBuilder();
            for (char c = ' '; c <= '~'; c++)
                sb.Append(c);
            sb.Append("ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư");
            for (char c = '\u1EA0'; c <= '\u1EF9'; c++) // Ạ … ỹ
                sb.Append(c);
            sb.Append("\u00A0“”‘’–—…•°×≥≤");
            return sb.ToString();
        }

        // -------------------------------------------------------------------------
        // ScriptableObject cài đặt
        // -------------------------------------------------------------------------

        static ArTrackingSettings GetOrCreateTrackingSettings()
        {
            var existing = AssetDatabase.LoadAssetAtPath<ArTrackingSettings>(k_SettingsPath);
            if (existing != null)
                return existing;

            var settings = ScriptableObject.CreateInstance<ArTrackingSettings>();
            AssetDatabase.CreateAsset(settings, k_SettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        /// <summary>Tải hoặc tạo CalibrationSettings với giá trị mặc định; không ghi đè giá trị hiện có.</summary>
        static CalibrationSettings GetOrCreateCalibrationSettings()
        {
            var existing = AssetDatabase.LoadAssetAtPath<CalibrationSettings>(k_CalibSettingsPath);
            if (existing != null)
                return existing;

            var settings = ScriptableObject.CreateInstance<CalibrationSettings>();
            AssetDatabase.CreateAsset(settings, k_CalibSettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        // -------------------------------------------------------------------------
        // SerializedObject helper
        // -------------------------------------------------------------------------

        /// <summary>Đặt giá trị object reference và ném lỗi nếu không tìm thấy property.</summary>
        static void SetObjectProp(SerializedObject so, string propName, Object value)
        {
            var prop = so.FindProperty(propName);
            if (prop == null)
                throw new ArgumentException(
                    $"Không tìm thấy SerializedProperty '{propName}' trên {so.targetObject.GetType().Name}. " +
                    "Hãy kiểm tra tên field trong class tương ứng.");
            prop.objectReferenceValue = value;
        }

        // -------------------------------------------------------------------------
        // Tiện ích thư mục
        // -------------------------------------------------------------------------

        static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
                return;
            int slash = assetPath.LastIndexOf('/');
            string parent = assetPath.Substring(0, slash);
            string child  = assetPath.Substring(slash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
