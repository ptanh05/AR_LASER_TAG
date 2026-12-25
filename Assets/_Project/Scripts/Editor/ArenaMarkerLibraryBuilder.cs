#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.XR.ARSubsystems;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Tạo hoặc cập nhật thư viện marker cho căn chỉnh sân đấu.
    /// Dùng menu "AR Laser Tag → Tạo thư viện marker" hoặc gọi <see cref="GetOrCreate"/> từ code khác.
    ///
    /// Lưu ý về build ARCore:
    ///   ARCoreImageLibraryBuildProcessor (callbackOrder = 2) ghi dữ liệu imgdb nhị phân
    ///   vào trường m_DataStore của .asset khi build cho Android. AR Foundation
    ///   XRReferenceImageLibraryBuildProcessor xóa dữ liệu này TRƯỚC build (callbackOrder = -1000)
    ///   và SAU build thành công (callbackOrder = +1000, IPostprocessBuildWithReport).
    ///   Nếu build bị hỏng giữa chừng sau khi ARCore đã ghi imgdb, postprocessor có thể
    ///   không chạy và .asset còn dữ liệu nhị phân. File này phải nằm trong Git (scene tham chiếu nó),
    ///   nên sau một lần build hỏng hãy xem git diff và trả file về bản cũ trước khi commit.
    /// </summary>
    public static class ArenaMarkerLibraryBuilder
    {
        const string k_LibraryPath = "Assets/_Project/Art/Markers/ArenaMarkerLibrary.asset";
        const string k_MarkerAPath = "Assets/_Project/Art/Markers/ArenaMarker_A.png";
        const string k_MarkerBPath = "Assets/_Project/Art/Markers/ArenaMarker_B.png";
        const string k_MarkerAName = "ArenaMarker_A";
        const string k_MarkerBName = "ArenaMarker_B";

        // Kích thước vật lý thật của marker: 0.18 m × 0.25 m (rộng × cao)
        static readonly Vector2 k_MarkerSize = new Vector2(0.18f, 0.25f);

        // -------------------------------------------------------------------------
        // Điểm vào từ menu Unity
        // -------------------------------------------------------------------------

        [MenuItem("AR Laser Tag/Tạo thư viện marker")]
        public static void BuildFromMenu()
        {
            GetOrCreate();
            Debug.Log("[ARLT] Thư viện marker đã được tạo/cập nhật tại: " + k_LibraryPath);
        }

        // -------------------------------------------------------------------------
        // Phương thức chính — idempotent
        // -------------------------------------------------------------------------

        /// <summary>
        /// Đảm bảo thư viện marker tồn tại với đúng hai ảnh, giữ nguyên GUID của các entry cũ.
        /// Ném ngoại lệ nếu thiếu file PNG.
        /// </summary>
        public static XRReferenceImageLibrary GetOrCreate()
        {
            // Kiểm tra PNG trước khi làm bất cứ việc gì
            if (!File.Exists(k_MarkerAPath))
                throw new InvalidOperationException(
                    $"Không tìm thấy ảnh marker A tại '{k_MarkerAPath}'. " +
                    "Hãy chạy Tools/generate_markers.py trước.");
            if (!File.Exists(k_MarkerBPath))
                throw new InvalidOperationException(
                    $"Không tìm thấy ảnh marker B tại '{k_MarkerBPath}'. " +
                    "Hãy chạy Tools/generate_markers.py trước.");

            // Cài đặt TextureImporter cho cả hai PNG
            ConfigureTextureImporter(k_MarkerAPath);
            ConfigureTextureImporter(k_MarkerBPath);

            // Tải texture sau khi đã import lại
            var texA = AssetDatabase.LoadAssetAtPath<Texture2D>(k_MarkerAPath);
            var texB = AssetDatabase.LoadAssetAtPath<Texture2D>(k_MarkerBPath);
            if (texA == null)
                throw new InvalidOperationException(
                    $"Không load được Texture2D từ '{k_MarkerAPath}' sau khi cài importer.");
            if (texB == null)
                throw new InvalidOperationException(
                    $"Không load được Texture2D từ '{k_MarkerBPath}' sau khi cài importer.");

            // Tải hoặc tạo asset thư viện
            var library = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(k_LibraryPath);
            if (library == null)
            {
                EnsureFolder("Assets/_Project/Art/Markers");
                library = ScriptableObject.CreateInstance<XRReferenceImageLibrary>();
                AssetDatabase.CreateAsset(library, k_LibraryPath);
            }

            // Xóa các entry không thuộc hai marker này (duyệt ngược để tránh lệch chỉ số)
            for (int i = library.count - 1; i >= 0; i--)
            {
                string n = library[i].name;
                if (n != k_MarkerAName && n != k_MarkerBName)
                    library.RemoveAt(i);
            }

            // Tìm chỉ số; thêm mới nếu thiếu — GUID mới được gán tự động, entry cũ giữ GUID cũ
            int idxA = FindByName(library, k_MarkerAName);
            if (idxA < 0)
            {
                library.Add();
                idxA = library.count - 1;
            }

            int idxB = FindByName(library, k_MarkerBName);
            if (idxB < 0)
            {
                library.Add();
                idxB = library.count - 1;
            }

            // Cập nhật từng entry mà không đụng đến GUID của entry
            library.SetName(idxA, k_MarkerAName);
            // keepTexture = false: ARCore sao chép file PNG gốc khi build, không cần runtime texture
            library.SetTexture(idxA, texA, false);
            library.SetSpecifySize(idxA, true);
            library.SetSize(idxA, k_MarkerSize);

            library.SetName(idxB, k_MarkerBName);
            library.SetTexture(idxB, texB, false);
            library.SetSpecifySize(idxB, true);
            library.SetSize(idxB, k_MarkerSize);

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();

            return library;
        }

        // -------------------------------------------------------------------------
        // Tiện ích
        // -------------------------------------------------------------------------

        /// <summary>
        /// Đặt cài đặt TextureImporter cho PNG: Default, không mipmap, không co giãn NPOT, không nén.
        /// ARCore sao chép file PNG gốc khi build nên không cần texture nén;
        /// XR Simulation chỉ dùng GUID để khớp ảnh nên compression không ảnh hưởng.
        /// </summary>
        static void ConfigureTextureImporter(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is not TextureImporter importer)
                throw new InvalidOperationException(
                    $"[ARLT] '{assetPath}' không được Unity nhập như một ảnh.");

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Default)
            {
                importer.textureType = TextureImporterType.Default;
                dirty = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }
            if (importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                dirty = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                dirty = true;
            }

            if (dirty)
                importer.SaveAndReimport();
        }

        static int FindByName(XRReferenceImageLibrary library, string name)
        {
            for (int i = 0; i < library.count; i++)
            {
                if (library[i].name == name)
                    return i;
            }
            return -1;
        }

        static void EnsureFolder(string assetPath)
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
