using System.Collections.Generic;
using System.Linq;
using ARLaserTag.Weapons;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Mô hình, hình ảnh và âm thanh của súng: nhập đúng, đủ và trong ngân sách của M0.</summary>
    [TestFixture]
    public class WeaponArtTests
    {
        private const string k_Models = "Assets/_Project/Models/";

        private static readonly string[] s_Weapons =
            { "LaserPistol", "LaserRifle", "PlasmaGun", "EnergyCannon", "LaserSniper", "DualLasers" };

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, $"Thiếu {path}");
            return asset;
        }

        private static WeaponSettings Settings =>
            Load<WeaponSettings>("Assets/_Project/ScriptableObjects/WeaponSettings.asset");

        // ── Mô hình ──────────────────────────────────────────────────────────

        [TestCase("Weapons/SM_Weapon_LaserPistol", 6000)]
        [TestCase("Weapons/SM_Weapon_LaserRifle", 6000)]
        [TestCase("Weapons/SM_Weapon_PlasmaGun", 6000)]
        [TestCase("Weapons/SM_Weapon_EnergyCannon", 6000)]
        [TestCase("Weapons/SM_Weapon_LaserSniper", 6000)]
        [TestCase("Weapons/SM_Weapon_DualLasers", 6000)]
        [TestCase("Targets/SM_Target_Board", 4000)]
        [TestCase("Targets/SM_Target_Drone", 6000)]
        [TestCase("Targets/SM_Target_Boss", 12000)]
        [TestCase("Targets/SM_Target_Orb", 4000)]
        [TestCase("Targets/SM_Target_Hologram", 4000, false)]
        [TestCase("Targets/SM_Target_BossOrb", 3000)]
        public void Model_ImportsUpright_WithinTriangleBudget_WithPaintedColors(
            string file, int maxTriangles, bool usesModelShader = true)
        {
            var model = Load<GameObject>($"{k_Models}{file}.fbx");
            foreach (Transform t in model.GetComponentsInChildren<Transform>())
            {
                Assert.Less(Quaternion.Angle(Quaternion.identity, t.rotation), 0.01f, $"{t.name} bị xoay");
                Assert.Less((t.lossyScale - Vector3.one).magnitude, 1e-4f, $"{t.name} bị phóng to/thu nhỏ");
            }

            long triangles = 0;
            bool glows = false, dull = false, metallic = false, shaded = false;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = filter.sharedMesh;
                Assert.AreEqual(1, mesh.subMeshCount, $"{filter.name} chỉ được dùng một vật liệu");
                Assert.IsFalse(mesh.isReadable, "Mesh giữ bản sao trong RAM là lãng phí.");
                triangles += mesh.GetIndexCount(0) / 3;

                using Mesh.MeshDataArray data = MeshUtility.AcquireReadOnlyMeshData(mesh);
                Assert.IsTrue(data[0].HasVertexAttribute(VertexAttribute.Color), $"{filter.name} mất màu đỉnh");
                Assert.IsTrue(data[0].HasVertexAttribute(VertexAttribute.TexCoord0), $"{filter.name} mất UV");
                using var colors = new NativeArray<Color>(mesh.vertexCount, Allocator.Temp);
                using var uv = new NativeArray<Vector2>(mesh.vertexCount, Allocator.Temp);
                data[0].GetColors(colors);
                data[0].GetUVs(0, uv);
                for (int i = 0; i < mesh.vertexCount; i++)
                {
                    glows |= uv[i].x > 0.5f;
                    dull |= uv[i].x < 0.01f;
                    metallic |= uv[i].y > 0.3f;
                    shaded |= colors[i].a < 0.8f;
                }
            }
            Assert.LessOrEqual(triangles, maxTriangles);
            // Hình chiếu dùng shader riêng, không đọc phần phát sáng và kim loại của mô hình.
            if (!usesModelShader) return;
            Assert.IsTrue(glows && dull, "Phải có cả phần phát sáng và phần không.");
            Assert.IsTrue(metallic, "Phải có phần kim loại.");
            Assert.IsTrue(shaded, "Kênh alpha phải mang bóng tiếp xúc.");
        }

        [TestCaseSource(nameof(s_Weapons))]
        public void Weapon_PointsForward_GripAtOrigin(string file)
        {
            Transform gun = Load<GameObject>($"{k_Models}Weapons/SM_Weapon_{file}.fbx").transform;
            foreach (string suffix in gun.Find("Socket_Muzzle") != null ? new[] { "" } : new[] { "_R", "_L" })
            {
                Vector3 muzzle = gun.Find("Socket_Muzzle" + suffix).position;
                Assert.Greater(muzzle.z, 0.08f, "Nòng phải hướng về trước.");
                Assert.Greater(muzzle.y, 0f, "Nòng phải cao hơn tay cầm.");
                if (suffix == "_R") Assert.Greater(muzzle.x, 0.05f, "Khẩu phải nằm bên phải.");
                if (suffix == "_L") Assert.Less(muzzle.x, -0.05f, "Khẩu trái nằm bên trái.");
            }
            Assert.IsNotNull(gun.Find("Socket_Grip"));
            Assert.IsNotNull(gun.Find("Socket_Magazine"));
        }

        // Màu đỉnh là mã sRGB; nếu bước xuất hoặc nhập tự đổi không gian màu thì mọi mô hình sai màu.
        [Test]
        public void VertexColors_ArriveUnconverted()
        {
            Color32 wanted = new Color32(0x3B, 0x46, 0x60, 0xFF); // MID trong neon_kit.py
            var pistol = Load<GameObject>(k_Models + "Weapons/SM_Weapon_LaserPistol.fbx");
            Mesh mesh = pistol.transform.Find("Body").GetComponent<MeshFilter>().sharedMesh;
            using Mesh.MeshDataArray data = MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var colors = new NativeArray<Color>(mesh.vertexCount, Allocator.Temp);
            data[0].GetColors(colors);
            int exact = 0;
            for (int i = 0; i < colors.Length; i++)
            {
                Color32 c = colors[i];
                if (Mathf.Abs(c.r - wanted.r) <= 1 && Mathf.Abs(c.g - wanted.g) <= 1 && Mathf.Abs(c.b - wanted.b) <= 1) exact++;
            }
            Assert.Greater(exact, 50);
        }

        [TestCase("ARLaserTag/Neon Model")]
        [TestCase("ARLaserTag/Neon Glow")]
        [TestCase("ARLaserTag/Hologram")]
        public void Shader_Compiles(string name)
        {
            Shader shader = Shader.Find(name);
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
        }

        // ── Hình ảnh và âm thanh ─────────────────────────────────────────────

        [Test]
        public void EveryWeapon_HasCompletePresentation()
        {
            var views = new HashSet<WeaponView>();
            var sounds = new HashSet<AudioClip>();
            foreach (WeaponDefinition weapon in Settings.Weapons)
            {
                WeaponPresentation look = weapon.Presentation;
                Assert.IsNotNull(look, weapon.DisplayName);
                Assert.IsTrue(views.Add(look.ViewPrefab), $"{weapon.DisplayName} dùng chung mô hình");
                Assert.IsTrue(sounds.Add(look.Fire.Clip), $"{weapon.DisplayName} dùng chung tiếng súng");
                Assert.IsNotNull(look.Fire.Clip);
                Assert.Greater(look.Fire.Volume, 0f);
                Assert.AreEqual(weapon.FireMode == WeaponFireMode.Projectile, look.Blast.Clip != null, weapon.DisplayName);
                Assert.IsNotEmpty(look.MovingParts, $"{weapon.DisplayName} phải có bộ phận chuyển động khi bắn");
                foreach (WeaponPresentation.MovingPart part in look.MovingParts)
                    Assert.IsNotNull(look.ViewPrefab.transform.Find(part.Name), $"{weapon.DisplayName}: {part.Name}");

                Renderer[] renderers = look.ViewPrefab.GetComponentsInChildren<Renderer>();
                Assert.AreEqual(1, renderers.SelectMany(r => r.sharedMaterials).Distinct().Count());
                Assert.IsEmpty(look.ViewPrefab.GetComponentsInChildren<Collider>(), "Súng không được chặn đạn.");
                var so = new SerializedObject(look.ViewPrefab);
                Assert.AreEqual(renderers.Length, so.FindProperty("_renderers").arraySize);
                Assert.AreEqual(weapon.AlternatesMuzzles, so.FindProperty("_leftMuzzle").objectReferenceValue != null);
                SerializedProperty magazines = so.FindProperty("_magazines");
                Assert.Greater(magazines.arraySize, 0);
                for (int i = 0; i < magazines.arraySize; i++)
                    Assert.IsNotNull(magazines.GetArrayElementAtIndex(i).objectReferenceValue, weapon.DisplayName);
            }
        }

        [Test]
        public void SharedSounds_AreAllPresent()
        {
            var s = Load<WeaponSounds>("Assets/_Project/ScriptableObjects/WeaponSounds.asset");
            foreach (Sound sound in new[]
                     {
                         s.Switch, s.ReloadStart, s.ReloadEnd, s.Impact, s.TargetHit, s.TargetBreak,
                         s.ShieldHit, s.BossAlarm, s.BossShield, s.BossShot, s.BossBreak, s.PlayerHit
                     })
            {
                Assert.IsNotNull(sound.Clip);
                Assert.Greater(sound.Volume, 0f);
            }
        }

        [Test]
        public void Effects_CannotExceedParticleBudget()
        {
            var effects = Load<GameObject>("Assets/_Project/Prefabs/ShotEffects.prefab");
            int total = effects.GetComponentsInChildren<ParticleSystem>().Sum(p => p.main.maxParticles);
            Assert.Less(total, 300);
            foreach (Renderer r in effects.GetComponentsInChildren<Renderer>())
                Assert.IsNotNull(r.sharedMaterial.GetTexture("_BaseMap"), r.name);
        }

        // Góc ảnh phải trong suốt, nếu không mỗi hạt hiện thành một ô vuông trắng.
        [Test]
        public void EffectSprites_HaveTransparentCorners()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art/Effects" });
            Assert.AreEqual(5, guids.Length);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var source = new Texture2D(2, 2);
                source.LoadImage(System.IO.File.ReadAllBytes(path));
                Color corner = source.GetPixel(0, 0);
                Object.DestroyImmediate(source);
                bool fromGray = ((TextureImporter)AssetImporter.GetAtPath(path)).alphaSource
                    == TextureImporterAlphaSource.FromGrayScale;
                Assert.Less(fromGray ? corner.grayscale : corner.a, 0.01f, path);
            }
        }

        // ── Đường cong chuyển động ───────────────────────────────────────────

        [Test]
        public void Kick_StartsFull_FadesToZero()
        {
            Assert.AreEqual(1f, WeaponMotion.Kick(0f, 0.1f));
            Assert.Less(WeaponMotion.Kick(0.05f, 0.1f), 0.5f);
            Assert.AreEqual(0f, WeaponMotion.Kick(0.1f, 0.1f));
            Assert.AreEqual(0f, WeaponMotion.Kick(float.MaxValue, 0.1f));
        }

        [Test]
        public void Lowered_HidesGunExactlyWhenModelsSwap()
        {
            Assert.AreEqual(0f, WeaponMotion.Lowered(0f));
            Assert.AreEqual(1f, WeaponMotion.Lowered(0.5f));
            Assert.AreEqual(0f, WeaponMotion.Lowered(1f));
        }

        [Test]
        public void ReloadMotion_StartsAndEndsAtRest_MagazineGoneInMiddle()
        {
            foreach (float progress in new[] { 0f, 1f })
            {
                Assert.AreEqual(0f, WeaponMotion.ReloadTilt(progress), 1e-5f);
                Assert.AreEqual(0f, WeaponMotion.MagazineOut(progress), 1e-5f);
            }
            Assert.AreEqual(1f, WeaponMotion.ReloadTilt(0.5f));
            Assert.AreEqual(1f, WeaponMotion.MagazineOut(0.45f));

            float previous = 0f;
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                float now = WeaponMotion.MagazineOut(t);
                Assert.Less(Mathf.Abs(now - previous), 0.1f, $"Băng đạn nhảy đột ngột ở {t}");
                previous = now;
            }
        }

        [Test]
        public void SwitchProgress_RunsFromZeroToOne()
        {
            var inventory = new WeaponInventory(Settings.Weapons, 0.4f);
            Assert.AreEqual(1f, inventory.SwitchProgress);
            inventory.Cycle(1);
            Assert.AreEqual(0f, inventory.SwitchProgress, 1e-5f);
            inventory.Tick(0.1f, false);
            Assert.AreEqual(0.25f, inventory.SwitchProgress, 1e-5f);
            inventory.Tick(0.4f, false);
            Assert.AreEqual(1f, inventory.SwitchProgress);
        }
    }
}
