#if UNITY_EDITOR
using System;
using ARLaserTag.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Ghép mô hình, vùng trúng đạn và thông số thành prefab của từng loại mục tiêu và của boss.
    /// Prefab được dựng lại mỗi lần chạy; file thông số đã có thì giữ nguyên.
    /// </summary>
    public static class TargetArtBuilder
    {
        private const string k_PrefabDir = "Assets/_Project/Prefabs/Targets";
        private const string k_MaterialDir = "Assets/_Project/Art/Targets";
        private const string k_SettingsDir = "Assets/_Project/ScriptableObjects/Targets";
        private const string k_LayoutPath = "Assets/_Project/ScriptableObjects/PracticeTargetLayout.asset";
        private const string k_BossSettingsPath = k_SettingsDir + "/BossSettings.asset";
        private const float k_ShieldRadius = 0.72f;

        [MenuItem("AR Laser Tag/Dựng lại mục tiêu và boss")]
        public static void Rebuild()
        {
            PracticeTarget sliding = ArenaArtBuilder.BuildBoardPrefab(
                $"{k_PrefabDir}/SlidingBoard.prefab", ArenaArtBuilder.PostMaterial,
                Settings("SlidingBoard", 80f, 150, TargetMotionKind.Slide, along: 0.25f, period: 6f));
            PracticeTarget orb = BuildFlyer("FloatingOrb", "SM_Target_Orb", 0.26f, visual => Spin(visual, "Ring", 70f),
                body => body.AddComponent<SphereCollider>().radius = 0.17f,
                Settings("FloatingOrb", 30f, 150, TargetMotionKind.Slide, height: 0.15f, period: 3.5f));
            PracticeTarget drone = BuildFlyer("Drone", "SM_Target_Drone", 0.24f, visual =>
                {
                    Spin(visual, "Rotor_L", 1100f);
                    Spin(visual, "Rotor_R", -1100f);
                },
                body => body.AddComponent<BoxCollider>().size = new Vector3(0.54f, 0.22f, 0.28f),
                Settings("Drone", 60f, 200, TargetMotionKind.Fly, 0.15f, 0.1f, 0.15f, 9f));
            PracticeTarget hologram = BuildFlyer("Hologram", "SM_Target_Hologram", 0.42f,
                visual => Paint(visual, HologramMaterial("Hologram", new Color(0f, 0.9f, 1f), 0.3f)),
                body =>
                {
                    var capsule = body.AddComponent<CapsuleCollider>();
                    capsule.radius = 0.2f;
                    capsule.height = 0.66f;
                },
                Settings("Hologram", 50f, 200, TargetMotionKind.Jump, along: 0.15f, period: 4.2f, hidden: 1.2f));

            FillLayout(ArenaArtBuilder.GetOrCreateTargetPrefab(), sliding, orb, drone, hologram);
            BuildBoss();
            BuildBossOrb();
            GetBossSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[ARLT] Đã dựng mục tiêu và boss.");
        }

        public static TargetLayout Layout => AssetDatabase.LoadAssetAtPath<TargetLayout>(k_LayoutPath);
        public static BossTarget BossPrefab => Load<BossTarget>("Boss");
        public static BossOrb BossOrbPrefab => Load<BossOrb>("BossOrb");

        public static BossSettings GetBossSettings()
        {
            ArenaArtBuilder.EnsureFolder(k_SettingsDir);
            return ArenaArtBuilder.GetOrCreateScriptableObject<BossSettings>(k_BossSettingsPath);
        }

        private static T Load<T>(string file) where T : Component =>
            AssetDatabase.LoadAssetAtPath<T>($"{k_PrefabDir}/{file}.prefab");

        // ── Mục tiêu thường ──────────────────────────────────────────────────

        private static PracticeTarget BuildFlyer(
            string file, string model, float barHeight, Action<Transform> decorate, Action<GameObject> addHitbox,
            PracticeTargetSettings settings)
        {
            var root = new GameObject(file);
            try
            {
                Transform body = new GameObject("Body").transform;
                body.SetParent(root.transform, false);
                addHitbox(body.gameObject);
                Transform visual = WeaponArtBuilder.PlaceModel(model, "Visual", body);
                decorate(visual);
                (Transform bar, Transform fill) = ArenaArtBuilder.BuildHealthBar(body, barHeight);
                ArenaArtBuilder.WireTarget(root, settings, body, visual, bar, fill, null);
                return WeaponArtBuilder.SavePrefab(root, k_PrefabDir, file).GetComponent<PracticeTarget>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static PracticeTargetSettings Settings(
            string file, float health, int points, TargetMotionKind kind,
            float across = 0f, float along = 0f, float height = 0f, float period = 1f, float hidden = 0f)
        {
            string path = $"{k_SettingsDir}/{file}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<PracticeTargetSettings>(path);
            if (existing != null) return existing;

            ArenaArtBuilder.EnsureFolder(k_SettingsDir);
            var settings = ArenaArtBuilder.GetOrCreateScriptableObject<PracticeTargetSettings>(path);
            var so = new SerializedObject(settings);
            so.FindProperty("_maxHealth").floatValue = health;
            so.FindProperty("_points").intValue = points;
            SerializedProperty motion = so.FindProperty("_motion");
            motion.FindPropertyRelative("Kind").enumValueIndex = (int)kind;
            motion.FindPropertyRelative("Across").floatValue = across;
            motion.FindPropertyRelative("Along").floatValue = along;
            motion.FindPropertyRelative("HeightMeters").floatValue = height;
            motion.FindPropertyRelative("PeriodSeconds").floatValue = period;
            motion.FindPropertyRelative("HiddenSeconds").floatValue = hidden;
            so.ApplyModifiedPropertiesWithoutUndo();
            return settings;
        }

        // Chỉ điền khi bố cục chưa có loại mục tiêu, để không ghi đè chỉnh sửa trong Inspector.
        private static void FillLayout(
            PracticeTarget board, PracticeTarget sliding, PracticeTarget orb, PracticeTarget drone, PracticeTarget hologram)
        {
            var layout = ArenaArtBuilder.GetOrCreateScriptableObject<TargetLayout>(k_LayoutPath);
            var so = new SerializedObject(layout);
            SerializedProperty list = so.FindProperty("_spots");
            bool filled = list.arraySize > 0;
            for (int i = 0; i < list.arraySize; i++)
                filled &= list.GetArrayElementAtIndex(i).FindPropertyRelative("Prefab").objectReferenceValue != null;
            if (filled) return;

            var spots = new[]
            {
                new TargetLayout.Spot(0f, 0.3f, 1.4f, sliding),
                new TargetLayout.Spot(0.15f, 1f, 1.8f, orb),
                new TargetLayout.Spot(0.5f, 0.65f, 1f, board),
                new TargetLayout.Spot(0.8f, 0.9f, 1.75f, drone),
                new TargetLayout.Spot(1f, 0.25f, 1.3f, hologram)
            };
            list.arraySize = spots.Length;
            for (int i = 0; i < spots.Length; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("Across").floatValue = spots[i].Across;
                item.FindPropertyRelative("Along").floatValue = spots[i].Along;
                item.FindPropertyRelative("HeightMeters").floatValue = spots[i].HeightMeters;
                item.FindPropertyRelative("Prefab").objectReferenceValue = spots[i].Prefab;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ── Boss ─────────────────────────────────────────────────────────────

        private static void BuildBoss()
        {
            var root = new GameObject("Boss");
            try
            {
                var body = root.AddComponent<SphereCollider>();
                body.radius = 0.42f;
                Transform visual = WeaponArtBuilder.PlaceModel("SM_Target_Boss", "Visual", root.transform);
                Spin(visual, "Ring", 60f);

                Transform shield = ArenaArtBuilder.CreateMeshObject("Shield", root.transform,
                    Resources.GetBuiltinResource<Mesh>("Sphere.fbx"),
                    HologramMaterial("BossShield", new Color(0.69f, 0.15f, 1f), 0.2f));
                // Lưới "Sphere.fbx" có bán kính 1, khác khối cầu tạo từ menu (bán kính 0,5).
                shield.localScale = Vector3.one * k_ShieldRadius;
                shield.gameObject.AddComponent<SphereCollider>();

                var so = new SerializedObject(root.AddComponent<BossTarget>());
                so.FindProperty("_visual").objectReferenceValue = visual;
                so.FindProperty("_body").objectReferenceValue = body;
                so.FindProperty("_shield").objectReferenceValue = shield.gameObject;
                SerializedProperty muzzles = so.FindProperty("_muzzles");
                muzzles.arraySize = 2;
                muzzles.GetArrayElementAtIndex(0).objectReferenceValue = FindPart(visual, "Socket_Muzzle_L");
                muzzles.GetArrayElementAtIndex(1).objectReferenceValue = FindPart(visual, "Socket_Muzzle_R");
                so.ApplyModifiedPropertiesWithoutUndo();
                WeaponArtBuilder.SavePrefab(root, k_PrefabDir, "Boss");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildBossOrb()
        {
            var root = new GameObject("BossOrb");
            try
            {
                root.AddComponent<SphereCollider>().radius = 0.17f;
                Transform visual = WeaponArtBuilder.PlaceModel("SM_Target_BossOrb", "Visual", root.transform);
                AddSpinner(visual, new Vector3(0.5f, 1f, 0.2f).normalized, 140f);
                root.AddComponent<BossOrb>();
                WeaponArtBuilder.SavePrefab(root, k_PrefabDir, "BossOrb");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // ── Tiện ích ─────────────────────────────────────────────────────────

        // Trục của bộ phận nhập từ FBX có thể bị xoay, nên đổi trục đứng của mô hình về trục riêng của nó.
        internal static void Spin(Transform visual, string part, float degreesPerSecond)
        {
            Transform target = FindPart(visual, part);
            AddSpinner(target, target.InverseTransformDirection(visual.up), degreesPerSecond);
        }

        private static void AddSpinner(Transform target, Vector3 axis, float degreesPerSecond)
        {
            var so = new SerializedObject(target.gameObject.AddComponent<Spinner>());
            so.FindProperty("_axis").vector3Value = axis;
            so.FindProperty("_degreesPerSecond").floatValue = degreesPerSecond;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform FindPart(Transform visual, string part)
        {
            foreach (Transform child in visual.GetComponentsInChildren<Transform>())
                if (child.name == part) return child;
            throw new InvalidOperationException($"[ARLT] {visual.root.name} không có bộ phận {part}.");
        }

        private static void Paint(Transform visual, Material material)
        {
            foreach (Renderer part in visual.GetComponentsInChildren<Renderer>()) part.sharedMaterial = material;
        }

        private static Material HologramMaterial(string file, Color color, float fill)
        {
            string path = $"{k_MaterialDir}/{file}.mat";
            bool isNew = AssetDatabase.LoadAssetAtPath<Material>(path) == null;
            Material material = WeaponArtBuilder.GetOrCreateMaterial(path, "ARLaserTag/Hologram");
            if (!isNew) return material;
            material.SetColor("_Color", color);
            material.SetFloat("_Fill", fill);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
#endif
