using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ARLaserTag.Gameplay;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>File chữ tiếng Việt phải đủ khóa, không thừa khóa và vẽ được bằng phông của game.</summary>
    [TestFixture]
    public class TextCatalogTests
    {
        private const string k_TextDir = "Assets/_Project/Localization/";

        private static string ReadText(string name) =>
            AssetDatabase.LoadAssetAtPath<TextAsset>(k_TextDir + name).text;

        private static TextCatalog Shipped() => new TextCatalog(ReadText("vi.txt"));

        [Test]
        public void Parse_SkipsCommentsAndBlankLines_KeepsEqualsInValue()
        {
            var texts = new TextCatalog("# ghi chú\r\n\r\na.b = Điểm = 5\\nDòng hai\r\nc=x");
            Assert.AreEqual(2, texts.All.Count);
            Assert.AreEqual("Điểm = 5\nDòng hai", texts.Get("a.b"));
            Assert.AreEqual("x", texts.Get("c"));
        }

        [TestCase("a = 1\na = 2")]
        [TestCase("không có dấu bằng")]
        [TestCase("= thiếu khóa")]
        public void Parse_BadLine_Throws(string source) =>
            Assert.Throws<FormatException>(() => new TextCatalog(source));

        [Test]
        public void Get_UnknownKey_ShowsKey() => Assert.AreEqual("[a.b]", new TextCatalog("").Get("a.b"));

        [Test]
        public void Format_UsesVietnameseSeparators() =>
            Assert.AreEqual("1.234.567 và 2,5", new TextCatalog("k = {0:N0} và {1:0.#}").Format("k", 1234567, 2.5f));

        [TestCase(0, "0:00")]
        [TestCase(9, "0:09")]
        [TestCase(125, "2:05")]
        public void Clock_ShowsMinutesAndSeconds(int seconds, string expected) =>
            Assert.AreEqual(expected, TextCatalog.Clock(seconds));

        [TestCase("vi.txt", "ARLaserTag_Vi")]
        [TestCase("vi.txt", "ARLaserTag_Title")]
        [TestCase("licenses.txt", "ARLaserTag_Vi")]
        [TestCase("privacy.txt", "ARLaserTag_Vi")]
        public void ShippedText_IsDrawable(string file, string fontName)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"Assets/_Project/Art/Fonts/{fontName}.asset");
            string text = new string(ReadText(file).Where(c => !char.IsControl(c)).ToArray());
            font.HasCharacters(text, out List<char> missing);
            Assert.IsTrue(missing == null || missing.Count == 0,
                $"{fontName} thiếu: {string.Join(" ", missing ?? new List<char>())}");
        }

        /// <summary>Hai bài chữ này được chép vào scene lúc dựng, sửa file mà quên dựng lại thì game hiện bản cũ.</summary>
        [TestCase("licenses.txt")]
        [TestCase("privacy.txt")]
        public void Scene_ShowsCurrentDocument(string file)
        {
            string expected = ReadText(file).Replace("\r", "").Trim();
            Scene scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/ARSmokeTest.unity");
            try
            {
                Assert.IsTrue(scene.GetRootGameObjects()
                        .SelectMany(root => root.GetComponentsInChildren<TMP_Text>(true))
                        .Any(label => label.text.Replace("\r", "").Trim() == expected),
                    $"Scene chưa có nội dung mới của {file}: chạy lại RebuildAll với -forceRebuildScene.");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void EveryModeAndWeapon_HasItsTexts()
        {
            TextCatalog texts = Shipped();
            var matches = AssetDatabase.LoadAssetAtPath<MatchSettings>("Assets/_Project/ScriptableObjects/MatchSettings.asset");
            var weapons = AssetDatabase.LoadAssetAtPath<WeaponSettings>("Assets/_Project/ScriptableObjects/WeaponSettings.asset");
            foreach (MatchMode mode in matches.Modes)
            {
                Assert.IsTrue(texts.All.ContainsKey($"mode.{mode.Id}.name"), mode.Id);
                Assert.IsTrue(texts.All.ContainsKey($"mode.{mode.Id}.desc"), mode.Id);
            }
            foreach (WeaponDefinition weapon in weapons.Weapons)
                Assert.IsTrue(texts.All.ContainsKey($"weapon.{weapon.Id}.desc"), weapon.Id);
        }

        // Quét mã nguồn để không có khóa viết sai và không có chữ thừa trong file dịch.
        [Test]
        public void KeysInCode_MatchKeysInFile()
        {
            TextCatalog texts = Shipped();
            string scripts = Path.Combine(Application.dataPath, "_Project/Scripts");
            var used = new HashSet<string>();
            string groups = string.Join("|", texts.All.Keys.Select(k => k.Split('.')[0]).Distinct());
            foreach (string folder in new[] { "UI", "Bootstrap", "Editor" })
            foreach (string file in Directory.GetFiles(Path.Combine(scripts, folder), "*.cs"))
            foreach (Match found in Regex.Matches(File.ReadAllText(file), $"\"((?:{groups})\\.[a-z0-9_.]+)\""))
            {
                string key = found.Groups[1].Value;
                if (key.EndsWith(".txt") || key.EndsWith(".json")) continue;
                if (key.StartsWith("dialog."))
                    foreach (string part in new[] { ".title", ".body", ".ok" }) used.Add(key + part);
                else
                    used.Add(key);
            }
            CollectionAssert.IsEmpty(used.Where(k => !texts.All.ContainsKey(k)), "Khóa dùng trong code mà file chữ không có");

            var built = new Regex(@"^(mode\..+\.(name|desc)|weapon\..+\.desc)$");
            CollectionAssert.IsEmpty(texts.All.Keys.Where(k => !used.Contains(k) && !built.IsMatch(k)), "Chữ không được dùng ở đâu");
        }
    }
}
