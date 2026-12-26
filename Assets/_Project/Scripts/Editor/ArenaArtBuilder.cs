#if UNITY_EDITOR
using System.Collections.Generic;
using ARLaserTag.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Dựng bằng code các asset hiển thị sân: vật liệu, mesh, prefab tấm bia và cấu hình mặc định.
    /// Hình tấm bia lấy từ mô hình của M5; mesh dựng ở đây chỉ còn làm vùng trúng đạn.
    /// Không dùng tài nguyên bên ngoài nên không phát sinh giấy phép.
    /// </summary>
    public static class ArenaArtBuilder
    {
        private const string k_ArtDir = "Assets/_Project/Art/Arena";
        private const string k_PrefabDir = "Assets/_Project/Prefabs";
        private const string k_TargetPrefabPath = k_PrefabDir + "/PracticeTarget.prefab";
        private const string k_SettingsPath = "Assets/_Project/ScriptableObjects/ArenaLayoutSettings.asset";
        private const string k_TargetSettingsPath = "Assets/_Project/ScriptableObjects/PracticeTargetSettings.asset";

        // Đủ tròn khi nhìn từ 1 m mà cả năm mục tiêu vẫn dưới 5.000 tam giác.
        private const int k_Segments = 32;
        private const float k_BoardHalfThickness = 0.015f;

        private static readonly Color s_Cyan = new Color32(0x00, 0xE5, 0xFF, 0xFF);
        private static readonly Color s_Purple = new Color32(0xB0, 0x26, 0xFF, 0xFF);
        private static readonly Color s_Dark = new Color32(0x10, 0x10, 0x1C, 0xFF);

        // Bán kính các vòng của tấm bia, từ tâm ra: cam, tối, tím, tối, xanh.
        private static readonly float[] s_RingRadii = { 0f, 0.09f, 0.11f, 0.19f, 0.21f, 0.3f };
        private static readonly int[] s_RingSubMesh = { 0, 1, 2, 1, 3 };

        public static Material EdgeMaterial => GetOrCreateMaterial("ArenaCyan", s_Cyan);
        public static Material PostMaterial => GetOrCreateMaterial("ArenaPurple", s_Purple);
        public static Material DarkMaterial => GetOrCreateMaterial("ArenaDark", s_Dark);
        public static Mesh CubeMesh => Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        [MenuItem("AR Laser Tag/Dựng lại asset sân")]
        public static void Rebuild()
        {
            BuildTargetPrefab();
            GetOrCreateSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[ARLT] Đã dựng asset sân.");
        }

        public static PracticeTarget GetOrCreateTargetPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<PracticeTarget>(k_TargetPrefabPath);
            return existing != null ? existing : BuildTargetPrefab();
        }

        public static ArenaLayoutSettings GetOrCreateSettings() =>
            GetOrCreateScriptableObject<ArenaLayoutSettings>(k_SettingsPath);

        /// <summary>Tạo một khối đặc không có collider.</summary>
        public static Transform CreateBlock(string name, Transform parent, Vector3 scale, Material material)
        {
            Transform block = CreateMeshObject(name, parent, CubeMesh, material);
            block.localScale = scale;
            return block;
        }

        // ── Prefab mục tiêu ──────────────────────────────────────────────────

        private static PracticeTarget BuildTargetPrefab() => BuildBoardPrefab(k_TargetPrefabPath, EdgeMaterial,
            GetOrCreateScriptableObject<PracticeTargetSettings>(k_TargetSettingsPath));

        /// <summary>Tấm bia có cột và vòng sàn; màu vòng sàn cho biết bia đứng yên hay di chuyển.</summary>
        internal static PracticeTarget BuildBoardPrefab(string path, Material ringMaterial, PracticeTargetSettings settings)
        {
            EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
            Mesh hitMesh = SaveMesh("TargetBoard", BuildBoardMesh());
            Mesh ringMesh = SaveMesh("FloorRing", BuildFloorRingMesh(0.25f, 0.3f));

            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            try
            {
                Transform board = new GameObject("Board").transform;
                board.SetParent(root.transform, false);
                var hitbox = board.gameObject.AddComponent<MeshCollider>();
                hitbox.convex = true;
                hitbox.sharedMesh = hitMesh;
                Transform visual = WeaponArtBuilder.PlaceModel("SM_Target_Board", "Visual", board);
                Transform pole = CreateBlock("Pole", root.transform, new Vector3(0.02f, 1f, 0.02f), PostMaterial);
                pole.localPosition = new Vector3(0f, 0f, -0.02f);
                Transform ring = CreateMeshObject("FloorRing", root.transform, ringMesh, ringMaterial);
                ring.localPosition = new Vector3(0f, 0.005f, 0f);

                (Transform bar, Transform fill) = BuildHealthBar(board, 0.38f);
                WireTarget(root, settings, board, visual, bar, fill, pole);
                return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<PracticeTarget>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        internal static (Transform bar, Transform fill) BuildHealthBar(Transform parent, float height)
        {
            // Thanh máu dài đúng 1 đơn vị trước khi thu nhỏ; phần tô dày hơn nền để hai mặt đều thấy.
            Transform bar = new GameObject("HealthBar").transform;
            bar.SetParent(parent, false);
            bar.localPosition = new Vector3(0f, height, 0f);
            bar.localScale = new Vector3(0.45f, 1f, 1f);
            CreateBlock("Back", bar, new Vector3(1.04f, 0.05f, 0.01f), DarkMaterial);
            return (bar, CreateBlock("Fill", bar, new Vector3(1f, 0.03f, 0.016f), EdgeMaterial));
        }

        internal static void WireTarget(
            GameObject root, PracticeTargetSettings settings, Transform body, Transform visual,
            Transform bar, Transform fill, Transform pole)
        {
            var so = new SerializedObject(root.AddComponent<PracticeTarget>());
            so.FindProperty("_settings").objectReferenceValue = settings;
            so.FindProperty("_board").objectReferenceValue = body;
            so.FindProperty("_boardVisual").objectReferenceValue = visual;
            so.FindProperty("_healthBar").objectReferenceValue = bar.gameObject;
            so.FindProperty("_healthFill").objectReferenceValue = fill;
            so.FindProperty("_pole").objectReferenceValue = pole;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static Transform CreateMeshObject(
            string name, Transform parent, Mesh mesh, params Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
        }

        // ── Mesh ─────────────────────────────────────────────────────────────

        // Đĩa dày nằm trong mặt phẳng XY, hai mặt giống nhau để nhìn từ phía nào cũng thấy.
        private static Mesh BuildBoardMesh()
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };

            foreach (float side in new[] { 1f, -1f })
            {
                Vector3 normal = Vector3.forward * side;
                Vector3 offset = normal * k_BoardHalfThickness;
                for (int ring = 0; ring < s_RingSubMesh.Length; ring++)
                    AddBand(vertices, normals, triangles[s_RingSubMesh[ring]],
                        i => offset + Direction(i) * s_RingRadii[ring],
                        i => offset + Direction(i) * s_RingRadii[ring + 1],
                        _ => normal);
            }

            float outer = s_RingRadii[s_RingRadii.Length - 1];
            Vector3 depth = Vector3.forward * k_BoardHalfThickness;
            AddBand(vertices, normals, triangles[3],
                i => Direction(i) * outer - depth, i => Direction(i) * outer + depth, Direction);

            return ToMesh("TargetBoard", vertices, normals, triangles);
        }

        private static Mesh BuildFloorRingMesh(float inner, float outer)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            Vector3 OnFloor(int i, float radius)
            {
                Vector3 d = Direction(i) * radius;
                return new Vector3(d.x, 0f, d.y);
            }
            AddBand(vertices, normals, triangles, i => OnFloor(i, inner), i => OnFloor(i, outer), _ => Vector3.up);
            return ToMesh("FloorRing", vertices, normals, triangles);
        }

        // Dải khép kín giữa hai vòng điểm. Chiều quay của tam giác được chọn theo pháp tuyến.
        private static void AddBand(
            List<Vector3> vertices, List<Vector3> normals, List<int> triangles,
            System.Func<int, Vector3> inner, System.Func<int, Vector3> outer, System.Func<int, Vector3> normal)
        {
            int start = vertices.Count;
            for (int i = 0; i <= k_Segments; i++)
            {
                vertices.Add(inner(i));
                vertices.Add(outer(i));
                normals.Add(normal(i));
                normals.Add(normal(i));
            }

            for (int i = 0; i < k_Segments; i++)
            {
                int a = start + i * 2;
                AddTriangle(a, a + 1, a + 3);
                AddTriangle(a, a + 3, a + 2);
            }

            void AddTriangle(int a, int b, int c)
            {
                Vector3 cross = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                if (cross.sqrMagnitude < 1e-12f) return; // tam giác suy biến ở tâm đĩa
                triangles.Add(a);
                bool flip = Vector3.Dot(cross, normals[a]) < 0f;
                triangles.Add(flip ? c : b);
                triangles.Add(flip ? b : c);
            }
        }

        private static Vector3 Direction(int segment)
        {
            float angle = (segment % k_Segments) * Mathf.PI * 2f / k_Segments;
            return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
        }

        private static Mesh ToMesh(
            string name, List<Vector3> vertices, List<Vector3> normals, params List<int>[] triangles)
        {
            var mesh = new Mesh { name = name, subMeshCount = triangles.Length };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ── Asset ────────────────────────────────────────────────────────────

        // Ghi đè nội dung của mesh cũ thay vì tạo lại, để GUID và mọi tham chiếu giữ nguyên.
        private static Mesh SaveMesh(string name, Mesh mesh)
        {
            EnsureFolder(k_ArtDir);
            string path = $"{k_ArtDir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Material GetOrCreateMaterial(string name, Color color)
        {
            EnsureFolder(k_ArtDir);
            string path = $"{k_ArtDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        public static T GetOrCreateScriptableObject<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            int slash = assetPath.LastIndexOf('/');
            string parent = assetPath.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, assetPath.Substring(slash + 1));
        }
    }
}
#endif
