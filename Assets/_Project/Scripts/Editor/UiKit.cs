#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ARLaserTag.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ARLaserTag.Editor
{
    /// <summary>Màu, phông, ảnh và các mảnh ghép dùng chung khi dựng giao diện bằng code.</summary>
    internal static class UiKit
    {
        private const string k_FontDir = "Assets/_Project/Art/Fonts";
        private const string k_UiDir   = "Assets/_Project/Art/UI";
        private const string k_IconDir = k_UiDir + "/Icons";
        private const string k_WeaponIconDir = "Assets/_Project/Art/WeaponIcons";
        private const string k_TextPath = "Assets/_Project/Localization/vi.txt";

        // Góc vát của các ảnh khung nằm trong 30 điểm ảnh tính từ mép.
        private const float k_FrameBorder = 32f;

        internal static readonly Color PanelColor     = new Color(0.03f, 0.05f, 0.12f, 0.88f);
        internal static readonly Color BarColor       = new Color(0.03f, 0.05f, 0.12f, 0.72f);
        internal static readonly Color CellColor      = new Color(0.08f, 0.13f, 0.27f, 0.92f);
        internal static readonly Color TrackColor     = new Color(0.16f, 0.26f, 0.48f, 0.6f);
        internal static readonly Color RowColor       = new Color(0.05f, 0.08f, 0.18f, 0.9f);
        internal static readonly Color RowAltColor    = new Color(0.08f, 0.13f, 0.27f, 0.9f);
        internal static readonly Color AccentColor    = new Color(0f, 0.898f, 1f);       // #00E5FF
        internal static readonly Color SecondaryColor = new Color(0.2f, 0.6f, 1f);
        internal static readonly Color PurpleColor    = new Color(0.72f, 0.45f, 1f);
        internal static readonly Color FireColor      = new Color(1f, 0.54f, 0f);        // #FF8A00
        internal static readonly Color MutedTextColor = new Color(0.72f, 0.8f, 0.9f);
        internal static readonly Color ButtonTextColor = Color.black;

        /// <summary>Cạnh nhỏ nhất của vùng chạm: 48 dp trên điện thoại 1080p–1440p, với Canvas 1920×1080.</summary>
        internal const float MinTouch = 136f;

        internal static readonly Vector2 Center      = new Vector2(0.5f, 0.5f);
        internal static readonly Vector2 TopLeft     = new Vector2(0f, 1f);
        internal static readonly Vector2 TopCenter   = new Vector2(0.5f, 1f);
        internal static readonly Vector2 TopRight    = new Vector2(1f, 1f);
        internal static readonly Vector2 BottomLeft  = new Vector2(0f, 0f);
        internal static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        internal static readonly Vector2 BottomRight = new Vector2(1f, 0f);

        private static TMP_FontAsset s_BodyFont;
        private static TMP_FontAsset s_TitleFont;

        internal static TMP_FontAsset BodyFont =>
            s_BodyFont != null ? s_BodyFont : s_BodyFont = GetOrCreateFont("BeVietnamPro-Medium", "ARLaserTag_Vi");

        internal static TMP_FontAsset TitleFont =>
            s_TitleFont != null ? s_TitleFont : s_TitleFont = GetOrCreateFont("ChakraPetch-Bold", "ARLaserTag_Title");

        internal static TextAsset TextFile => Load<TextAsset>(k_TextPath);

        internal static TextCatalog Texts { get; private set; }

        /// <summary>Gọi trước khi dựng giao diện: đặt kiểu import cho ảnh và đọc lại file chữ.</summary>
        internal static void Prepare()
        {
            Texts = new TextCatalog(TextFile.text);
            ImportSprites(k_UiDir);
            ImportSprites(k_WeaponIconDir);
        }

        internal static Sprite UiSprite(string name) => Load<Sprite>($"{k_UiDir}/{name}.png");
        internal static Sprite Icon(string name) => Load<Sprite>($"{k_IconDir}/{name}.png");
        internal static Sprite WeaponIcon(string name) => Load<Sprite>($"{k_WeaponIconDir}/T_Icon_{name}.png");

        internal static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException($"[ARLT] Thiếu {typeof(T).Name}: {path}");
        }

        // ---------------------------------------------------------------------
        // Mảnh ghép
        // ---------------------------------------------------------------------

        internal static RectTransform BuildRect(string name, Transform parent)
        {
            var rt = new GameObject(name).AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            SetFullStretch(rt);
            return rt;
        }

        internal static Image BuildImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var image = BuildRect(name, parent).gameObject.AddComponent<Image>();
            image.sprite        = sprite;
            image.color         = color;
            image.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
            else image.preserveAspect = true;
            return image;
        }

        internal static Image BuildPanel(string name, Transform parent, Color color) =>
            BuildImage(name, parent, UiSprite("UI_Panel"), color);

        internal static TextMeshProUGUI BuildText(string name, Transform parent, float size, Color color)
        {
            var tmp = BuildRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font             = BodyFont;
            tmp.fontSize         = size;
            tmp.color            = color;
            tmp.alignment        = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget    = false;
            return tmp;
        }

        /// <summary>Chữ cố định, lấy theo khóa trong file chữ.</summary>
        internal static TextMeshProUGUI BuildLabel(string key, Transform parent, float size, Color color)
        {
            TextMeshProUGUI tmp = BuildText(key, parent, size, color);
            Localize(tmp, key);
            return tmp;
        }

        /// <summary>Tiêu đề chữ lớn, tự thu nhỏ nếu không đủ chỗ.</summary>
        internal static TextMeshProUGUI BuildTitle(string key, Transform parent, float size, Color color)
        {
            TextMeshProUGUI tmp = BuildLabel(key, parent, size, color);
            tmp.font = TitleFont;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            return tmp;
        }

        internal static void Localize(TMP_Text text, string key)
        {
            if (!Texts.All.ContainsKey(key)) throw new ArgumentException($"[ARLT] File chữ thiếu khóa '{key}'.");
            Wire(text.gameObject.AddComponent<LocalizedLabel>(), ("_key", key));
            text.text = Texts.Get(key);
        }

        internal static GameObject BuildButton(
            Transform parent, string label, Color background, Color textColor, string name = "Button") =>
            BuildButton<Button>(parent, label, background, textColor, name);

        internal static GameObject BuildButton<T>(
            Transform parent, string label, Color background, Color textColor, string name) where T : Selectable
        {
            Image image = BuildImage(name, parent, UiSprite("UI_Button"), background);
            image.raycastTarget = true;
            GameObject go = image.gameObject;
            image.rectTransform.sizeDelta = new Vector2(0f, MinTouch);

            var layout = go.AddComponent<LayoutElement>();
            layout.minHeight       = MinTouch;
            layout.preferredHeight = MinTouch;

            var selectable = go.AddComponent<T>();
            selectable.targetGraphic = image;
            ColorBlock colors = selectable.colors;
            colors.pressedColor  = new Color(0.65f, 0.65f, 0.65f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            selectable.colors = colors;
            // Giao diện chỉ dùng cảm ứng; điều hướng bằng phím làm nút Back của Android chạy lung tung.
            selectable.navigation = new Navigation { mode = Navigation.Mode.None };

            TextMeshProUGUI tmp = BuildText("Label", go.transform, 36f, textColor);
            tmp.text      = label;
            tmp.fontStyle = FontStyles.Bold;
            return go;
        }

        /// <summary>Nút có chữ theo khóa và biểu tượng bên trái.</summary>
        internal static Button BuildMenuButton(
            string key, Transform parent, string icon, Color background, Color textColor, string name)
        {
            Button button = BuildButton(parent, "", background, textColor, name).GetComponent<Button>();
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            Localize(label, key);
            label.fontSize = 40f;
            if (icon == null) return button;
            Image image = BuildImage("Icon", button.transform, Icon(icon), textColor);
            Place(image.rectTransform, new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(64f, 64f));
            label.alignment = TextAlignmentOptions.Left;
            Inset(label.rectTransform, 124f, 0f, 24f, 0f);
            return button;
        }

        /// <summary>Nút vuông chỉ có biểu tượng.</summary>
        internal static Button BuildIconButton(Transform parent, string icon, Color background, Color iconColor, string name)
        {
            GameObject go = BuildButton(parent, "", background, iconColor, name);
            Object.DestroyImmediate(go.GetComponentInChildren<TextMeshProUGUI>().gameObject);
            Place(BuildImage("Icon", go.transform, Icon(icon), iconColor).rectTransform, Center, Vector2.zero, new Vector2(72f, 72f));
            return go.GetComponent<Button>();
        }

        // ---------------------------------------------------------------------
        // Bố cục
        // ---------------------------------------------------------------------

        /// <summary>Neo và tâm xoay trùng nhau, nên vị trí là khoảng cách từ mép hoặc góc đã neo.</summary>
        internal static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta        = size;
        }

        /// <summary>Lấp đầy khối cha, chừa lề mỗi cạnh.</summary>
        internal static void Inset(RectTransform rt, float left, float bottom, float right, float top) =>
            Fill(rt, Vector2.zero, Vector2.one, left, bottom, right, top);

        /// <summary>Lấp đầy một phần của khối cha (tính theo tỉ lệ), chừa lề mỗi cạnh.</summary>
        internal static void Fill(
            RectTransform rt, Vector2 min, Vector2 max, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        internal static void SetFullStretch(RectTransform rt) => Inset(rt, 0f, 0f, 0f, 0f);

        /// <summary>Chia đều khối cha thành lưới và đặt phần tử vào một ô, đếm từ góc trên bên trái.</summary>
        internal static void PlaceInGrid(RectTransform rt, int index, int columns, int rows, float gap)
        {
            int column = index % columns, row = index / columns;
            var min = new Vector2((float)column / columns, 1f - (float)(row + 1) / rows);
            var max = new Vector2((float)(column + 1) / columns, 1f - (float)row / rows);
            Fill(rt, min, max,
                gap * column / columns, gap * (rows - 1 - row) / rows,
                gap * (columns - 1 - column) / columns, gap * row / rows);
        }

        // ---------------------------------------------------------------------
        // Gán tham chiếu
        // ---------------------------------------------------------------------

        /// <summary>Đặt giá trị object reference và ném lỗi nếu không tìm thấy property.</summary>
        internal static void SetObjectProp(SerializedObject so, string propName, Object value) =>
            Find(so, propName).objectReferenceValue = value;

        /// <summary>Gán nhiều trường được serialize; trường sai tên hoặc tham chiếu rỗng là lỗi.</summary>
        internal static void Wire(Object target, params (string name, object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach ((string name, object value) in fields)
            {
                SerializedProperty prop = Find(so, name);
                switch (value)
                {
                    case string text: prop.stringValue = text; break;
                    case bool flag: prop.boolValue = flag; break;
                    case float number: prop.floatValue = number; break;
                    case Color color: prop.colorValue = color; break;
                    case Object reference when reference != null: prop.objectReferenceValue = reference; break;
                    case IReadOnlyList<Object> list:
                        prop.arraySize = list.Count;
                        for (int i = 0; i < list.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                        break;
                    default: throw new ArgumentException($"[ARLT] Chưa có giá trị cho {target.GetType().Name}.{name}.");
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Find(SerializedObject so, string name) =>
            so.FindProperty(name) ?? throw new ArgumentException(
                $"Không tìm thấy SerializedProperty '{name}' trên {so.targetObject.GetType().Name}. " +
                "Hãy kiểm tra tên field trong class tương ứng.");

        // ---------------------------------------------------------------------
        // Import
        // ---------------------------------------------------------------------

        private static void ImportSprites(string folder)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                bool frame = name is "UI_Panel" or "UI_Outline" or "UI_Button";
                Vector4 border = frame ? Vector4.one * k_FrameBorder : Vector4.zero;

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.textureType == TextureImporterType.Sprite && importer.spriteBorder == border) continue;
                importer.textureType         = TextureImporterType.Sprite;
                importer.spriteImportMode    = SpriteImportMode.Single;
                importer.spriteBorder        = border;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled       = false;
                importer.wrapMode            = TextureWrapMode.Clamp;
                // Khung nhỏ mà nén thì viền bị lem khi kéo giãn.
                importer.textureCompression  = frame ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        private static TMP_FontAsset GetOrCreateFont(string source, string name)
        {
            string path = $"{k_FontDir}/{name}.asset";
            var sourceFont = Load<Font>($"{k_FontDir}/{source}.ttf");
            string characters = BuildCharacterSet();

            // Dựng lại khi đổi phông nguồn hoặc khi bộ ký tự có thêm chữ mới.
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null
                && Array.IndexOf(sourceFont.fontNames, existing.faceInfo.familyName) >= 0
                && existing.HasCharacters(characters, out List<char> _))
                return existing;
            if (existing != null) AssetDatabase.DeleteAsset(path);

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
            fa.name = name;

            if (!fa.TryAddCharacters(characters, out string missing) || !string.IsNullOrEmpty(missing))
                throw new InvalidOperationException($"Phông {source} thiếu ký tự: '{missing}'");
            fa.atlasPopulationMode = AtlasPopulationMode.Static;

            AssetDatabase.CreateAsset(fa, path);

            // Material và atlas phải là sub-asset, nếu không tham chiếu sẽ mất khi mở lại project.
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            for (int i = 0; i < fa.atlasTextures.Length; i++)
            {
                Texture2D atlas = fa.atlasTextures[i];
                if (atlas == null) continue;
                atlas.name = $"{fa.name} Atlas {i}";
                AssetDatabase.AddObjectToAsset(atlas, fa);
            }

            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path);

            Debug.Log($"[ARLT] Đã tạo phông {path} từ {source}.");
            return Load<TMP_FontAsset>(path);
        }

        /// <summary>ASCII, toàn bộ chữ cái tiếng Việt có dấu và các dấu câu dùng trong giao diện.</summary>
        private static string BuildCharacterSet()
        {
            var sb = new StringBuilder();
            for (char c = ' '; c <= '~'; c++)
                sb.Append(c);
            sb.Append("ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư");
            for (char c = '\u1EA0'; c <= '\u1EF9'; c++) // Ạ … ỹ
                sb.Append(c);
            sb.Append("\u00A0“”‘’–—…•·°×≥≤©");
            return sb.ToString();
        }

        internal static void EnsureFolder(string assetPath)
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
