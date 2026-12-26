using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra kiến trúc: tải các file asmdef và xác nhận chiều phụ thuộc được phép
    /// theo hợp đồng: Core → không có gì; Utilities → Core; AR → Core, Utilities, ARFoundation;
    /// Combat → Core, Utilities; Weapons và Gameplay → Core, Utilities, Combat (không biết AR);
    /// Player và Online → Core, Utilities; Multiplayer → các module trò chơi và gói mạng (không biết AR, UI);
    /// UI → các module trò chơi, TMP, uGUI (không biết AR);
    /// Bootstrap → mọi module trên, TMP, uGUI.
    /// </summary>
    [TestFixture]
    public class ArchitectureTests
    {
        // Đường dẫn tương đối so với Application.dataPath
        private const string ScriptsRelPath = "_Project/Scripts";

        private string ScriptsRoot => Path.Combine(Application.dataPath, ScriptsRelPath);

        // ---------------------------------------------------------------------------
        // Trợ giúp đọc asmdef
        // ---------------------------------------------------------------------------

        [Serializable]
        private class AsmdefData
        {
            public string name = "";
            public string[] references = Array.Empty<string>();
        }

        private AsmdefData ReadAsmdef(string subPath)
        {
            string fullPath = Path.Combine(ScriptsRoot, subPath);
            Assert.IsTrue(File.Exists(fullPath), $"Không tìm thấy asmdef: {fullPath}");
            string json = File.ReadAllText(fullPath);
            return JsonUtility.FromJson<AsmdefData>(json);
        }

        private static void AssertContains(string[] references, string expected)
        {
            Assert.Contains(expected, references,
                $"Thiếu tham chiếu \"{expected}\" trong [{string.Join(", ", references)}]");
        }

        private static void AssertNotContains(string[] references, string forbidden)
        {
            Assert.IsFalse(
                Array.Exists(references, r => string.Equals(r, forbidden, StringComparison.OrdinalIgnoreCase)),
                $"Tham chiếu bị cấm \"{forbidden}\" xuất hiện trong [{string.Join(", ", references)}]");
        }

        // ---------------------------------------------------------------------------
        // Core: không tham chiếu gì
        // ---------------------------------------------------------------------------

        [Test]
        public void Core_HasNoReferences()
        {
            var data = ReadAsmdef("Core/ARLaserTag.Core.asmdef");
            Assert.AreEqual("ARLaserTag.Core", data.name);
            Assert.AreEqual(0, data.references.Length,
                $"Core phải không có tham chiếu nào, nhưng có: [{string.Join(", ", data.references)}]");
        }

        // ---------------------------------------------------------------------------
        // Online: không biết gì về trò chơi hay giao diện
        // ---------------------------------------------------------------------------

        [Test]
        public void Online_ReferencesOnlyCoreAndUtilities() =>
            CollectionAssert.AreEquivalent(
                new[] { "ARLaserTag.Core", "ARLaserTag.Utilities" },
                ReadAsmdef("Online/ARLaserTag.Online.asmdef").references);

        // ---------------------------------------------------------------------------
        // Utilities: chỉ tham chiếu Core
        // ---------------------------------------------------------------------------

        [Test]
        public void Utilities_ReferencesCore()
        {
            var data = ReadAsmdef("Utilities/ARLaserTag.Utilities.asmdef");
            Assert.AreEqual("ARLaserTag.Utilities", data.name);
            AssertContains(data.references, "ARLaserTag.Core");
        }

        [Test]
        public void Utilities_DoesNotReferenceAR()
        {
            var data = ReadAsmdef("Utilities/ARLaserTag.Utilities.asmdef");
            AssertNotContains(data.references, "ARLaserTag.AR");
        }

        [Test]
        public void Utilities_DoesNotReferenceBootstrap()
        {
            var data = ReadAsmdef("Utilities/ARLaserTag.Utilities.asmdef");
            AssertNotContains(data.references, "ARLaserTag.Bootstrap");
        }

        // ---------------------------------------------------------------------------
        // AR: tham chiếu Core, Utilities, ARFoundation, ARSubsystems; không có Bootstrap
        // ---------------------------------------------------------------------------

        [Test]
        public void AR_ReferencesCore()
        {
            var data = ReadAsmdef("AR/ARLaserTag.AR.asmdef");
            Assert.AreEqual("ARLaserTag.AR", data.name);
            AssertContains(data.references, "ARLaserTag.Core");
        }

        [Test]
        public void AR_ReferencesUtilities()
        {
            var data = ReadAsmdef("AR/ARLaserTag.AR.asmdef");
            AssertContains(data.references, "ARLaserTag.Utilities");
        }

        [Test]
        public void AR_ReferencesARFoundation()
        {
            var data = ReadAsmdef("AR/ARLaserTag.AR.asmdef");
            AssertContains(data.references, "Unity.XR.ARFoundation");
        }

        [Test]
        public void AR_ReferencesARSubsystems()
        {
            var data = ReadAsmdef("AR/ARLaserTag.AR.asmdef");
            AssertContains(data.references, "Unity.XR.ARSubsystems");
        }

        [Test]
        public void AR_DoesNotReferenceBootstrap()
        {
            var data = ReadAsmdef("AR/ARLaserTag.AR.asmdef");
            AssertNotContains(data.references, "ARLaserTag.Bootstrap");
        }

        // ---------------------------------------------------------------------------
        // Bootstrap: tham chiếu Core, Utilities, AR, TMP, uGUI; không có Editor
        // ---------------------------------------------------------------------------

        [Test]
        public void Bootstrap_ReferencesCore()
        {
            var data = ReadAsmdef("Bootstrap/ARLaserTag.Bootstrap.asmdef");
            Assert.AreEqual("ARLaserTag.Bootstrap", data.name);
            AssertContains(data.references, "ARLaserTag.Core");
        }

        [Test]
        public void Bootstrap_ReferencesUtilities()
        {
            var data = ReadAsmdef("Bootstrap/ARLaserTag.Bootstrap.asmdef");
            AssertContains(data.references, "ARLaserTag.Utilities");
        }

        [Test]
        public void Bootstrap_ReferencesAR()
        {
            var data = ReadAsmdef("Bootstrap/ARLaserTag.Bootstrap.asmdef");
            AssertContains(data.references, "ARLaserTag.AR");
        }

        [Test]
        public void Bootstrap_ReferencesGameplay()
        {
            var data = ReadAsmdef("Bootstrap/ARLaserTag.Bootstrap.asmdef");
            AssertContains(data.references, "ARLaserTag.Gameplay");
        }

        // Luật chơi chỉ được dùng tọa độ sân qua Core, để chạy được khi không có AR.
        [Test]
        public void Gameplay_DoesNotKnowArOrWeapons()
        {
            var data = ReadAsmdef("Gameplay/ARLaserTag.Gameplay.asmdef");
            CollectionAssert.AreEquivalent(
                new[] { "ARLaserTag.Core", "ARLaserTag.Utilities", "ARLaserTag.Combat" }, data.references);
        }

        [Test]
        public void Combat_ReferencesOnlyCoreAndUtilities()
        {
            var data = ReadAsmdef("Combat/ARLaserTag.Combat.asmdef");
            CollectionAssert.AreEquivalent(
                new[] { "ARLaserTag.Core", "ARLaserTag.Utilities" }, data.references);
        }

        // Súng gây sát thương qua IDamageable nên không cần biết mục tiêu là gì.
        [Test]
        public void Weapons_DoNotKnowArOrGameplay()
        {
            var data = ReadAsmdef("Weapons/ARLaserTag.Weapons.asmdef");
            CollectionAssert.AreEquivalent(
                new[] { "ARLaserTag.Core", "ARLaserTag.Utilities", "ARLaserTag.Combat" }, data.references);
        }

        [Test]
        public void Player_ReferencesOnlyCoreAndUtilities()
        {
            var data = ReadAsmdef("Player/ARLaserTag.Player.asmdef");
            CollectionAssert.AreEquivalent(new[] { "ARLaserTag.Core", "ARLaserTag.Utilities" }, data.references);
        }

        // Phòng chơi tính bằng tọa độ sân, nên không được biết AR và không được gọi ngược giao diện.
        [Test]
        public void Multiplayer_DoesNotKnowArOrUi()
        {
            var data = ReadAsmdef("Multiplayer/ARLaserTag.Multiplayer.asmdef");
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "ARLaserTag.Core", "ARLaserTag.Utilities", "ARLaserTag.Combat", "ARLaserTag.Weapons",
                    "ARLaserTag.Gameplay", "ARLaserTag.Player", "Unity.Collections", "Unity.Netcode.Runtime",
                    "Unity.Networking.Transport"
                }, data.references);
        }

        // Đổi gói mạng thì chỉ phải sửa một module.
        [Test]
        public void OnlyMultiplayerKnowsTheNetworkPackage()
        {
            foreach (string path in Directory.GetFiles(ScriptsRoot, "*.asmdef", SearchOption.AllDirectories))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (name == "ARLaserTag.Multiplayer") continue;
                StringAssert.DoesNotContain("Unity.Net", File.ReadAllText(path), name);
            }
        }

        // Menu phải chạy được khi máy không có AR.
        [Test]
        public void Ui_DoesNotKnowArOrBootstrap()
        {
            var data = ReadAsmdef("UI/ARLaserTag.UI.asmdef");
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "ARLaserTag.Core", "ARLaserTag.Utilities", "ARLaserTag.Combat", "ARLaserTag.Weapons",
                    "ARLaserTag.Gameplay", "ARLaserTag.Player", "ARLaserTag.Multiplayer", "Unity.TextMeshPro",
                    "UnityEngine.UI"
                }, data.references);
        }

        [Test]
        public void Bootstrap_ReferencesTMP()
        {
            var data = ReadAsmdef("Bootstrap/ARLaserTag.Bootstrap.asmdef");
            AssertContains(data.references, "Unity.TextMeshPro");
        }

        [Test]
        public void Bootstrap_ReferencesUGUI()
        {
            var data = ReadAsmdef("Bootstrap/ARLaserTag.Bootstrap.asmdef");
            AssertContains(data.references, "UnityEngine.UI");
        }

        [Test]
        public void Bootstrap_DoesNotReferenceEditorAssemblies()
        {
            var data = ReadAsmdef("Bootstrap/ARLaserTag.Bootstrap.asmdef");
            foreach (var r in data.references)
            {
                bool isEditorRef =
                    r.StartsWith("UnityEditor", StringComparison.OrdinalIgnoreCase) ||
                    r.Contains(".Editor", StringComparison.OrdinalIgnoreCase);
                Assert.IsFalse(isEditorRef,
                    $"Bootstrap không được tham chiếu assembly Editor: \"{r}\"");
            }
        }

        // ---------------------------------------------------------------------------
        // Assembly tên khớp với thuộc tính name
        // ---------------------------------------------------------------------------

        [Test]
        public void AsmdefNames_MatchExpected()
        {
            var expected = new Dictionary<string, string>
            {
                { "Core/ARLaserTag.Core.asmdef", "ARLaserTag.Core" },
                { "Utilities/ARLaserTag.Utilities.asmdef", "ARLaserTag.Utilities" },
                { "AR/ARLaserTag.AR.asmdef", "ARLaserTag.AR" },
                { "Combat/ARLaserTag.Combat.asmdef", "ARLaserTag.Combat" },
                { "Weapons/ARLaserTag.Weapons.asmdef", "ARLaserTag.Weapons" },
                { "Gameplay/ARLaserTag.Gameplay.asmdef", "ARLaserTag.Gameplay" },
                { "Player/ARLaserTag.Player.asmdef", "ARLaserTag.Player" },
                { "Multiplayer/ARLaserTag.Multiplayer.asmdef", "ARLaserTag.Multiplayer" },
                { "UI/ARLaserTag.UI.asmdef", "ARLaserTag.UI" },
                { "Bootstrap/ARLaserTag.Bootstrap.asmdef", "ARLaserTag.Bootstrap" },
            };
            foreach (var kv in expected)
            {
                var data = ReadAsmdef(kv.Key);
                Assert.AreEqual(kv.Value, data.name, $"Thuộc tính name sai trong {kv.Key}");
            }
        }
    }
}
