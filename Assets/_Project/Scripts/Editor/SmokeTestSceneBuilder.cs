#if UNITY_EDITOR
using System;
using System.IO;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.Online;
using ARLaserTag.Player;
using ARLaserTag.Weapons;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using static ARLaserTag.Editor.UiKit;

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
        const string k_MatchSettingsPath = "Assets/_Project/ScriptableObjects/MatchSettings.asset";
        const string k_MultiplayerSettingsPath = "Assets/_Project/ScriptableObjects/MultiplayerSettings.asset";
        const string k_OnlineSettingsPath = "Assets/_Project/ScriptableObjects/OnlineSettings.asset";
        const string k_SurvivalSettingsPath         = "Assets/_Project/ScriptableObjects/SurvivalSettings.asset";
        const string k_SurvivalSoloSettingsPath      = "Assets/_Project/ScriptableObjects/SurvivalSolo.asset";
        const string k_SurvivalTutorialSettingsPath  = "Assets/_Project/ScriptableObjects/SurvivalTutorial.asset";
        const string k_ProgressionSettingsPath       = "Assets/_Project/ScriptableObjects/ProgressionSettings.asset";
        const string k_TutorialSettingsPath          = "Assets/_Project/ScriptableObjects/TutorialSettings.asset";
        const string k_SourceFont        = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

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
            UiKit.Prepare();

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

            // Safe-area container: căn chỉnh theo vùng an toàn của notch / gesture bar
            var safeAreaGo = new GameObject("SafeArea");
            safeAreaGo.transform.SetParent(canvasGo.transform, false);
            var safeAreaRt = safeAreaGo.AddComponent<RectTransform>();
            SetFullStretch(safeAreaRt);
            safeAreaGo.AddComponent<SafeAreaFitter>();

            // ---- 6. Giao diện ----
            // Thứ tự con là thứ tự vẽ. Bảng đặt sân nằm trên giao diện bắn vì nó chứa cảnh báo biên,
            // phải luôn thấy được; menu nằm trên cùng.
            var statusPanel     = ArPanelsBuilder.BuildSessionStatusPanel(safeAreaGo.transform);
            var calibPanel      = ArPanelsBuilder.BuildCalibrationPanel(safeAreaGo.transform);
            var shootingHud     = ArPanelsBuilder.BuildShootingHud(safeAreaGo.transform, canvasGo.transform);
            var tutorialOverlay = ArPanelsBuilder.BuildTutorialOverlay(safeAreaGo.transform);
            var arenaSetupPanel = ArPanelsBuilder.BuildArenaSetupPanel(safeAreaGo.transform);
            var matchSettings   = GetOrCreateMatchSettings();
            var menu            = MenuUiBuilder.Build(canvasGo.transform, matchSettings);
            var music           = MenuUiBuilder.BuildMusic();
            var sounds          = MenuUiBuilder.BuildSounds();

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

            // ---- 13b. AR Plane Detector (ArPlaneDetector) ----
            var arPlaneDetectorGo = new GameObject("AR Plane Detector");
            var arPlaneDetector   = arPlaneDetectorGo.AddComponent<ArPlaneDetector>();
            {
                var so = new SerializedObject(arPlaneDetector);
                SetObjectProp(so, "_planeManager", arPlaneManager);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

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
                SetObjectProp(so, "_floor",            arPlaneDetector);
                SetObjectProp(so, "_arCamera",         arCameraGo.transform);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---- 15b. Sân chơi: đường viền, cột góc, mục tiêu và cảnh báo biên ----
            var arenaView       = BuildArenaView();
            var boundaryMonitor = arenaView.gameObject.AddComponent<ArenaBoundaryMonitor>();

            // ---- 15c. Súng và hiệu ứng bắn ----
            var weapons = BuildPlayerWeapons();

            // ---- 15d. Boss ----
            (BossEncounter boss, BossPresenter bossPresenter) = BuildBoss(arenaView, weapons, shootingHud);

            // ---- 15e. Nhiều người chơi: kết nối, phòng và trận ----
            (RoomFlow room, VersusMatch versus) = BuildMultiplayer(menu, arenaView, weapons, shootingHud);

            // ---- 16. App Bootstrap ----
            var bootstrapGo = new GameObject("App Bootstrap");
            var bootstrap   = bootstrapGo.AddComponent<AppBootstrap>();
            {
                var so = new SerializedObject(bootstrap);
                SetObjectProp(so, "_sessionManager",      arSessionMgr);
                SetObjectProp(so, "_trackingMonitor",     trackingMonitor);
                SetObjectProp(so, "_arCamera",            cam);
                SetObjectProp(so, "_sessionStatusPanel",  statusPanel);
                SetObjectProp(so, "_calibration",         arenaCalibBehav);
                SetObjectProp(so, "_planeDetector",       arPlaneDetector);
                SetObjectProp(so, "_calibrationPanel",    calibPanel);
                SetObjectProp(so, "_arenaView",           arenaView);
                SetObjectProp(so, "_boundaryMonitor",     boundaryMonitor);
                SetObjectProp(so, "_arenaSetupPanel",     arenaSetupPanel);
                SetObjectProp(so, "_boss",                boss);
                SetObjectProp(so, "_bossPresenter",       bossPresenter);
                SetObjectProp(so, "_weapons",             weapons);
                SetObjectProp(so, "_shootingHud",         shootingHud);
                SetObjectProp(so, "_menu",                menu);
                SetObjectProp(so, "_room",                room);
                SetObjectProp(so, "_versus",              versus);
                SetObjectProp(so, "_music",               music);
                SetObjectProp(so, "_sounds",              sounds);
                SetObjectProp(so, "_canvas",              canvas);
                SetObjectProp(so, "_textFile",            UiKit.TextFile);
                SetObjectProp(so, "_weaponSettings",      WeaponAssetBuilder.GetOrCreateSettings());
                SetObjectProp(so, "_matchSettings",       matchSettings);
                SetObjectProp(so, "_onlineSettings",      GetOrCreateOnlineSettings());
                SetObjectProp(so, "_progressionSettings",
                    ArenaArtBuilder.GetOrCreateScriptableObject<ProgressionSettings>(k_ProgressionSettingsPath));
                SetObjectProp(so, "_soloSurvival",        GetOrCreateSurvivalSoloSettings());
                SetObjectProp(so, "_tutorialSettings",    GetOrCreateTutorialSettings());
                SetObjectProp(so, "_tutorialSurvival",    GetOrCreateSurvivalTutorialSettings());
                SetObjectProp(so, "_tutorialOverlay",     tutorialOverlay);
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

        static (RoomFlow, VersusMatch) BuildMultiplayer(
            MenuFlow menu, ArenaView arenaView, PlayerWeapons weapons, ShootingHud hud)
        {
            var settings = ArenaArtBuilder.GetOrCreateScriptableObject<MultiplayerSettings>(k_MultiplayerSettingsPath);
            Wire(settings, ("_survival", ArenaArtBuilder.GetOrCreateScriptableObject<SurvivalSettings>(k_SurvivalSettingsPath)));
            WeaponSettings weaponSettings = WeaponAssetBuilder.GetOrCreateSettings();

            var session = new GameObject("Net Session").AddComponent<NetSession>();
            Wire(session, ("_settings", settings), ("_weapons", weaponSettings));
            var room = menu.gameObject.AddComponent<RoomFlow>();
            MenuUiBuilder.BuildRooms(menu, room, session, settings);

            RemotePlayer player = RemotePlayerBuilder.Rebuild();
            var go = new GameObject("Versus Match");
            // Hiệu ứng riêng, để người khác bắn dồn dập không lấy mất tia của súng trên máy này.
            var effects = (ShotEffects)PrefabUtility.InstantiatePrefab(WeaponArtBuilder.EffectsPrefab, go.transform);
            var versusHud = hud.GetComponentInChildren<UI.VersusHud>(true);
            var survival = go.AddComponent<SurvivalView>();
            Wire(survival,
                ("_enemyPrefabs", SurvivalEnemyBuilder.Rebuild()), ("_orbPrefab", TargetArtBuilder.BossOrbPrefab),
                ("_effects", effects), ("_weapons", weapons), ("_arenaView", arenaView), ("_hud", versusHud),
                ("_shootingHud", hud));
            var versus = go.AddComponent<VersusMatch>();
            Wire(versus,
                ("_playerPrefab", player), ("_effects", effects), ("_weapons", weapons), ("_weaponSettings", weaponSettings),
                ("_arenaView", arenaView), ("_hud", versusHud), ("_shootingHud", hud),
                ("_survival", survival));

            var so = new SerializedObject(versus);
            SerializedProperty colors = so.FindProperty("_slotColors");
            var palette = new[] { AccentColor, FireColor, PurpleColor, (Color)new Color32(0x4D, 0xFF, 0x88, 0xFF) };
            colors.arraySize = palette.Length;
            for (int i = 0; i < palette.Length; i++) colors.GetArrayElementAtIndex(i).colorValue = palette[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return (room, versus);
        }

        static (BossEncounter, BossPresenter) BuildBoss(ArenaView arenaView, PlayerWeapons weapons, ShootingHud hud)
        {
            var go = new GameObject("Boss Encounter");
            var boss = go.AddComponent<BossEncounter>();
            {
                var so = new SerializedObject(boss);
                SetObjectProp(so, "_settings",   TargetArtBuilder.GetBossSettings());
                SetObjectProp(so, "_arena",      arenaView);
                SetObjectProp(so, "_bossPrefab", TargetArtBuilder.BossPrefab);
                SetObjectProp(so, "_orbPrefab",  TargetArtBuilder.BossOrbPrefab);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var presenter = go.AddComponent<BossPresenter>();
            {
                var so = new SerializedObject(presenter);
                SetObjectProp(so, "_boss",    boss);
                SetObjectProp(so, "_weapons", weapons);
                SetObjectProp(so, "_hud",     hud.GetComponentInChildren<UI.BossHud>(true));
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return (boss, presenter);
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
            SetObjectProp(so, "_targetLayout", TargetArtBuilder.Layout);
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

        static MatchSettings GetOrCreateMatchSettings()
        {
            var existing = AssetDatabase.LoadAssetAtPath<MatchSettings>(k_MatchSettingsPath);
            if (existing != null)
                return existing;

            var settings = ScriptableObject.CreateInstance<MatchSettings>();
            AssetDatabase.CreateAsset(settings, k_MatchSettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        static OnlineSettings GetOrCreateOnlineSettings()
        {
            var existing = AssetDatabase.LoadAssetAtPath<OnlineSettings>(k_OnlineSettingsPath);
            if (existing != null)
                return existing;

            var settings = ScriptableObject.CreateInstance<OnlineSettings>();
            AssetDatabase.CreateAsset(settings, k_OnlineSettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        /// <summary>Tải hoặc tạo SurvivalSolo.asset; không ghi đè thông số đã chỉnh nếu asset đã có.</summary>
        static SurvivalSettings GetOrCreateSurvivalSoloSettings()
        {
            var existing = AssetDatabase.LoadAssetAtPath<SurvivalSettings>(k_SurvivalSoloSettingsPath);
            if (existing != null)
                return existing;

            var settings = ScriptableObject.CreateInstance<SurvivalSettings>();
            AssetDatabase.CreateAsset(settings, k_SurvivalSoloSettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        /// <summary>Tải hoặc tạo luật cho màn hướng dẫn: mỗi đợt đúng một robot bậc đầu, không làm mất máu, không có hồi kết.</summary>
        static SurvivalSettings GetOrCreateSurvivalTutorialSettings()
        {
            var existing = AssetDatabase.LoadAssetAtPath<SurvivalSettings>(k_SurvivalTutorialSettingsPath);
            if (existing != null)
                return existing;

            var settings = ScriptableObject.CreateInstance<SurvivalSettings>();
            var so = new SerializedObject(settings);
            so.FindProperty("_waveOptions").arraySize = 1;
            so.FindProperty("_waveOptions").GetArrayElementAtIndex(0).intValue = 0;
            so.FindProperty("_breakSeconds").floatValue = 0.5f;
            so.FindProperty("_firstWaveCount").floatValue = 1f;
            so.FindProperty("_countPerWave").floatValue = 0f;
            so.FindProperty("_countPerExtraPlayer").floatValue = 0f;
            so.FindProperty("_maxAlive").intValue = 1;
            so.FindProperty("_fasterPerWave").floatValue = 0f;
            so.FindProperty("_orbDamage").floatValue = 0f;
            so.FindProperty("_enemies").arraySize = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(settings, k_SurvivalTutorialSettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        /// <summary>Tải hoặc tạo TutorialSettings.asset với giá trị mặc định.</summary>
        static TutorialSettings GetOrCreateTutorialSettings()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TutorialSettings>(k_TutorialSettingsPath);
            if (existing != null) return existing;

            var settings = ScriptableObject.CreateInstance<TutorialSettings>();
            AssetDatabase.CreateAsset(settings, k_TutorialSettingsPath);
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
    }
}
#endif
