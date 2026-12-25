#if UNITY_EDITOR
// Công cụ editor tạo prefab phòng thử marker dùng cho XR Simulation PlayMode.
// Idempotent: có thể chạy nhiều lần, chỉ ghi prefab của chính mình.
// Prefab KHÔNG ở thư mục Resources và không được scene tham chiếu, nên không vào APK.

using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Simulation;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Tạo prefab phòng thử marker tại
    /// <c>Assets/_Project/Tests/PlayMode/Environments/MarkerRoom.prefab</c>.
    /// Phòng là một căn phòng đơn giản 10 × 10 m gồm sàn và bốn bức tường dạng primitive,
    /// một <c>SimulationEnvironment</c> và hai <c>SimulatedTrackedImage</c> nằm phẳng trên sàn:
    /// <list type="bullet">
    ///   <item>Marker A tại (0.7, 0.002, 0.4), xoay ngang 30°.</item>
    ///   <item>Marker B cách A đúng 5,00 m theo hướng forward của A, cùng góc xoay.</item>
    /// </list>
    /// </summary>
    public static class MarkerRoomBuilder
    {
        private const string k_PrefabPath = "Assets/_Project/Tests/PlayMode/Environments/MarkerRoom.prefab";
        private const string k_MarkerAPath = "Assets/_Project/Art/Markers/ArenaMarker_A.png";
        private const string k_MarkerBPath = "Assets/_Project/Art/Markers/ArenaMarker_B.png";
        private const string k_EnvFolder = "Assets/_Project/Tests/PlayMode/Environments";

        // Kích thước vật lý thực của mỗi marker (mét): 180 × 250 mm
        private static readonly Vector2 k_MarkerSize = new Vector2(0.18f, 0.25f);

        // Vị trí và góc xoay của marker A (không ở gốc tọa độ, góc không tầm thường)
        private static readonly Vector3 k_MarkerAPos = new Vector3(0.7f, 0.002f, 0.4f);
        private const float k_MarkerAYaw = 30f;

        // Marker B cách A đúng 5 m theo hướng forward của A
        private const float k_MarkerBDistanceMeters = 5f;

        [MenuItem("AR Laser Tag/Tạo phòng thử marker")]
        public static void Build()
        {
            EnsureFolder(k_EnvFolder);

            // ── 1. Tạo GameObject gốc của prefab ────────────────────────────
            var root = new GameObject("MarkerRoom");

            try
            {
                BuildRoom(root);

                // ── 2. Lưu prefab (ghi đè nếu đã tồn tại) ──────────────────
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, k_PrefabPath);

                if (prefab == null)
                    throw new InvalidOperationException(
                        $"[ARLT] PrefabUtility.SaveAsPrefabAsset trả về null cho '{k_PrefabPath}'.");

                AssetDatabase.Refresh();
                Debug.Log($"[ARLT] Prefab phòng thử marker đã được tạo tại: {k_PrefabPath}");
            }
            finally
            {
                // Dọn dẹp instance tạm, dù có lỗi hay không
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // ── Xây dựng nội dung phòng ──────────────────────────────────────────

        private static void BuildRoom(GameObject root)
        {
            // ── Sàn ────────────────────────────────────────────────────────
            // Cube dẹt dùng làm sàn. BoxCollider có sẵn của primitive là đủ: bộ quét mặt phẳng
            // của XR Simulation bắn tia vật lý vào collider.
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.005f, 0f);
            floor.transform.localScale = new Vector3(10f, 0.01f, 10f);

            // ── Bốn bức tường ───────────────────────────────────────────────
            CreateWall(root.transform, "WallNorth", new Vector3(0f, 1.5f, 5f), new Vector3(10f, 3f, 0.1f));
            CreateWall(root.transform, "WallSouth", new Vector3(0f, 1.5f, -5f), new Vector3(10f, 3f, 0.1f));
            CreateWall(root.transform, "WallEast", new Vector3(5f, 1.5f, 0f), new Vector3(0.1f, 3f, 10f));
            CreateWall(root.transform, "WallWest", new Vector3(-5f, 1.5f, 0f), new Vector3(0.1f, 3f, 10f));

            // ── SimulationEnvironment (internal class, thêm qua reflection) ──
            AddSimulationEnvironment(root);

            // ── Hai SimulatedTrackedImage ───────────────────────────────────
            var markerAYawRot = Quaternion.Euler(0f, k_MarkerAYaw, 0f);

            // Marker A: không ở gốc tọa độ, xoay một góc không tầm thường
            var markerA = AddMarkerObject(root.transform, "Marker A", k_MarkerAPos, markerAYawRot, k_MarkerAPath);

            // Marker B: cách A đúng 5 m theo hướng forward của A, cùng góc xoay
            var markerBForward = markerAYawRot * Vector3.forward;
            var markerBPos = k_MarkerAPos + markerBForward * k_MarkerBDistanceMeters;
            markerBPos.y = k_MarkerAPos.y; // giữ cùng độ cao
            var markerB = AddMarkerObject(root.transform, "Marker B", markerBPos, markerAYawRot, k_MarkerBPath);

            // Ghi nhật ký vị trí để kiểm tra
            Debug.Log($"[ARLT] Marker A: {markerA.transform.localPosition}, xoay Y={k_MarkerAYaw}°");
            Debug.Log($"[ARLT] Marker B: {markerB.transform.localPosition} (cách A {k_MarkerBDistanceMeters} m theo forward)");
        }

        private static void CreateWall(Transform parent, string name, Vector3 localPos, Vector3 localScale)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = localPos;
            wall.transform.localScale = localScale;
        }

        // ── Thêm SimulationEnvironment qua reflection (class internal) ───────

        private static void AddSimulationEnvironment(GameObject go)
        {
            var simAssembly = typeof(SimulationLoader).Assembly;
            var envType = simAssembly.GetType("UnityEngine.XR.Simulation.SimulationEnvironment");

            if (envType == null)
                throw new InvalidOperationException(
                    "[ARLT] Không tìm thấy kiểu SimulationEnvironment trong AR Foundation.");

            var env = new SerializedObject(go.AddComponent(envType));

            // Đặt pose bắt đầu của camera: bên trong phòng, cao 1,5 m, nhìn về phía marker
            var startingPose = FindRequired(env, "m_CameraStartingPose");
            FindRequired(startingPose, "position").vector3Value = new Vector3(0.7f, 1.5f, -1f);
            FindRequired(startingPose, "rotation").quaternionValue = Quaternion.identity;

            // Giới hạn chuyển động camera đủ rộng để bài kiểm thử di chuyển tới các marker
            FindRequired(env, "m_CameraMovementBounds").boundsValue =
                new Bounds(new Vector3(0f, 1.5f, 2.5f), new Vector3(8f, 4f, 10f));

            env.ApplyModifiedPropertiesWithoutUndo();
        }

        // ── Thêm SimulatedTrackedImage ────────────────────────────────────────

        private static GameObject AddMarkerObject(
            Transform parent, string objectName,
            Vector3 localPos, Quaternion localRot, string texturePath)
        {
            // Ảnh phải có GUID khớp với ArenaMarkerLibrary thì marker mới nhận đúng tên.
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
                throw new InvalidOperationException(
                    $"[ARLT] Không tìm thấy ảnh marker '{texturePath}'. Hãy chạy Tools/generate_markers.py trước.");

            // SimulatedTrackedImage yêu cầu MeshFilter + MeshRenderer (RequireComponent)
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            // Hướng: transform.up = thế giới +Y (phát hiện từ camera nhìn xuống);
            // chỉ xoay quanh trục Y (ngang) để không làm lệch phương pháp tuyến
            go.transform.localRotation = localRot;

            // Thêm SimulatedTrackedImage (public class)
            var tracked = go.AddComponent<SimulatedTrackedImage>();

            // Đặt kích thước vật lý qua SerializedObject để Unity lưu đúng vào prefab asset
            var so = new SerializedObject(tracked);
            FindRequired(so, "m_ImagePhysicalSizeMeters").vector2Value = k_MarkerSize;
            FindRequired(so, "m_Image").objectReferenceValue = texture;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Mesh và Material KHÔNG được lưu vào prefab asset (theo comment trong SimulatedTrackedImage):
            // chúng sẽ được tạo lại bởi OnEnable khi prefab được khởi tạo lúc runtime.

            return go;
        }

        // ── Trợ giúp SerializedObject ─────────────────────────────────────────

        // Các trường này là private của AR Foundation; đổi tên khi nâng package thì phải báo lỗi ngay.
        private static SerializedProperty FindRequired(SerializedObject target, string fieldName) =>
            target.FindProperty(fieldName) ?? throw MissingField(target.targetObject.GetType().Name, fieldName);

        private static SerializedProperty FindRequired(SerializedProperty parent, string fieldName) =>
            parent.FindPropertyRelative(fieldName) ?? throw MissingField(parent.propertyPath, fieldName);

        private static InvalidOperationException MissingField(string owner, string fieldName) =>
            new InvalidOperationException($"[ARLT] Không tìm thấy trường '{fieldName}' trên {owner}.");

        // ── Tiện ích thư mục ──────────────────────────────────────────────────

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
                return;

            int slash = assetPath.LastIndexOf('/');
            string parent = assetPath.Substring(0, slash);
            string child = assetPath.Substring(slash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
